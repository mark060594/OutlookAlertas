using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

internal static class OutlookWebhook
{
    #region Métodos principales

    /*
     * PROCESO: REGISTRAR EL RECEPTOR
     * Paso 1. Leer configuración explícita del receptor.
     * Paso 2. Registrar una ruta con límite de tamaño.
     */
    internal static void MapReceiver(WebApplication app)
    {
        var settings = app.Configuration.GetSection("Outlook:Webhook");
        if (!settings.GetValue<bool>("Enabled") ||
            (app.Configuration.GetValue<bool>("Outlook:Enabled") &&
             !string.IsNullOrWhiteSpace(app.Configuration["Outlook:NotificationUrl"])))
            return;

        if (!Guid.TryParse(settings["TenantId"], out var tenantId) ||
            !Guid.TryParse(settings["SubscriptionId"], out var subscriptionId) ||
            !Guid.TryParse(settings["OwnerObjectId"], out var ownerId) ||
            settings["ClientState"] is not { Length: >= 32 and <= 128 } clientState)
            throw new InvalidOperationException("Falta la configuración del receptor de Outlook.");

        var directory = Path.GetFullPath(settings["InboxDirectory"]!, app.Environment.ContentRootPath);
        app.MapPost(app.Configuration["Outlook:Webhook:Path"]!, (HttpRequest request, HttpResponse response, CancellationToken ct) =>
        {
            response.Headers["X-Content-Type-Options"] = "nosniff";
            response.Headers.CacheControl = "no-store";
            return ReceiveAsync(request, tenantId, subscriptionId, ownerId, clientState, directory, ct);
        }).WithMetadata(new RequestSizeLimitAttribute(64 * 1024));
    }

    internal static void MapLiveReceiver(WebApplication app, OutlookMailboxes mailboxes)
    {
        var tenant = Guid.Parse(app.Configuration["Outlook:TenantId"]!);
        app.MapPost(app.Configuration["Outlook:Webhook:Path"]!, async (HttpRequest request, HttpResponse response, CancellationToken ct) =>
        {
            response.Headers["X-Content-Type-Options"] = "nosniff";
            response.Headers.CacheControl = "no-store";
            if (request.Query.TryGetValue("validationToken", out var validation))
                return validation.Count == 1 && validation[0] is { Length: > 0 and <= 2048 } token
                    ? Results.Text(token, "text/plain", Encoding.UTF8)
                    : Results.BadRequest();

            if (!request.HasJsonContentType())
                return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);
            NotificationBatch? batch;
            try { batch = await request.ReadFromJsonAsync<NotificationBatch>(ct); }
            catch (JsonException) { return Results.BadRequest(); }

            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
            deadline.CancelAfter(TimeSpan.FromSeconds(7));
            if (batch?.Value is not { Length: > 0 and <= 100 } events)
                return Results.BadRequest();
            var activeSubscriptions = new Dictionary<Guid, (OutlookAlertPilot Mailbox, OutlookAlertPilot.Subscription Active)>();
            foreach (var mailbox in mailboxes.ConnectedMailboxes)
                if (mailbox.Active is { } active)
                    activeSubscriptions.Add(active.Id, (mailbox, active));

            var deliveries = new List<(OutlookAlertPilot Mailbox, Guid SubscriptionId, string MessageId)>();
            foreach (var item in events)
            {
                if (!Guid.TryParse(item?.SubscriptionId, out var id))
                    return Results.BadRequest();
                if (!activeSubscriptions.TryGetValue(id, out var target))
                    continue;
                if (!IsExpected(item, tenant, id, target.Mailbox.OwnerId, target.Active.ClientState))
                    return Results.BadRequest();
                deliveries.Add((target.Mailbox, id, item!.ResourceData!.Id!));
            }

            try
            {
                foreach (var delivery in deliveries)
                    if (!await delivery.Mailbox.IngestAsync(delivery.SubscriptionId, delivery.MessageId, deadline.Token))
                        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            }
            catch (OperationCanceledException) when (deadline.IsCancellationRequested && !ct.IsCancellationRequested)
            {
                return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            }
            return deliveries.Count == events.Length
                ? Results.Accepted()
                : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }).WithMetadata(new RequestSizeLimitAttribute(64 * 1024));
    }

    #endregion

    #region Métodos accesorios

    // PASOS: RECIBIR UNA ENTREGA
    // 1. Responder al desafío de Graph como texto.
    // 2. Validar el lote completo antes de registrar sus eventos.
    // 3. Confirmar solo después de la escritura durable (SaveReceiptAsync).
    private static async Task<IResult> ReceiveAsync(HttpRequest request, Guid tenantId,
        Guid subscriptionId, Guid ownerId, string clientState, string directory, CancellationToken ct)
    {
        if (request.Query.TryGetValue("validationToken", out var challenge))
            return challenge.Count == 1 && challenge[0] is { Length: > 0 and <= 2048 } token
                ? Results.Text(token, "text/plain", Encoding.UTF8)
                : Results.BadRequest();

        if (!request.HasJsonContentType())
            return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);

        NotificationBatch? batch;
        try
        {
            batch = await request.ReadFromJsonAsync<NotificationBatch>(ct);
        }
        catch (JsonException)
        {
            return Results.BadRequest();
        }

        if (batch?.Value is not { Length: > 0 and <= 100 } notifications)
            return Results.BadRequest();

        if (notifications.Any(item => !IsExpected(item, tenantId, subscriptionId, ownerId, clientState)))
            return Results.BadRequest();

        Directory.CreateDirectory(directory);
        foreach (var item in notifications)
            await SaveReceiptAsync(directory, tenantId, item!.ResourceData!.Id!, ct);

        return Results.Accepted();
    }

    private static bool IsExpected(Notification? item, Guid tenantId, Guid subscriptionId, Guid ownerId, string clientState)
    {
        return item is { ChangeType: "created", ResourceData: { Id: { Length: > 0 and <= 1024 } id } } &&
            Guid.TryParse(item.SubscriptionId, out var actualSubscription) && actualSubscription == subscriptionId &&
            Guid.TryParse(item.TenantId, out var actualTenant) && actualTenant == tenantId &&
            item.ClientState is { Length: <= 128 } actualState &&
            CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(actualState), Encoding.UTF8.GetBytes(clientState)) &&
            item.Resource is { } resource && string.Equals(resource, $"Users/{ownerId:D}/Messages/{id}", StringComparison.OrdinalIgnoreCase);
    }

    private static async Task SaveReceiptAsync(string directory, Guid tenantId, string id, CancellationToken ct)
    {
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{tenantId:D}/{id}")));
        var target = Path.Combine(directory, key + ".json");
        if (File.Exists(target))
            return;

        var temporary = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            await using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await JsonSerializer.SerializeAsync(file, new Receipt(id, DateTimeOffset.UtcNow), cancellationToken: ct);
                file.Flush(flushToDisk: true);
            }
            try { File.Move(temporary, target); }
            catch (IOException) when (File.Exists(target)) { }
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    #endregion

    private sealed record NotificationBatch(Notification?[]? Value);
    private sealed record Notification(string? SubscriptionId, string? TenantId, string? ClientState,
        string? ChangeType, string? Resource, ResourceData? ResourceData);
    private sealed record ResourceData(string? Id);
    private sealed record Receipt(string MessageId, DateTimeOffset ReceivedAt);
}