using RigPulse.Core;
using RigPulse.Core.Dtos;       // for ReadingDto
using RigPulse.Core.Kpis;

namespace RigPulse.Core.Kpis;

public static class KpiCalculator
{
    // the one pubic door: readings in, numbers out
    public static RunKpis Calculate(IReadOnlyList<ReadingDto> readings)
    {
        // put the readings in time order (oldest first) so "the next one" makes sense
        var sorted = readings.OrderBy(r => r.Timestamp).ToList();

        // one MetricKpi per metric
        // "r => r.Rpm" is a tiny function: : "given a reading r, give its Rpm"
        // That way ONE method can work for all 5 metrics
        var metrics = new List<MetricKpi>
        {
            ForMetric(Limits.Rpm, sorted, r => r.Rpm),
            ForMetric(Limits.Torque, sorted, r => r.Torque),
            ForMetric(Limits.WeightOnBit, sorted, r => r.WeightOnBit),
            ForMetric(Limits.Vibration, sorted, r => r.Vibration),
            ForMetric(Limits.Temperature, sorted, r => r.Temperature)
        };

        return new RunKpis(sorted.Count, metrics);
    }

    // The calculation for ONE metric.
    // Limit = the rule (name + alarm line)
    // sorted = readings in time order
    // getValue = how to pick this metric out of a reading
    private static MetricKpi ForMetric(
        MetricLimit limit,
        List<ReadingDto> sorted,
        Func<ReadingDto, double> getValue
    )
    {
        // no readings: Average() and Max( would crash on an empty list, so return zeros)
        if (sorted.Count == 0)
        {
            return new MetricKpi(limit.Metric, 0, 0, 0, 0);
        }

        // turn the readings into just the numbers of this metric
        // Example for Vibration: [1.2, 1.4, 3.4, 3.6, 1.3]
        var values = sorted.Select(getValue).ToList();

        int alarmCount = 0;
        double secondsAboveTheAlarm = 0;

        for (int i = 0; i < sorted.Count; i++)
        {
            // not over the alarm line? skip to the next reading
            if (!limit.IsAlarm(values[i]))
            {
                continue;
            }

            alarmCount++;

            // This reading is in alarm until the Next reading arrives,
            // so we add the time gap between them
            // The last reading has no exit one, so it adds nothing
            if (i + 1 < sorted.Count)
            {
                secondsAboveTheAlarm += (sorted[i + 1].Timestamp - sorted[i].Timestamp).TotalSeconds;
            }
        }

        return new MetricKpi(
            limit.Metric,
            values.Average(),
            values.Max(),
            secondsAboveTheAlarm,
            alarmCount
        );
    }
}