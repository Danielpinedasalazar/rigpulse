namespace RigPulse.Core.Kpis;

// Statistics for one sensor across the supplied samples.
// Average weights each reading equally and Max is the largest observed value.
public record MetricKpi(
    string Metric,    // Name from the corresponding MetricLimit.
    double Average,   // Sum of values divided by sample count.
    double Max,       // Largest measurement in the series.
    // Example: a high sample at second 1 followed by a normal one at second 4
    // contributes 3 seconds to SecondsAboveAlarm and 1 to AlarmCount.
    double SecondsAboveAlarm,   // Estimated duration across high intervals.
    int AlarmCount              // Number of individual samples over AlarmMax.
);
