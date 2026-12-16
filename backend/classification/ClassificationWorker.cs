using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OutlookAlertas.Data;

namespace OutlookAlertas.Classification;

internal static class ClassificationWorker
{
    private const string Review = "requiere_revision";

    internal static void MapRoutes(RouteGroupBuilder routes, string token, bool developmentTools = false)
    {
        var expected = SHA256.HashData(Encoding.UTF8.GetBytes("Bearer " + token));
        routes.AddEndpointFilter(async (context, next) =>
        {
            var actual = SHA256.HashData(Encoding.UTF8.GetBytes(context.HttpContext.Request.Headers.Authorization.ToString()));
            if (!CryptographicOperations.FixedTimeEquals(expected, actual))
                return Results.Unauthorized();

            context.HttpContext.Response.Headers.CacheControl = "no-store";
            return await next(context);
        });
        routes.MapPost("/claim", (long? jobId, bool? simulatedOnly, string? mailboxType, OutlookAlertasDbContext db,
            IWebHostEnvironment environment, IServiceProvider services, IConfiguration configuration, CancellationToken ct) =>
            ClaimAsync(jobId, simulatedOnly, mailboxType, developmentTools, db, environment, services, configuration, ct));
        if (developmentTools)
            routes.MapPost("/{jobId:long}/preview", PreviewAsync);
        routes.MapPost("/{jobId:long}/result", (long jobId, WorkerResult result, OutlookAlertasDbContext db,
            IWebHostEnvironment environment, IConfiguration configuration, CancellationToken ct) =>
            CompleteAsync(jobId, result, developmentTools, db, environment, configuration, ct));
    }

    private static async Task<IResult> PreviewAsync(long jobId, OutlookAlertasDbContext db,
        IWebHostEnvironment environment, IServiceProvider services, IConfiguration configuration, CancellationToken ct)
    {
        if (!Guid.TryParse(configuration["Outlook:TenantId"], out var tenantId) || tenantId == Guid.Empty)
            return Results.NotFound();

        var job = await db.ClassificationJobs.AsNoTracking().SingleOrDefaultAsync(item =>
            item.JobId == jobId && item.TenantId == tenantId && item.MailboxType == "shared" &&
            (item.Status == "classified" || item.Status == "review"), ct);
        if (job?.ConversationId is not { } conversationId)
            return Results.NotFound();

        var group = services.GetService<OutlookGroupConversations>();
        if (group?.ClassifiableMailbox != job.MailboxId)
            return Results.Conflict(new { reason = "shared_mailbox_unavailable" });

        var catalog = await LoadCatalogAsync(environment, job, ct);
        if (catalog is null)
            return Results.Conflict(new { reason = "catalog_unavailable" });

        var mail = await group.ReadForClassificationAsync(job.MailboxId, conversationId, job.MessageId, ct);
        if (mail is not { } message)
            return Results.Conflict(new { reason = "message_unavailable" });

        return Results.Ok(new
        {
            job.JobId, priorCategory = job.CategoryId, priorDecision = job.Decision,
            message.Subject, message.Body, message.PreviousMessages, catalog
        });
    }

    private static async Task<IResult> ClaimAsync(
        long? jobId, bool? simulatedOnly, string? mailboxType, bool developmentTools, OutlookAlertasDbContext db,
        IWebHostEnvironment environment, IServiceProvider services,
        IConfiguration configuration, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        Guid.TryParse(configuration["Outlook:TenantId"], out var tenantId);
        var mailboxes = services.GetService<OutlookMailboxes>();
        var group = services.GetService<OutlookGroupConversations>();
        var readableGroup = group?.ClassifiableMailbox;
        var readableMailboxes = mailboxes?.ConnectedMailboxes
            .Where(mailbox => mailbox.CanReadForClassification)
            .Select(mailbox => mailbox.OwnerId)
            .ToArray() ?? [];
        var available = db.ClassificationJobs.Where(job =>
            ((developmentTools && job.TenantId == Guid.Empty) || (tenantId != Guid.Empty && job.TenantId == tenantId &&
                ((job.MailboxType == "individual" && readableMailboxes.Contains(job.MailboxId)) ||
                 (job.MailboxType == "shared" && job.MailboxId == readableGroup)))) &&
            (simulatedOnly != true || job.TenantId == Guid.Empty) &&
            (mailboxType == null || job.MailboxType == mailboxType) &&
            (jobId == null || job.JobId == jobId) &&
            ((job.Status == "pending" && job.AvailableAtUtc <= now) ||
                (job.Status == "running" && job.LeaseExpiresAtUtc <= now)));
        var candidate = await available.AsNoTracking().OrderBy(job => job.JobId).FirstOrDefaultAsync(ct);
        if (candidate is null)
            return Results.NoContent();

        var lease = Guid.NewGuid();
        var updated = await available.Where(job => job.JobId == candidate.JobId).ExecuteUpdateAsync(setters => setters
            .SetProperty(job => job.Status, "running")
            .SetProperty(job => job.LeaseToken, lease)
            .SetProperty(job => job.LeaseExpiresAtUtc, now.AddMinutes(5)), ct);
        if (updated != 1)
            return Results.NoContent();

        try
        {
            var catalog = await LoadCatalogAsync(environment, candidate, ct);
            if (catalog is null)
            {
                await ReleaseAsync(db, candidate.JobId, lease, ct);
                return Results.Conflict(new { reason = "catalog_unavailable" });
            }

            string? subject;
            string body;
            string[] previousMessages;
            if (candidate.TenantId == Guid.Empty)
            {
                var simulated = await db.Set<SimulatedClassificationMessage>().FindAsync([candidate.JobId], ct)
                    ?? throw new InvalidOperationException("Missing simulated message.");
                subject = simulated.Subject;
                body = simulated.Body;
                previousMessages = JsonSerializer.Deserialize<string[]>(simulated.PreviousMessagesJson) ?? [];
            }
            else
            {
                (string Subject, string Body, string[] PreviousMessages)? mail = null;
                if (candidate.MailboxType == "shared" && group is not null && candidate.ConversationId is { } conversationId)
                    mail = await group.ReadForClassificationAsync(candidate.MailboxId, conversationId, candidate.MessageId, ct);
                else if (candidate.MailboxType == "individual" && mailboxes?.Allows(candidate.MailboxId) == true &&
                    await mailboxes.ForAccount(candidate.MailboxId).ReadForClassificationAsync(candidate.MessageId, ct) is { } individual)
                    mail = (individual.Subject, individual.Body, []);
                if (mail is null)
                {
                    await ReleaseAsync(db, candidate.JobId, lease, ct);
                    return Results.NoContent();
                }
                (subject, body, previousMessages) = mail.Value;
            }

            var deliveredAt = DateTime.UtcNow;
            var delivered = await db.ClassificationJobs.Where(job => job.JobId == candidate.JobId &&
                job.Status == "running" && job.LeaseToken == lease && job.LeaseExpiresAtUtc > deliveredAt)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(job => job.AttemptCount, job => job.AttemptCount + 1)
                    .SetProperty(job => job.LeaseExpiresAtUtc, deliveredAt.AddMinutes(5)), ct);
            return delivered == 1 ? Results.Ok(new { candidate.JobId, lease, subject, body, previousMessages, catalog })
                : Results.NoContent();
        }
        catch (Exception error) when (error is HttpRequestException or IOException or JsonException)
        {
            await ReleaseAsync(db, candidate.JobId, lease, ct);
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    }

    private static async Task<IResult> CompleteAsync(long jobId, WorkerResult result, bool developmentTools,
        OutlookAlertasDbContext db, IWebHostEnvironment environment, IConfiguration configuration, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        Guid.TryParse(configuration["Outlook:TenantId"], out var tenantId);
        var owned = db.ClassificationJobs.Where(job => job.JobId == jobId && job.Status == "running" &&
            ((developmentTools && job.TenantId == Guid.Empty) || (tenantId != Guid.Empty && job.TenantId == tenantId)) &&
            job.LeaseToken == result.Lease && job.LeaseExpiresAtUtc > now);
        var job = await owned.AsNoTracking().FirstOrDefaultAsync(ct);
        if (job is null)
            return Results.Conflict();
        if (string.IsNullOrWhiteSpace(result.CategoryId))
            return Results.BadRequest();

        var review = result.CategoryId == Review;
        var catalog = await LoadCatalogAsync(environment, job, ct);
        if (!review && (catalog is null || !catalog.Categories.Any(category => category.Id == result.CategoryId)))
            return Results.BadRequest();

        var decision = review ? "Requiere revisión"
            : result.CategoryId == "seguimiento" ? "Dar seguimiento" : "Registrar clasificación";
        var status = review ? "review" : "classified";
        var updated = await owned.ExecuteUpdateAsync(setters => setters
            .SetProperty(item => item.Status, status)
            .SetProperty(item => item.CategoryId, review ? null : result.CategoryId)
            .SetProperty(item => item.Decision, decision)
            .SetProperty(item => item.FinishedAtUtc, now)
            .SetProperty(item => item.LeaseToken, (Guid?)null)
            .SetProperty(item => item.LeaseExpiresAtUtc, (DateTime?)null), ct);

        return updated == 1 ? Results.Ok(new { jobId, status, decision }) : Results.Conflict();
    }

    private static Task<int> ReleaseAsync(OutlookAlertasDbContext db, long jobId, Guid lease, CancellationToken ct) =>
        db.ClassificationJobs.Where(job => job.JobId == jobId && job.Status == "running" && job.LeaseToken == lease)
            .ExecuteUpdateAsync(setters => setters.SetProperty(job => job.Status, "pending")
                .SetProperty(job => job.AvailableAtUtc, DateTime.UtcNow.AddSeconds(10))
                .SetProperty(job => job.LeaseToken, (Guid?)null)
                .SetProperty(job => job.LeaseExpiresAtUtc, (DateTime?)null), ct);

    private static async Task<WorkerCatalog?> LoadCatalogAsync(
        IWebHostEnvironment environment, ClassificationJob job, CancellationToken ct)
    {
        if (job.CatalogId is not ("mi-buzon" or "breldevs"))
            return null;
        var path = Path.Combine(environment.ContentRootPath, "classification", "catalogs", job.CatalogId + ".json");
        await using var stream = File.OpenRead(path);
        var catalog = await JsonSerializer.DeserializeAsync<WorkerCatalog>(stream, JsonSerializerOptions.Web, ct);
        return catalog?.Version == job.CatalogVersion && catalog.CatalogId == job.CatalogId ? catalog : null;
    }

    private sealed record WorkerResult(Guid Lease, string CategoryId);
    private sealed record WorkerCatalog(string CatalogId, int Version, WorkerCategory[] Categories);
    private sealed record WorkerCategory(string Id, string Name, string Description, string[] Examples);
}
