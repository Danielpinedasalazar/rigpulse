namespace RigPulse.Core.Models;

public class Alert
{
    public long Id { get; set; }

    public Guid RunId { get; set; }

    public long ReadingId { get; set; }

    public string Metric { get; set; } = string.Empty;

    public double Value { get; set; }

    public double Score { get; set; }

    public AlertSeverity Severity { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public bool Acknowledged { get; set; }
}