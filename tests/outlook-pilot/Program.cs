using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;

var folder = Path.Combine(Directory.GetCurrentDirectory(), "obj", "pilot-test-" + Guid.NewGuid().ToString("N"));
var builder = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = Directory.GetCurrentDirectory() });
builder.Environment.ContentRootPath = folder;
var ownerId = Guid.NewGuid();
var otherOwnerId = Guid.NewGuid();
builder.Configuration["Outlook:NotificationUrl"] = "https://outlook.example.invalid/graph/outlook/notifications";
builder.Configuration["Outlook:ReadContent"] = "true";
builder.Configuration["Outlook:GraphUrl"] = "https://graph.microsoft.com/v1.0/";
builder.Configuration["Outlook:HistoryDirectory"] = "data/outlook-alerts";
builder.Configuration["Outlook:Webhook:Path"] = "/graph/outlook/notifications";
var graph = new FakeGraph();
var signal = new FakeHub();
var queue = new RecordingClassificationQueue();
var pilot = new OutlookAlertPilot(graph, builder.Configuration, builder.Environment, signal, ownerId, queue);
try
{
    Check(await pilot.StartAsync("test-delegated-token", "inbox-id", default), "No se creó la suscripción.");
    var active = pilot.Active ?? throw new Exception("No hay suscripción activa.");
    Check(!await pilot.IngestAsync(Guid.NewGuid(), "unexpected", default), "Se aceptó otra suscripción.");
    Check(await pilot.IngestAsync(active.Id, "old", default), "No descartó el correo previo.");
    Check(await pilot.IngestAsync(active.Id, "other-folder", default), "No descartó otra carpeta.");
    Check(await pilot.IngestAsync(active.Id, "new", default), "No registró el aviso.");
    Check(await pilot.IngestAsync(active.Id, "new", default), "No aceptó el reintento.");
    Check(queue.Entries.SequenceEqual(new[] { (ownerId, "new", (string?)null) }),
        "Solo el correo nuevo de la bandeja debe ingresar a clasificación una vez.");
    var reloaded = new OutlookAlertPilot(graph, builder.Configuration, builder.Environment, signal, ownerId);
    var history = await reloaded.ReadHistoryAsync(default);
    Check(history.Count == 1 && history[0].Sender == "Ana" && history[0].Subject == "Seguimiento",
        "El historial debe recuperar un aviso con sus metadatos.");
    Check(!JsonSerializer.Serialize(history).Contains("Contenido privado"), "Se guardó el cuerpo.");
    Check(signal.Count == 1 && graph.MessageReads == 3, "El aviso duplicado produjo trabajo adicional.");
    var other = new OutlookAlertPilot(new FakeGraph(), builder.Configuration, builder.Environment, signal, otherOwnerId);
    Check(await other.StartAsync("test-delegated-token", "inbox-id", default), "No se pudo conectar otra cuenta.");
    Check((await other.ReadHistoryAsync(default)).Count == 0, "Una cuenta obtuvo el historial de otra.");
    Check((await other.ReadContentAsync(history[0].Id, default)) is IStatusCodeHttpResult { StatusCode: 404 },
        "Una cuenta obtuvo el cuerpo de un aviso ajeno.");
    Check(!other.HasAlert(history[0].Id) && other.WorkItemsDirectory != pilot.WorkItemsDirectory,
        "Las cuentas comparten acceso a pendientes.");
    Check(await other.StopAsync(default) && pilot.Active?.Id == active.Id,
        "Desconectar una cuenta detuvo la recepción de otra.");
    Check(signal.LastGroup == ownerId.ToString("N"), "El aviso no se dirigió exclusivamente a la cuenta.");
    Check(history[0].CanReadContent, "El aviso nuevo debe poder abrirse.");
    Check(graph.BodyReads == 0, "Se pidió el cuerpo antes de abrir el aviso.");
    var content = await pilot.ReadContentAsync(history[0].Id, default);
    Check(content is IValueHttpResult body && JsonSerializer.Serialize(body.Value).Contains("Cuerpo de prueba"),
        "No se entregó el contenido en texto.");
    Check(graph.BodyReads == 1 && !JsonSerializer.Serialize(await pilot.ReadHistoryAsync(default)).Contains("Cuerpo de prueba"),
        "El cuerpo no debe quedar en el historial.");
    Check(await pilot.StopAsync(default) && pilot.Active is null && graph.Removed, "La baja falló.");
    builder.Configuration["Outlook:NotificationUrl"] = "";
    Check(await pilot.StartAsync("test-delegated-token", "inbox-id", default) && pilot.Active is null,
        "No se habilitó la lectura sin suscripción.");
    Check(await pilot.ReadContentAsync(history[0].Id, default) is IValueHttpResult,
        "El lector depende de la suscripción para un aviso guardado.");
    Check(await pilot.StopAsync(default) &&
        await pilot.ReadContentAsync(history[0].Id, default) is IStatusCodeHttpResult { StatusCode: 409 },
        "La credencial de lectura sobrevivió al cierre de la conexión.");
    builder.Configuration["Outlook:PollingEnabled"] = "true";
    Check(await pilot.StartAsync("test-delegated-token", "inbox-id", default) &&
        pilot.GetReceptionStatus().State == "active", "No se habilitó la consulta de avisos sin webhook.");
    var polledAlerts = await pilot.ReadHistoryAsync(default);
    Check(polledAlerts.Count == 2 && polledAlerts.Any(item => item.Subject == "Correo por consulta"),
        "No se agregó exactamente un aviso nuevo.");
    Check((await pilot.ReadHistoryAsync(default)).Count == 2 && graph.PollReads == 1,
        "La consulta duplicó avisos o ignoró el intervalo.");
    Check(await pilot.StopAsync(default), "No se detuvo la recepción por consulta.");
    await Task.Delay(TimeSpan.FromMilliseconds(1200));
    graph.ArrivedWhileDisconnectedAt = DateTimeOffset.UtcNow.AddMilliseconds(-30);
    Check(await pilot.StartAsync("test-delegated-token", "inbox-id", default), "No se pudo reconectar.");
    var recovered = await pilot.ReadHistoryAsync(default);
    Check(recovered.Count == 3 && recovered.Count(item => item.Subject == "Llegó sin conexión") == 1,
        "Al reconectar se debe recuperar el correo recibido entre sesiones sin duplicar los avisos.");
    Check(await pilot.StopAsync(default), "No se detuvo la recepción tras reconectar.");
    await CheckGroupTrackingAsync();
    Console.WriteLine("Piloto simulado correcto: aislamiento, webhook, consulta directa, lector y correos nuevos de grupo.");
}
finally
{
    var files = Path.Combine(folder, "data", "outlook-alerts",
        ownerId.ToString("N"));
    if (Directory.Exists(files))
        foreach (var file in Directory.EnumerateFiles(files, "*.json")) File.Delete(file);
}

static async Task CheckGroupTrackingAsync()
{
    var settings = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["Outlook:GraphUrl"] = "https://graph.microsoft.com/v1.0/",
        ["Outlook:GroupId"] = Guid.NewGuid().ToString("D"),
        ["Outlook:GroupTrackingStartedAt"] = "2026-12-15T12:00:00Z"
    }).Build();
    using var cache = new Microsoft.Extensions.Caching.Memory.MemoryCache(
        new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
    var graph = new FakeGroupGraph();
    var queue = new RecordingClassificationQueue();
    var group = new OutlookGroupConversations(graph, settings, cache, queue);
    var identity = new System.Security.Claims.ClaimsIdentity("test");
    var user = new System.Security.Claims.ClaimsPrincipal(identity);
    group.StoreSession(user, "test-group-token");

    var list = (IValueHttpResult)await group.ListAsync(user, null, default);
    var listed = JsonSerializer.Serialize(list.Value);
    Check(graph.ListReads == 2 && listed.Contains("Hilo con respuesta nueva") && !listed.Contains("Hilo histórico"),
        "La lista de breldevs debe saltar las páginas antiguas y mostrar los hilos con actividad nueva.");

    await group.ListAsync(user, null, default);
    Check(queue.Entries.SequenceEqual(new[] {
        (Guid.Parse(settings["Outlook:GroupId"]!), "new-post", (string?)"new"),
        (Guid.Parse(settings["Outlook:GroupId"]!), "later-post", (string?)"new")
    }),
        "Solo la respuesta nueva del grupo debe ingresar a clasificación una vez con su conversación.");

    var content = (IValueHttpResult)await group.ReadAsync(user, "new", default);
    var displayed = JsonSerializer.Serialize(content.Value);
    Check(displayed.Contains("Respuesta nueva") && !displayed.Contains("Correo histórico"),
        "Al abrir un hilo se debe excluir el contenido anterior a la activación.");

    var workspaceId = Guid.Parse(settings["Outlook:GroupId"]!);
    Check(group.ClassifiableMailbox == workspaceId, "La lectura autorizada debe habilitar la clasificación.");
    var mail = await group.ReadForClassificationAsync(workspaceId, "new", "new-post", default);
    Check(mail is { Subject: "Hilo con respuesta nueva", Body: "Respuesta nueva" } &&
        mail.Value.PreviousMessages.SequenceEqual(new[] { "Correo histórico" }),
        "El clasificador debe recibir el mensaje exacto y solo antecedentes del mismo hilo.");
    Check(await group.ReadForClassificationAsync(workspaceId, "new", "old-post", default) is null &&
        await group.ReadForClassificationAsync(Guid.NewGuid(), "new", "new-post", default) is null,
        "El clasificador aceptó una publicación anterior o de otro buzón.");
    group.EndSession(user);
    Check(group.ClassifiableMailbox is null &&
        await group.ReadForClassificationAsync(workspaceId, "new", "new-post", default) is null,
        "Una sesión cerrada sigue habilitando la lectura para clasificar.");

    settings["Outlook:GroupTrackingStartedAt"] = "";
    Check(!new OutlookGroupConversations(graph, settings, cache).Enabled,
        "El grupo no debe habilitarse sin un inicio de seguimiento común.");
}

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

sealed class FakeGraph : HttpMessageHandler, IHttpClientFactory
{
    public int MessageReads { get; private set; }
    public int BodyReads { get; private set; }
    public int PollReads { get; private set; }
    public DateTimeOffset? ArrivedWhileDisconnectedAt { get; set; }
    public bool Removed { get; private set; }
    public HttpClient CreateClient(string name) => new(this, disposeHandler: false);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        if (request.RequestUri?.Host != "graph.microsoft.com" ||
            request.Headers.Authorization?.Parameter != "test-delegated-token")
            throw new InvalidOperationException("Solicitud Graph inesperada.");

        if (request.Method == HttpMethod.Post)
        {
            var json = await request.Content!.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
            if (json.GetProperty("resource").GetString() != "me/mailFolders('inbox')/messages" ||
                json.GetProperty("changeType").GetString() != "created")
                throw new InvalidOperationException("El alcance de la suscripción cambió.");
            return new HttpResponseMessage(HttpStatusCode.Created)
            {
                Content = JsonContent.Create(new { id = Guid.NewGuid(), expirationDateTime = DateTimeOffset.UtcNow.AddMinutes(24) })
            };
        }

        if (request.Method == HttpMethod.Delete)
        {
            Removed = true;
            return new HttpResponseMessage(HttpStatusCode.NoContent);
        }

        if (request.RequestUri!.Query == "?$select=id,parentFolderId,body")
        {
            BodyReads++;
            if (!request.Headers.GetValues("Prefer").Contains("outlook.body-content-type=\"text\""))
                throw new InvalidOperationException("El cuerpo debe solicitarse en texto.");
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    id = request.RequestUri.Segments[^1],
                    parentFolderId = "inbox-id",
                    body = new { contentType = "text", content = "Cuerpo de prueba" }
                })
            };
        }

        if (request.RequestUri!.AbsolutePath.EndsWith("/mailFolders/inbox/messages"))
        {
            PollReads++;
            if (ArrivedWhileDisconnectedAt is { } delivered)
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new
                    {
                        value = new[] { new { id = "poll-between", parentFolderId = "inbox-id",
                            subject = "Llegó sin conexión", receivedDateTime = delivered } }
                    })
                };
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    value = new[]
                    {
                        new { id = "poll-new", parentFolderId = "inbox-id", subject = "Correo por consulta", receivedDateTime = DateTimeOffset.UtcNow.AddSeconds(1) },
                        new { id = "poll-old", parentFolderId = "inbox-id", subject = "Viejo", receivedDateTime = DateTimeOffset.UtcNow.AddDays(-1) },
                        new { id = "poll-other", parentFolderId = "other-folder", subject = "Otra carpeta", receivedDateTime = DateTimeOffset.UtcNow.AddSeconds(1) }
                    }
                })
            };
        }

        MessageReads++;
        var uri = request.RequestUri!;
        if (uri.Query != "?$select=id,parentFolderId,from,subject,receivedDateTime")
            throw new InvalidOperationException("Se pidieron otros datos del correo.");
        var id = uri.Segments[^1];
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new
            {
                id,
                parentFolderId = id == "other-folder" ? "another-id" : "inbox-id",
                from = new { emailAddress = new { name = "Ana" } },
                subject = "Seguimiento",
                receivedDateTime = id == "old" ? DateTimeOffset.UtcNow.AddDays(-1) : DateTimeOffset.UtcNow.AddSeconds(1),
                body = "Contenido privado"
            })
        };
    }
}

sealed class FakeGroupGraph : HttpMessageHandler, IHttpClientFactory
{
    public int ListReads { get; private set; }

    public HttpClient CreateClient(string name) => new(this, disposeHandler: false);

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var uri = request.RequestUri!;
        CheckGroupRequest(request);
        object body;
        if (uri.AbsolutePath.EndsWith("/conversations"))
        {
            ListReads++;
            body = ListReads == 1
                ? new Dictionary<string, object>
                {
                    ["value"] = new[] { new { id = "old", topic = "Hilo histórico", lastDeliveredDateTime = "2026-12-14T12:00:00Z" } },
                    ["@odata.nextLink"] = uri.GetLeftPart(UriPartial.Path) + "?page=2"
                }
                : new { value = new[] { new { id = "new", topic = "Hilo con respuesta nueva", lastDeliveredDateTime = "2026-12-15T12:00:00Z" } } };
        }
        else if (uri.AbsolutePath.EndsWith("/conversations/new"))
            body = new { id = "new", topic = "Hilo con respuesta nueva" };
        else if (uri.AbsolutePath.EndsWith("/posts/new-post"))
            body = new { id = "new-post", receivedDateTime = "2026-12-15T12:00:00Z", body = new { content = "Respuesta nueva" } };
        else if (uri.AbsolutePath.EndsWith("/posts/old-post"))
            body = new { id = "old-post", receivedDateTime = "2026-12-15T11:59:59Z", body = new { content = "Correo histórico" } };
        else if (uri.AbsolutePath.EndsWith("/threads"))
            body = new { value = new[] { new { id = "thread" } } };
        else
            body = new { value = new[]
            {
                new { id = "old-post", receivedDateTime = "2026-12-15T11:59:59Z", body = new { content = "Correo histórico" } },
                new { id = "new-post", receivedDateTime = "2026-12-15T12:00:00Z", body = new { content = "Respuesta nueva" } },
                new { id = "later-post", receivedDateTime = "2026-12-15T12:00:01Z", body = new { content = "Respuesta posterior" } }
            } };
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(body) });
    }

    private static void CheckGroupRequest(HttpRequestMessage request)
    {
        if (request.RequestUri?.Host != "graph.microsoft.com" ||
            request.Headers.Authorization?.Parameter != "test-group-token")
            throw new InvalidOperationException("La solicitud de grupo no usó el token o la API esperados.");
    }
}

sealed class FakeHub : IHubContext<OutlookAlertsHub>, IHubClients, IClientProxy
{
    public int Count { get; private set; }
    IHubClients IHubContext<OutlookAlertsHub>.Clients => this;
    IGroupManager IHubContext<OutlookAlertsHub>.Groups => throw new NotSupportedException();
    public string? LastGroup { get; private set; }
    public IClientProxy All => throw new NotSupportedException();
    public Task SendCoreAsync(string method, object?[] args, CancellationToken cancellationToken = default)
    {
        if (method != "OutlookHistoryChanged" || args.Length != 0)
            throw new InvalidOperationException("SignalR debe anunciar el cambio sin datos del correo.");
        Count++;
        return Task.CompletedTask;
    }
    public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => throw new NotSupportedException();
    public IClientProxy Client(string connectionId) => throw new NotSupportedException();
    public IClientProxy Clients(IReadOnlyList<string> connectionIds) => throw new NotSupportedException();
    public IClientProxy Group(string groupName)
    {
        LastGroup = groupName;
        return this;
    }
    public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => throw new NotSupportedException();
    public IClientProxy Groups(IReadOnlyList<string> groupNames) => throw new NotSupportedException();
    public IClientProxy User(string userId) => throw new NotSupportedException();
    public IClientProxy Users(IReadOnlyList<string> userIds) => throw new NotSupportedException();
}

sealed class RecordingClassificationQueue : IOutlookClassificationQueue
{
    public List<(Guid MailboxId, string MessageId, string? ConversationId)> Entries { get; } = [];

    public Task<IReadOnlyDictionary<string, OutlookClassificationResult[]>> ReadGroupResultsAsync(
        Guid mailboxId, IReadOnlyList<string> conversationIds, CancellationToken ct) =>
        Task.FromResult<IReadOnlyDictionary<string, OutlookClassificationResult[]>>(
            new Dictionary<string, OutlookClassificationResult[]>());

    public Task<IReadOnlyDictionary<string, OutlookClassificationResult>> ReadResultsAsync(
        Guid mailboxId, string mailboxType, IReadOnlyList<string> messageIds, CancellationToken ct) =>
        Task.FromResult<IReadOnlyDictionary<string, OutlookClassificationResult>>(
            new Dictionary<string, OutlookClassificationResult>());

    public Task EnqueueAsync(Guid mailboxId, string messageId, string? conversationId, CancellationToken ct)
    {
        Entries.Add((mailboxId, messageId, conversationId));
        return Task.CompletedTask;
    }
}