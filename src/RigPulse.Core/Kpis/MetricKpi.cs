namespace RigPulse.Core.Kpis;

// the numbers for one metric (for example vibration)
// Example: new MetricKpi("Vibration", 1.4, 3.4, 12.0, 5)
// record = small data holder
public record MetricKpi(
    string Metric,              // which metric: "Vibration"
    double Average,             // mean of all values
    double Max,                 // biggest value seen
    double SecondsAboveAlarm,    // how long the value stay over the alarm limit
    int AlarmCount              // how many readings where over the alarm limit
);