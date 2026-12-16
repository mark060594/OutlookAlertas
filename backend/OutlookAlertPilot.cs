using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;

internal sealed class OutlookAlertPilot(IHttpClientFactory clients, IConfiguration configuration,
    IWebHostEnvironment environment, IHubContext<OutlookAlertsHub> hub, Guid ownerId, IOutlookClassificationQueue? classification = null)
{
    private readonly Uri graphRoot = new(configuration["Outlook:GraphUrl"]!, UriKind.Absolute);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly SemaphoreSlim operations = new(1);
    private readonly string historyDirectory = Path.Combine(Path.GetFullPath(configuration["Outlook:HistoryDirectory"]!,
        environment.ContentRootPath), ownerId.ToString("N"));

    internal Guid OwnerId => ownerId;
    private volatile Subscription? subscription;
    private volatile ReadConnection? directReadConnection;
    private volatile bool authorizationRejected;
    private DateTimeOffset nextPollAt;

    internal string WorkItemsDirectory => historyDirectory + "-work";

    internal bool HasAlert(string id) => File.Exists(Path.Combine(historyDirectory, id + ".json"));

    internal bool ReadContentEnabled => configuration.GetValue<bool>("Outlook:ReadContent");

    internal bool CanReadForClassification => ReadContentEnabled &&
        (Active is not null || directReadConnection is { } access && access.ExpiresAt > DateTimeOffset.UtcNow);

    internal bool PollingEnabled => configuration.GetValue<bool>("Outlook:PollingEnabled");
    internal bool IsConfigured => GetNotificationUrl() is not null;

    internal Subscription? Active =>
        subscription is { } active && active.ExpiresAt > DateTimeOffset.UtcNow ? active : null;

    internal ReceptionStatus GetReceptionStatus()
    {
        if (subscription is { } current)
            return new(current.ExpiresAt > DateTimeOffset.UtcNow ? "active" : "expired", current.ExpiresAt);

        if (PollingEnabled && directReadConnection is { } polling)
            return new(polling.ExpiresAt > DateTimeOffset.UtcNow ? "active" : "expired", polling.ExpiresAt);
        return new(authorizationRejected ? "reconnect_required" : "inactive", null);
    }

    #region Métodos principales

    /*
     * PROCESO: ABRIR LA SUSCRIPCIÓN DEL PILOTO
     * Paso 1. Solicitar altas de Inbox con un secreto de correlación generado localmente.
     * Paso 2. Conservar temporalmente la suscripción y la credencial delegada.
     */
    internal async Task<bool> StartAsync(string token, string inboxId, CancellationToken ct)
    {
        var notificationUrl = GetNotificationUrl();
        if (notificationUrl is null)
        {
            await operations.WaitAsync(ct);
            try
            {
                var now = DateTimeOffset.UtcNow;
                var cutoff = PollingEnabled ? await ReadPollingCutoffAsync(now, ct) : now;
                directReadConnection = ReadContentEnabled || PollingEnabled
                    ? new ReadConnection(token, inboxId, cutoff, now.AddMinutes(25))
                    : null;
                nextPollAt = now;
                authorizationRejected = false;
                return true;
            }
            finally { operations.Release(); }
        }

        await operations.WaitAsync(ct);
        try
        {
            if (!await StopSubscriptionAsync(ct))
                return false;

            var cutoff = DateTimeOffset.UtcNow;
            var expiresAt = cutoff.AddMinutes(25);
            var clientState = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            using var request = CreateRequest(HttpMethod.Post, "subscriptions", token);
            request.Content = JsonContent.Create(new
            {
                changeType = "created",
                notificationUrl = notificationUrl.AbsoluteUri,
                resource = "me/mailFolders('inbox')/messages",
                expirationDateTime = expiresAt,
                clientState
            });
            using var response = await clients.CreateClient("OutlookGraph").SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
                return false;

            var result = await response.Content.ReadFromJsonAsync<CreatedSubscription>(Json, ct);
            if (result is null || !Guid.TryParse(result.Id, out var id) || result.ExpirationDateTime <= cutoff)
                return false;

            subscription = new Subscription(id, clientState, inboxId, token, cutoff,
                result.ExpirationDateTime < expiresAt ? result.ExpirationDateTime : expiresAt);
            return true;
        }
        finally { operations.Release(); }
    }

    /*
     * PROCESO: CONVERTIR UN EVENTO EN AVISO
     * Paso 1. Confirmar que sigue activa la suscripción (Active) y consultar metadatos.
     * Paso 2. Guardar el aviso elegible (SaveAlertAsync) y anunciar el cambio.
     */
    internal async Task<bool> IngestAsync(Guid expectedSubscription, string id, CancellationToken ct)
    {
        await operations.WaitAsync(ct);
        try
        {
            if (Active is not { } active || active.Id != expectedSubscription)
                return false;

            var path = AlertPath(id);
            if (File.Exists(path))
                return true;

            var relative = $"me/messages/{Uri.EscapeDataString(id)}?$select=id,parentFolderId,from,subject,receivedDateTime";
            using var request = CreateRequest(HttpMethod.Get, relative, active.Token);
            using var response = await clients.CreateClient("OutlookGraph").SendAsync(request, ct);
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                subscription = null;
                authorizationRejected = true;
                return false;
            }
            if (response.StatusCode == HttpStatusCode.NotFound)
                return true;
            if (!response.IsSuccessStatusCode)
                return false;

            var message = await response.Content.ReadFromJsonAsync<GraphMessage>(Json, ct);
            if (message is null || message.Id != id)
                return false;
            if (message.ParentFolderId != active.InboxId || message.ReceivedDateTime < active.Cutoff)
                return true;

            await SaveMessageAsync(path, message, ct);
            // El cliente vuelve a leer el historial autenticado cuando recibe esta señal.
            await hub.Clients.Group(ownerId.ToString("N")).SendAsync("OutlookHistoryChanged", CancellationToken.None);
            return true;
        }
        finally { operations.Release(); }
    }

    internal async Task<bool> StopAsync(CancellationToken ct)
    {
        await operations.WaitAsync(ct);
        try { return await StopSubscriptionAsync(ct); }
        finally { operations.Release(); }
    }

    internal async Task<IReadOnlyList<OutlookAlert>> ReadHistoryAsync(CancellationToken ct)
    {
        if (PollingEnabled && directReadConnection is not null)
            await RefreshPolledAlertsAsync(ct);

        return await ReadSavedAlertsAsync(ct);
    }

    private async Task<DateTimeOffset> ReadPollingCutoffAsync(DateTimeOffset now, CancellationToken ct)
    {
        var alerts = await ReadStoredAlertsAsync(ct);
        var latest = alerts.Where(alert => alert.MessageId is not null && alert.ReceivedAt <= now)
            .Select(alert => (DateTimeOffset?)alert.ReceivedAt).Max();
        if (latest is { } receivedAt)
            return receivedAt;

        var checkpoint = Path.Combine(historyDirectory, ".polling-start");
        if (File.Exists(checkpoint) &&
            DateTimeOffset.TryParseExact(await File.ReadAllTextAsync(checkpoint, ct), "O",
                System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None,
                out var startedAt) && startedAt <= now)
            return startedAt;

        Directory.CreateDirectory(historyDirectory);
        var temporary = checkpoint + ".tmp";
        await File.WriteAllTextAsync(temporary, now.ToString("O"), ct);
        File.Move(temporary, checkpoint, overwrite: true);
        return now;
    }

    private async Task<IReadOnlyList<StoredAlert>> ReadStoredAlertsAsync(CancellationToken ct)
    {
        if (!Directory.Exists(historyDirectory))
            return [];

        var alerts = new List<StoredAlert>();
        foreach (var file in Directory.EnumerateFiles(historyDirectory, "*.json"))
        {
            await using var stream = File.OpenRead(file);
            var alert = await JsonSerializer.DeserializeAsync<StoredAlert>(stream, Json, ct);
            if (alert is not null)
                alerts.Add(alert);
        }

        return alerts;
    }

    private async Task<IReadOnlyList<OutlookAlert>> ReadSavedAlertsAsync(CancellationToken ct)
    {
        var alerts = await ReadStoredAlertsAsync(ct);
        var results = classification is null ? null : await classification.ReadResultsAsync(
            ownerId, "individual", alerts.Select(alert => alert.MessageId).OfType<string>().ToArray(), ct);
        return alerts.OrderByDescending(alert => alert.ReceivedAt).Select(alert =>
            new OutlookAlert(alert.Id, alert.Sender, alert.Subject, alert.ReceivedAt,
                ReadContentEnabled && alert.MessageId is not null,
                alert.MessageId is { } messageId ? results?.GetValueOrDefault(messageId) : null)).ToArray();
    }

    /*
     * PROCESO: LEER UN CORREO A PETICIÓN DEL USUARIO
     * Paso 1. Resolver el mensaje desde un aviso del propietario (ReadStoredAlertAsync).
     * Paso 2. Solicitar el cuerpo en texto y verificar que el mensaje siga en Inbox.
     */
    internal async Task<IResult> ReadContentAsync(string alertId, CancellationToken ct)
    {
        if (!ReadContentEnabled)
            return Results.NotFound();
        var active = Active;
        var direct = directReadConnection;
        var token = active?.Token;
        if (token is null && direct is { } access && access.ExpiresAt > DateTimeOffset.UtcNow)
            token = access.Token;
        if (token is null)
            return Results.Conflict(new { message = "Vuelve a conectar Outlook para leer el correo." });
        if (alertId.Length != 64 || !alertId.All(c => c is >= '0' and <= '9' or >= 'A' and <= 'F'))
            return Results.NotFound();

        var alert = await ReadStoredAlertAsync(alertId, ct);
        if (alert?.MessageId is not { Length: > 0 } messageId)
            return Results.NotFound();

        var resource = $"me/messages/{Uri.EscapeDataString(messageId)}?$select=id,parentFolderId,body";
        using var request = CreateRequest(HttpMethod.Get, resource, token);
        request.Headers.TryAddWithoutValidation("Prefer", "outlook.body-content-type=\"text\"");
        using var response = await clients.CreateClient("OutlookGraph").SendAsync(request, ct);
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return Results.NotFound();
        if (!response.IsSuccessStatusCode)
            return Results.StatusCode(StatusCodes.Status502BadGateway);

        var message = await response.Content.ReadFromJsonAsync<ContentMessage>(Json, ct);
        if (!IsCurrentReadConnection(active, direct))
            return Results.Conflict(new { message = "La conexión de Outlook cambió. Intenta de nuevo." });
        if (message is null || message.Id != messageId || message.ParentFolderId != (active?.InboxId ?? direct?.InboxId))
            return Results.NotFound();
        if (message.Body is null || !string.Equals(message.Body.ContentType, "text", StringComparison.OrdinalIgnoreCase))
            return Results.StatusCode(StatusCodes.Status502BadGateway);

        return Results.Ok(new ReadableBody(message.Body.Content ?? ""));
    }

    internal async Task<(string Subject, string Body)?> ReadForClassificationAsync(string messageId, CancellationToken ct)
    {
        var alertId = Path.GetFileNameWithoutExtension(AlertPath(messageId));
        var alert = await ReadStoredAlertAsync(alertId, ct);
        if (alert?.MessageId != messageId)
            return null;

        var result = await ReadContentAsync(alertId, ct);
        return result is IValueHttpResult { Value: ReadableBody body } ? (alert.Subject, body.Content) : null;
    }

    private sealed record ReadableBody(string Content);

    #endregion

    #region Métodos accesorios

    /*
     * PROCESO: RECUPERAR AVISOS SIN WEBHOOK
     * Paso 1. Consultar los metadatos recientes de Inbox (ReadInboxPageAsync).
     * Paso 2. Guardar solo los avisos nuevos de la conexión actual (SaveMessageAsync).
     */
    private async Task RefreshPolledAlertsAsync(CancellationToken ct)
    {
        await operations.WaitAsync(ct);
        try
        {
            var now = DateTimeOffset.UtcNow;
            if (directReadConnection is not { } access || access.ExpiresAt <= now || now < nextPollAt)
                return;

            nextPollAt = now.AddSeconds(10);
            var filter = Uri.EscapeDataString($"receivedDateTime ge {access.Cutoff.UtcDateTime:O}");
            var fields = "id,parentFolderId,from,subject,receivedDateTime";
            var next = new Uri(graphRoot, $"me/mailFolders/inbox/messages?$select={fields}&$filter={filter}&$top=50");
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
            deadline.CancelAfter(TimeSpan.FromSeconds(10));
            while (next is not null && access.ExpiresAt > DateTimeOffset.UtcNow)
            {
                var page = await ReadInboxPageAsync(next, access.Token, deadline.Token);
                if (page is null)
                    return;

                foreach (var message in page.Value ?? [])
                {
                    if (string.IsNullOrEmpty(message.Id) || message.ParentFolderId != access.InboxId ||
                        message.ReceivedDateTime < access.Cutoff)
                        continue;

                    var path = AlertPath(message.Id);
                    if (!File.Exists(path))
                        await SaveMessageAsync(path, message, deadline.Token);
                }

                next = Uri.TryCreate(page.NextLink, UriKind.Absolute, out var continuation) &&
                    graphRoot.IsBaseOf(continuation) && continuation.UserInfo.Length == 0
                    ? continuation
                    : null;
            }
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            // El próximo refresco puede continuar recuperando avisos con la misma ventana.
        }
        catch (HttpRequestException)
        {
            // Conservar el historial ante fallos transitorios de Graph.
        }
        finally { operations.Release(); }
    }

    private async Task<InboxPage?> ReadInboxPageAsync(Uri next, string token, CancellationToken ct)
    {
        using var request = CreateRequest(HttpMethod.Get, next.AbsoluteUri, token);
        using var response = await clients.CreateClient("OutlookGraph").SendAsync(request, ct);
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            directReadConnection = null;
            authorizationRejected = true;
        }

        if (response.StatusCode == HttpStatusCode.TooManyRequests &&
            response.Headers.RetryAfter is { } retryAfter)
            nextPollAt = retryAfter.Date ?? (DateTimeOffset.UtcNow + (retryAfter.Delta ?? TimeSpan.FromSeconds(15)));

        return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<InboxPage>(Json, ct)
            : null;
    }

    private async Task SaveMessageAsync(string path, GraphMessage message, CancellationToken ct)
    {
        if (classification is not null && !string.IsNullOrEmpty(message.Id))
            await classification.EnqueueAsync(ownerId, message.Id, null, ct);

        await SaveAlertAsync(path, new StoredAlert(Path.GetFileNameWithoutExtension(path),
            message.From?.EmailAddress?.Name ?? message.From?.EmailAddress?.Address ?? "Remitente desconocido",
            message.Subject ?? "(Sin asunto)", message.ReceivedDateTime, message.Id), ct);
    }

    private bool IsCurrentReadConnection(Subscription? active, ReadConnection? direct) =>
        active is not null
            ? Active?.Id == active.Id
            : direct is not null && ReferenceEquals(directReadConnection, direct) && direct.ExpiresAt > DateTimeOffset.UtcNow;

    private Uri? GetNotificationUrl()
    {
        var value = configuration["Outlook:NotificationUrl"];
        if (string.IsNullOrWhiteSpace(value))
            return null;

        if (!Uri.TryCreate(value, UriKind.Absolute, out var url) || url.Scheme != "https" ||
            url.IsLoopback || url.UserInfo.Length != 0 || url.Query.Length != 0 || url.Fragment.Length != 0 ||
            url.AbsolutePath != configuration["Outlook:Webhook:Path"])
            throw new InvalidOperationException("Outlook:NotificationUrl debe ser HTTPS y apuntar a la ruta del webhook.");
        return url;
    }

    private async Task<bool> StopSubscriptionAsync(CancellationToken ct)
    {
        authorizationRejected = false;
        directReadConnection = null;
        var previous = Active;
        subscription = null;
        if (previous is null)
            return true;

        using var request = CreateRequest(HttpMethod.Delete, $"subscriptions/{previous.Id:D}", previous.Token);
        using var response = await clients.CreateClient("OutlookGraph").SendAsync(request, ct);
        return response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.NotFound;
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string relative, string token)
    {
        var request = new HttpRequestMessage(method, new Uri(graphRoot, relative));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.TryAddWithoutValidation("Prefer", "IdType=\"ImmutableId\"");
        return request;
    }

    private async Task<StoredAlert?> ReadStoredAlertAsync(string alertId, CancellationToken ct)
    {
        var file = Path.Combine(historyDirectory, alertId + ".json");
        if (!File.Exists(file))
            return null;

        await using var stream = File.OpenRead(file);
        return await JsonSerializer.DeserializeAsync<StoredAlert>(stream, Json, ct);
    }

    private string AlertPath(string id) => Path.Combine(historyDirectory,
        Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(id))) + ".json");

    private async Task SaveAlertAsync(string path, StoredAlert alert, CancellationToken ct)
    {
        Directory.CreateDirectory(historyDirectory);
        var temporary = path + ".tmp";
        try
        {
            await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(alert, Json), ct);
            File.Move(temporary, path);
        }
        finally { File.Delete(temporary); }
    }

    #endregion

    internal sealed record ReceptionStatus(string State, DateTimeOffset? ExpiresAt);
    internal sealed record Subscription(Guid Id, string ClientState, string InboxId, string Token,
        DateTimeOffset Cutoff, DateTimeOffset ExpiresAt);
    private sealed record ReadConnection(string Token, string InboxId, DateTimeOffset Cutoff, DateTimeOffset ExpiresAt);
    private sealed record InboxPage(GraphMessage[]? Value,
        [property: System.Text.Json.Serialization.JsonPropertyName("@odata.nextLink")] string? NextLink);
    private sealed record CreatedSubscription(string Id, DateTimeOffset ExpirationDateTime);
    private sealed record GraphMessage(string Id, string ParentFolderId, Sender? From, string? Subject,
        DateTimeOffset ReceivedDateTime);
    private sealed record Sender(EmailIdentity? EmailAddress);
    private sealed record EmailIdentity(string? Name, string? Address);
    private sealed record StoredAlert(string Id, string Sender, string Subject, DateTimeOffset ReceivedAt, string? MessageId);
    private sealed record ContentMessage(string Id, string ParentFolderId, MessageBody? Body);
    private sealed record MessageBody(string ContentType, string? Content);
    internal sealed record OutlookAlert(string Id, string Sender, string Subject, DateTimeOffset ReceivedAt, bool CanReadContent = false,
        OutlookClassificationResult? Classification = null);
}

internal sealed class OutlookMailboxes(IServiceProvider services, IReadOnlySet<Guid> allowedAccounts)
{
    private readonly ConcurrentDictionary<Guid, OutlookAlertPilot> mailboxes = new();

    internal bool Allows(Guid accountId) => allowedAccounts.Contains(accountId);

    internal OutlookAlertPilot ForAccount(Guid accountId)
    {
        if (!Allows(accountId))
            throw new InvalidOperationException("La cuenta no está autorizada para el piloto.");

        return mailboxes.GetOrAdd(accountId,
            id => ActivatorUtilities.CreateInstance<OutlookAlertPilot>(services, id));
    }

    internal OutlookAlertPilot ForUser(System.Security.Claims.ClaimsPrincipal user) =>
        ForAccount(Guid.Parse(user.FindFirst("oid")!.Value));

    internal bool IsConfigured => ForAccount(allowedAccounts.First()).IsConfigured;

    internal IEnumerable<OutlookAlertPilot> ConnectedMailboxes => mailboxes.Values;
}

internal sealed class OutlookAlertsHub(OutlookMailboxes mailboxes) : Hub
{
    public override Task OnConnectedAsync() =>
        Groups.AddToGroupAsync(Context.ConnectionId,
            mailboxes.ForUser(Context.User!).OwnerId.ToString("N"));
}
