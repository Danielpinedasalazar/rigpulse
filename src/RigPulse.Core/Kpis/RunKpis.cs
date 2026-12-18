namespace RigPulse.Core.Kpis;

// the full answer for one run: how many readings, plus one MetricKpi per metric
public record RunKpis(
    int ReadingCount,           // how many readings we looked at
    List<MetricKpi> Metrics     // 5 items: Rpm, Torque, WeightOnBit, Vibration, Temperature
);