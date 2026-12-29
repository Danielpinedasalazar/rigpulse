namespace RigPulse.Core;

// The simulator, KPI calculator and analyzer share these definitions.
// A static class needs no instance.
// Each readonly field is assigned once and reused across calls within this process.
public static class Limits
{
    // ------------------------------------------------------------
    // STEP 1: Define the normal range and alarm threshold for each sensor.
    // ------------------------------------------------------------

    // The declared type supplies the missing type in new(...).
    // Named arguments identify which of the three numbers is the upper alarm threshold.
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

    // ------------------------------------------------------------
    // STEP 2: Collect the limits for lookup by sensor name.
    // ------------------------------------------------------------

    // The collection expression [ ... ] groups the five references for lookup.
    // Its interface exposes indexing and enumeration without an Add method.
    public static IReadOnlyList<MetricLimit> All { get; } =
        [Rpm, Torque, WeightOnBit, Vibration, Temperature];

    // ------------------------------------------------------------
    // STEP 3: Resolve a name or reject an unknown metric.
    // ------------------------------------------------------------

    // For("vibration") returns the Vibration definition.
    // The lambda compares each limit's name ignoring case.
    // FirstOrDefault gives null on a miss, so ?? evaluates the throw only then. nameof supplies
    // the parameter name for the error.
    public static MetricLimit For(string metric) =>
        // l represents one MetricLimit in All. Compare its Metric to the requested name.
        All.FirstOrDefault(l => l.Metric.Equals(metric, StringComparison.OrdinalIgnoreCase))
            // If no entry matches, report the invalid argument instead of returning null.
            ?? throw new ArgumentException($"Unknown metric '{metric}'.", nameof(metric));
}
