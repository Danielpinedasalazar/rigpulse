namespace RigPulse.Core;

// the rule for one sensor
// a name, the healthy range and the danger line
public record MetricLimit(string Metric, double NormalMin, double NormalMax, double AlarmMax)
{
    // is the value inside healthy range?
    public bool IsNormal(double value) => value >= NormalMin && value <= NormalMax;

    // is it above the danger line?
    public bool IsAlarm(double value) => value > AlarmMax;
}