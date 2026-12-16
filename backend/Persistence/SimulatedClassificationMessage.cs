namespace OutlookAlertas.Data;

public sealed class SimulatedClassificationMessage
{
    public long JobId { get; set; }
    public string Subject { get; set; } = null!;
    public string Body { get; set; } = null!;
    public string PreviousMessagesJson { get; set; } = null!;
}
