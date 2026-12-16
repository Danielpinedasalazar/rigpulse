namespace RigPulse.Core;

public static class Limits
{
    public static readonly MetricLimit Rpm = 
        new("Rpm", NormalMin: 100, NormalMax: 140, AlarmMax: 180);

    public static readonly MetricLimit Torque = 
        new("Torque", NormalMin: 15, NormalMax: 25, AlarmMax: 35);

    public static readonly MetricLimit WeightOnBit = 
        new("WeightOnBit", NormalMin: 80, NormalMax: 120, AlarmMax: 160);
    
    public static readonly MetricLimit Vibration = 
        new("Vibration", NormalMin: 0.5, NormalMax: 2.0, AlarmMax: 3.0);
    
    public static readonly MetricLimit Temperature = 
        new("Temperature", NormalMin: 60, NormalMax: 85, AlarmMax: 100);

    // a list of all 5 that can be read but not changed
    public static IReadOnlyList<MetricLimit> All { get; } = 
        [Rpm, Torque, WeightOnBit, Vibration, Temperature];

    // Find a rule by its name
    public static MetricLimit For(string metric) => 
        // first one whose name matches, ignoring case. "l" = each rule
        All.FirstOrDefault(l => l.Metric.Equals(metric, StringComparison.OrdinalIgnoreCase))    
            // none found? throw = stop with an error
            ?? throw new ArgumentException($"Unknown metric '{metric}'.", nameof(metric));
}