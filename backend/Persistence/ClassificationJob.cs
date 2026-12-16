namespace OutlookAlertas.Data;

public sealed class ClassificationJob
{
    public long JobId { get; set; }
    public Guid TenantId { get; set; }
    public string MailboxType { get; set; } = null!;
    public Guid MailboxId { get; set; }
    public string MessageId { get; set; } = null!;
    public string? ConversationId { get; set; }
    public string CatalogId { get; set; } = null!;
    public int CatalogVersion { get; set; }
    public string Status { get; set; } = "pending";
    public int AttemptCount { get; set; }
    public DateTime AvailableAtUtc { get; set; }
    public Guid? LeaseToken { get; set; }
    public DateTime? LeaseExpiresAtUtc { get; set; }
    public string? CategoryId { get; set; }
    public string? Decision { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? FinishedAtUtc { get; set; }
    public SimulatedClassificationMessage? SimulatedMessage { get; set; }
}
