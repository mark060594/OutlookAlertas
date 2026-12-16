internal interface IOutlookClassificationQueue
{
    Task<IReadOnlyDictionary<string, OutlookClassificationResult>> ReadResultsAsync(
        Guid mailboxId, string mailboxType, IReadOnlyList<string> messageIds, CancellationToken ct);
    Task<IReadOnlyDictionary<string, OutlookClassificationResult[]>> ReadGroupResultsAsync(
        Guid mailboxId, IReadOnlyList<string> conversationIds, CancellationToken ct);
    Task EnqueueAsync(Guid mailboxId, string messageId, string? conversationId, CancellationToken ct);
}

internal sealed record OutlookClassificationResult(string Status, string? CategoryId, string? Decision, string? CategoryName = null, int? MessageCount = null);