namespace RigPulse.Core.Kpis;

// One summary for a run.
// With 300 samples, ReadingCount is 300 and Metrics still has five entries, one per sensor.
// The caller already knows which run it requested.
public record RunKpis(
    int ReadingCount,         // Number of ReadingDto objects supplied.
    List<MetricKpi> Metrics   // One summary for each of the five sensors.
);
