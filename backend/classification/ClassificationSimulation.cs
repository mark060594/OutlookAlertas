using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OutlookAlertas.Data;

namespace OutlookAlertas.Classification;

internal static class ClassificationSimulation
{
    internal static void MapRoutes(RouteGroupBuilder routes)
    {
        routes.MapPost("", async (
            SimulatedMail request, OutlookAlertasDbContext db, IWebHostEnvironment environment,
            CancellationToken cancellationToken) =>
        {
            var catalogId = request.MailboxType switch
            {
                "individual" => "mi-buzon",
                "shared" => "breldevs",
                _ => null
            };

            if (catalogId is null || request.MailboxId == Guid.Empty || request.MessageId == Guid.Empty ||
                string.IsNullOrWhiteSpace(request.Subject) || request.Subject.Length > 500 ||
                string.IsNullOrWhiteSpace(request.Body) || request.Body.Length > 20000 ||
                request.PreviousMessages is { Length: > 10 } ||
                request.PreviousMessages?.Any(message => string.IsNullOrWhiteSpace(message) || message.Length > 4000) == true)
            {
                return Results.BadRequest(new { message = "Revisa el buzón, el identificador del correo y el límite de texto." });
            }

            var messageId = request.MessageId.ToString("D");
            var previousMessages = JsonSerializer.Serialize(request.PreviousMessages ?? []);
            var existing = await FindJob(db, request, messageId, cancellationToken);
            if (existing is not null)
                return ExistingResult(existing, request, previousMessages);

            var path = Path.Combine(environment.ContentRootPath, "classification", "catalogs", catalogId + ".json");
            await using var stream = File.OpenRead(path);
            using var catalog = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

            var job = new ClassificationJob
            {
                TenantId = Guid.Empty,
                MailboxType = request.MailboxType,
                MailboxId = request.MailboxId,
                MessageId = messageId,
                CatalogId = catalogId,
                CatalogVersion = catalog.RootElement.GetProperty("version").GetInt32(),
                SimulatedMessage = new SimulatedClassificationMessage
                {
                    Subject = request.Subject,
                    Body = request.Body,
                    PreviousMessagesJson = previousMessages
                }
            };

            db.ClassificationJobs.Add(job);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 })
            {
                db.ChangeTracker.Clear();
                existing = await FindJob(db, request, messageId, cancellationToken);
                if (existing is null)
                    throw;
                return ExistingResult(existing, request, previousMessages);
            }

            return Results.Json(Summary(job), statusCode: StatusCodes.Status201Created);
        });

        routes.MapGet("/{jobId:long}", async (long jobId, OutlookAlertasDbContext db, CancellationToken cancellationToken) =>
        {
            var job = await db.ClassificationJobs.AsNoTracking().SingleOrDefaultAsync(
                item => item.JobId == jobId && item.TenantId == Guid.Empty && item.SimulatedMessage != null,
                cancellationToken);
            return job is null ? Results.NotFound() : Results.Ok(Summary(job));
        });
    }

    private static Task<ClassificationJob?> FindJob(
        OutlookAlertasDbContext db, SimulatedMail request, string messageId, CancellationToken cancellationToken) =>
        db.ClassificationJobs.AsNoTracking().Include(item => item.SimulatedMessage).SingleOrDefaultAsync(
            item => item.TenantId == Guid.Empty && item.MailboxType == request.MailboxType &&
                    item.MailboxId == request.MailboxId && item.MessageId == messageId,
            cancellationToken);

    private static IResult ExistingResult(ClassificationJob job, SimulatedMail request, string previousMessages) =>
        job.SimulatedMessage is { } message && message.Subject == request.Subject &&
        message.Body == request.Body && message.PreviousMessagesJson == previousMessages
            ? Results.Ok(Summary(job))
            : Results.Conflict(new { message = "El identificador ya se usó con otro contenido." });

    private static object Summary(ClassificationJob job) =>
        new { job.JobId, job.MailboxType, job.MessageId, job.CatalogId, job.CatalogVersion, job.Status, job.CategoryId, job.Decision };
}

internal sealed record SimulatedMail(
    string MailboxType, Guid MailboxId, Guid MessageId, string Subject, string Body, string[]? PreviousMessages);
