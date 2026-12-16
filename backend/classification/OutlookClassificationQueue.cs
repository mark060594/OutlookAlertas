using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OutlookAlertas.Data;

internal sealed class OutlookClassificationQueue(
    IServiceScopeFactory scopes, IConfiguration configuration, IWebHostEnvironment environment) : IOutlookClassificationQueue
{
    public async Task<IReadOnlyDictionary<string, OutlookClassificationResult>> ReadResultsAsync(
        Guid mailboxId, string mailboxType, IReadOnlyList<string> messageIds, CancellationToken ct)
    {
        if (messageIds.Count == 0)
            return new Dictionary<string, OutlookClassificationResult>();

        var tenantId = Guid.Parse(configuration["Outlook:TenantId"]!);
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OutlookAlertasDbContext>();
        var rows = await db.ClassificationJobs.AsNoTracking()
            .Where(job => job.TenantId == tenantId && job.MailboxType == mailboxType &&
                job.MailboxId == mailboxId && messageIds.Contains(job.MessageId))
            .Select(job => new { job.MessageId, job.Status, job.CategoryId, job.Decision })
            .ToListAsync(ct);
        var names = rows.Any(row => row.CategoryId is not null)
            ? await ReadCategoryNamesAsync(mailboxType == "individual" ? "mi-buzon" : "breldevs", ct)
            : [];
        return rows.ToDictionary(row => row.MessageId,
            row => CreateResult(row.Status, row.CategoryId, row.Decision, names));
    }

    public async Task<IReadOnlyDictionary<string, OutlookClassificationResult[]>> ReadGroupResultsAsync(
        Guid mailboxId, IReadOnlyList<string> conversationIds, CancellationToken ct)
    {
        if (conversationIds.Count == 0)
            return new Dictionary<string, OutlookClassificationResult[]>();

        var tenantId = Guid.Parse(configuration["Outlook:TenantId"]!);
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OutlookAlertasDbContext>();
        var rows = await db.ClassificationJobs.AsNoTracking()
            .Where(job => job.TenantId == tenantId && job.MailboxType == "shared" && job.MailboxId == mailboxId &&
                job.ConversationId != null && conversationIds.Contains(job.ConversationId))
            .GroupBy(job => new { job.ConversationId, job.Status, job.CategoryId })
            .Select(group => new
            {
                group.Key.ConversationId, group.Key.Status, group.Key.CategoryId, MessageCount = group.Count()
            }).ToListAsync(ct);
        var names = rows.Any(row => row.CategoryId is not null) ? await ReadCategoryNamesAsync("breldevs", ct) : [];
        return rows.GroupBy(row => row.ConversationId!, StringComparer.Ordinal).ToDictionary(
            thread => thread.Key,
            thread => thread.Select(row => CreateResult(row.Status, row.CategoryId, null, names) with
            {
                MessageCount = row.MessageCount
            }).ToArray(),
            StringComparer.Ordinal);
    }

    private async Task<Dictionary<string, string?>> ReadCategoryNamesAsync(string catalogId, CancellationToken ct)
    {
        var path = Path.Combine(environment.ContentRootPath, "classification", "catalogs", catalogId + ".json");
        await using var stream = File.OpenRead(path);
        using var catalog = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        return catalog.RootElement.GetProperty("categories").EnumerateArray().ToDictionary(
            category => category.GetProperty("id").GetString()!,
            category => category.GetProperty("name").GetString(), StringComparer.Ordinal);
    }

    private static OutlookClassificationResult CreateResult(
        string status, string? categoryId, string? decision, Dictionary<string, string?> names) =>
        new(status, categoryId, decision, categoryId is null ? null : names.GetValueOrDefault(categoryId));

    public async Task EnqueueAsync(Guid mailboxId, string messageId, string? conversationId, CancellationToken ct)
    {
        var mailboxType = conversationId is null ? "individual" : "shared";
        var catalogId = conversationId is null ? "mi-buzon" : "breldevs";
        var tenantId = Guid.Parse(configuration["Outlook:TenantId"]!);
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OutlookAlertasDbContext>();
        if (await db.ClassificationJobs.AnyAsync(job => job.TenantId == tenantId &&
            job.MailboxType == mailboxType && job.MailboxId == mailboxId && job.MessageId == messageId, ct))
            return;

        var path = Path.Combine(environment.ContentRootPath, "classification", "catalogs", catalogId + ".json");
        await using var stream = File.OpenRead(path);
        using var catalog = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        db.ClassificationJobs.Add(new ClassificationJob
        {
            TenantId = tenantId,
            MailboxType = mailboxType,
            MailboxId = mailboxId,
            MessageId = messageId,
            ConversationId = conversationId,
            CatalogId = catalogId,
            CatalogVersion = catalog.RootElement.GetProperty("version").GetInt32()
        });

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // Otra entrega del mismo mensaje se guardó entre la consulta y el intento de insertar.
        }
    }
}
