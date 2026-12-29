namespace RigPulse.Core.Models;

// The analyzer saves one row per detected reading and metric.
// A single sample can therefore lead to separate vibration and temperature alerts.
public class Alert
{
    public long Id { get; set; }                         // Primary key generated for this alert.
    public Guid RunId { get; set; }                      // Foreign key to Runs.Id.
    public long ReadingId { get; set; }                  // Foreign key to Readings.Id.
    public string Metric { get; set; } = string.Empty;   // Name of the sensor that triggered the alert.
    public double Value { get; set; }                    // The measured value at that reading.
    // The analyzer compares Value to the metric limit to determine Severity.
    // It never uses Score to decide between Warning and Critical.
    public double Score { get; set; }                    // ML.NET raw score.
    public AlertSeverity Severity { get; set; }          // Warning = 1, Critical = 2.
    public DateTimeOffset CreatedAt { get; set; }        // Detection time, used by the alert filters.
    public bool Acknowledged { get; set; }               // A new bool starts as false.
}
