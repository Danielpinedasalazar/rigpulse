namespace RigPulse.Core;

// One set of thresholds per sensor.
// For vibration the normal band is 0.5 through 2.0 and the alarm maximum is 3.0.
// The two tests answer different questions.
// Metric = sensor name. NormalMin and NormalMax include both boundaries.
// AlarmMax is the highest value allowed before IsAlarm becomes true.
public record MetricLimit(string Metric, double NormalMin, double NormalMax, double AlarmMax)
{
    // Both comparisons must pass (&&).
    // Equality at either edge is normal.
    public bool IsNormal(double value) => value >= NormalMin && value <= NormalMax;  // Example: 2.0 is normal for vibration.

    // Strict > leaves a gap.
    // At 2.5 and even 3.0 both methods return false.
    // Low values also fail this high-only alarm test.
    public bool IsAlarm(double value) => value > AlarmMax;  // At 3.0 this is still false.
}
