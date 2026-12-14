using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;

internal sealed class OutlookAlertPilot(IHttpClientFactory clients, IConfiguration configuration,
    IWebHostEnvironment environment, IHubContext<OutlookAlertsHub> hub)
{
    private const string GraphRoot = "https://graph.microsoft.com/v1.0/";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly SemaphoreSlim operations = new(1);
    private readonly string historyDirectory = Path.Combine(environment.ContentRootPath, "data", "outlook-alerts",
        Guid.Parse(configuration["Outlook:OwnerObjectId"]!).ToString("N"));
    private volatile Subscription? subscription;
    private volatile bool authorizationRejected;

    internal string WorkItemsDirectory => historyDirectory + "-work";

    internal bool HasAlert(string id) => File.Exists(Path.Combine(historyDirectory, id + ".json"));

    internal bool ReadContentEnabled => configuration.GetValue<bool>("Outlook:ReadContent");

    internal bool IsConfigured => GetNotificationUrl() is not null;

    internal Subscription? Active =>
        subscription is { } active && active.ExpiresAt > DateTimeOffset.UtcNow ? active : null;

    internal ReceptionStatus GetReceptionStatus()
    {
        if (subscription is { } current)
            return new(current.ExpiresAt > DateTimeOffset.UtcNow ? "active" : "expired", current.ExpiresAt);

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
            return true;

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

            var alert = new OutlookAlert(Path.GetFileNameWithoutExtension(path),
                message.From?.EmailAddress?.Name ?? message.From?.EmailAddress?.Address ?? "Remitente desconocido",
                message.Subject ?? "(Sin asunto)", message.ReceivedDateTime);
            await SaveAlertAsync(path, new StoredAlert(alert.Id, alert.Sender, alert.Subject, alert.ReceivedAt, id), ct);
            // El cliente vuelve a leer el historial autenticado cuando recibe esta señal.
            await hub.Clients.All.SendAsync("OutlookHistoryChanged", CancellationToken.None);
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
        if (!Directory.Exists(historyDirectory))
            return [];

        var alerts = new List<OutlookAlert>();
        foreach (var file in Directory.EnumerateFiles(historyDirectory, "*.json"))
        {
            await using var stream = File.OpenRead(file);
            var alert = await JsonSerializer.DeserializeAsync<StoredAlert>(stream, Json, ct);
            if (alert is not null)
                alerts.Add(new OutlookAlert(alert.Id, alert.Sender, alert.Subject, alert.ReceivedAt,
                    ReadContentEnabled && alert.MessageId is not null));
        }
        return alerts.OrderByDescending(alert => alert.ReceivedAt).ToArray();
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
        if (Active is not { } active)
            return Results.Conflict(new { message = "Vuelve a conectar Outlook para leer el correo." });
        if (alertId.Length != 64 || !alertId.All(c => c is >= '0' and <= '9' or >= 'A' and <= 'F'))
            return Results.NotFound();

        var alert = await ReadStoredAlertAsync(alertId, ct);
        if (alert?.MessageId is not { Length: > 0 } messageId)
            return Results.NotFound();

        var resource = $"me/messages/{Uri.EscapeDataString(messageId)}?$select=id,parentFolderId,body";
        using var request = CreateRequest(HttpMethod.Get, resource, active.Token);
        request.Headers.TryAddWithoutValidation("Prefer", "outlook.body-content-type=\"text\"");
        using var response = await clients.CreateClient("OutlookGraph").SendAsync(request, ct);
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return Results.NotFound();
        if (!response.IsSuccessStatusCode)
            return Results.StatusCode(StatusCodes.Status502BadGateway);

        var message = await response.Content.ReadFromJsonAsync<ContentMessage>(Json, ct);
        if (Active?.Id != active.Id)
            return Results.Conflict(new { message = "La conexión de Outlook cambió. Intenta de nuevo." });
        if (message is null || message.Id != messageId || message.ParentFolderId != active.InboxId)
            return Results.NotFound();
        if (message.Body is null || !string.Equals(message.Body.ContentType, "text", StringComparison.OrdinalIgnoreCase))
            return Results.StatusCode(StatusCodes.Status502BadGateway);

        return Results.Ok(new { content = message.Body.Content ?? "" });
    }

    #endregion

    #region Métodos accesorios

    private Uri? GetNotificationUrl()
    {
        var value = configuration["Outlook:NotificationUrl"];
        if (string.IsNullOrWhiteSpace(value))
            return null;

        if (!Uri.TryCreate(value, UriKind.Absolute, out var url) || url.Scheme != "https" ||
            url.IsLoopback || url.UserInfo.Length != 0 || url.Query.Length != 0 || url.Fragment.Length != 0 ||
            url.AbsolutePath != "/graph/outlook/notifications")
            throw new InvalidOperationException("Outlook:NotificationUrl debe ser HTTPS y apuntar a la ruta del webhook.");
        return url;
    }

    private async Task<bool> StopSubscriptionAsync(CancellationToken ct)
    {
        authorizationRejected = false;
        var previous = Active;
        subscription = null;
        if (previous is null)
            return true;

        using var request = CreateRequest(HttpMethod.Delete, $"subscriptions/{previous.Id:D}", previous.Token);
        using var response = await clients.CreateClient("OutlookGraph").SendAsync(request, ct);
        return response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.NotFound;
    }

    private static HttpRequestMessage CreateRequest(HttpMethod method, string relative, string token)
    {
        var request = new HttpRequestMessage(method, GraphRoot + relative);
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
    private sealed record CreatedSubscription(string Id, DateTimeOffset ExpirationDateTime);
    private sealed record GraphMessage(string Id, string ParentFolderId, Sender? From, string? Subject,
        DateTimeOffset ReceivedDateTime);
    private sealed record Sender(EmailIdentity? EmailAddress);
    private sealed record EmailIdentity(string? Name, string? Address);
    private sealed record StoredAlert(string Id, string Sender, string Subject, DateTimeOffset ReceivedAt, string? MessageId);
    private sealed record ContentMessage(string Id, string ParentFolderId, MessageBody? Body);
    private sealed record MessageBody(string ContentType, string? Content);
    internal sealed record OutlookAlert(string Id, string Sender, string Subject, DateTimeOffset ReceivedAt, bool CanReadContent = false);
}

internal sealed class OutlookAlertsHub : Hub { }
