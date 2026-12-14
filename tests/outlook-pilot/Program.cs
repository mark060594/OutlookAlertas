using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;

var folder = Path.Combine(Directory.GetCurrentDirectory(), "obj", "pilot-test-" + Guid.NewGuid().ToString("N"));
var builder = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = Directory.GetCurrentDirectory() });
builder.Environment.ContentRootPath = folder;
builder.Configuration["Outlook:OwnerObjectId"] = Guid.NewGuid().ToString();
builder.Configuration["Outlook:NotificationUrl"] = "https://outlook.example.invalid/graph/outlook/notifications";
builder.Configuration["Outlook:ReadContent"] = "true";
var graph = new FakeGraph();
var signal = new FakeHub();
var pilot = new OutlookAlertPilot(graph, builder.Configuration, builder.Environment, signal);
try
{
    Check(await pilot.StartAsync("test-delegated-token", "inbox-id", default), "No se creó la suscripción.");
    var active = pilot.Active ?? throw new Exception("No hay suscripción activa.");
    Check(!await pilot.IngestAsync(Guid.NewGuid(), "unexpected", default), "Se aceptó otra suscripción.");
    Check(await pilot.IngestAsync(active.Id, "old", default), "No descartó el correo previo.");
    Check(await pilot.IngestAsync(active.Id, "other-folder", default), "No descartó otra carpeta.");
    Check(await pilot.IngestAsync(active.Id, "new", default), "No registró el aviso.");
    Check(await pilot.IngestAsync(active.Id, "new", default), "No aceptó el reintento.");
    var reloaded = new OutlookAlertPilot(graph, builder.Configuration, builder.Environment, signal);
    var history = await reloaded.ReadHistoryAsync(default);
    Check(history.Count == 1 && history[0].Sender == "Ana" && history[0].Subject == "Seguimiento",
        "El historial debe recuperar un aviso con sus metadatos.");
    Check(!JsonSerializer.Serialize(history).Contains("Contenido privado"), "Se guardó el cuerpo.");
    Check(signal.Count == 1 && graph.MessageReads == 3, "El aviso duplicado produjo trabajo adicional.");
    Check(history[0].CanReadContent, "El aviso nuevo debe poder abrirse.");
    Check(graph.BodyReads == 0, "Se pidió el cuerpo antes de abrir el aviso.");
    var content = await pilot.ReadContentAsync(history[0].Id, default);
    Check(content is IValueHttpResult body && JsonSerializer.Serialize(body.Value).Contains("Cuerpo de prueba"),
        "No se entregó el contenido en texto.");
    Check(graph.BodyReads == 1 && !JsonSerializer.Serialize(await pilot.ReadHistoryAsync(default)).Contains("Cuerpo de prueba"),
        "El cuerpo no debe quedar en el historial.");
    Check(await pilot.StopAsync(default) && pilot.Active is null && graph.Removed, "La baja falló.");
    Console.WriteLine("Piloto simulado correcto: alta, cortes, unicidad, historial, SignalR y baja.");
}
finally
{
    var files = Path.Combine(folder, "data", "outlook-alerts",
        Guid.Parse(builder.Configuration["Outlook:OwnerObjectId"]!).ToString("N"));
    if (Directory.Exists(files))
        foreach (var file in Directory.EnumerateFiles(files, "*.json")) File.Delete(file);
}

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

sealed class FakeGraph : HttpMessageHandler, IHttpClientFactory
{
    public int MessageReads { get; private set; }
    public int BodyReads { get; private set; }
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

sealed class FakeHub : IHubContext<OutlookAlertsHub>, IHubClients, IClientProxy
{
    public int Count { get; private set; }
    IHubClients IHubContext<OutlookAlertsHub>.Clients => this;
    IGroupManager IHubContext<OutlookAlertsHub>.Groups => throw new NotSupportedException();
    public IClientProxy All => this;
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
    public IClientProxy Group(string groupName) => throw new NotSupportedException();
    public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => throw new NotSupportedException();
    public IClientProxy Groups(IReadOnlyList<string> groupNames) => throw new NotSupportedException();
    public IClientProxy User(string userId) => throw new NotSupportedException();
    public IClientProxy Users(IReadOnlyList<string> userIds) => throw new NotSupportedException();
}
