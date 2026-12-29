using RigPulse.Core;        // Shared sensor limits and alarm rules.
using RigPulse.Core.Dtos;   // Request and response shapes shared between projects.
using RigPulse.Core.Kpis;   // Calculator and run statistics.

namespace RigPulse.Core.Kpis;

// Convert one run's DTOs into five summaries entirely in application memory.
// The API and AI tools call the same calculation, so both use identical limits and time
// rules.
public static class KpiCalculator
{
    // ============================================================
    // METHOD 1: CALCULATE THE FIVE SUMMARIES FOR ONE RUN
    // ============================================================

    // IReadOnlyList exposes a count and indexed access.
    // The caller must already have selected one run because this method never groups by RunId.
    public static RunKpis Calculate(IReadOnlyList<ReadingDto> readings)
    {
        // OrderBy compares sample times.
        // ToList creates a separate List<ReadingDto> in ascending order so that subtracting adjacent
        // times gives a nonnegative duration.
        var sorted = readings.OrderBy(r => r.Timestamp).ToList();

        // Each lambda takes one ReadingDto and returns a double.
        // Passing a different property selector lets all five sensors share the loop below.
        var metrics = new List<MetricKpi>
        {
            ForMetric(Limits.Rpm, sorted, r => r.Rpm),
            ForMetric(Limits.Torque, sorted, r => r.Torque),
            ForMetric(Limits.WeightOnBit, sorted, r => r.WeightOnBit),
            ForMetric(Limits.Vibration, sorted, r => r.Vibration),
            ForMetric(Limits.Temperature, sorted, r => r.Temperature)
        };

        // Count each sample once even though we visited its five properties separately.
        return new RunKpis(sorted.Count, metrics);
    }

    // ============================================================
    // METHOD 2: CALCULATE STATISTICS FOR ONE SENSOR
    // ============================================================

    // Func<ReadingDto, double> describes a callable function.
    // For vibration, getValue(sample) evaluates sample.Vibration and limit supplies the matching
    // threshold.
    private static MetricKpi ForMetric(
        MetricLimit limit,                  // Normal range and alarm limit for this sensor.
        List<ReadingDto> sorted,            // All samples in chronological order.
        Func<ReadingDto, double> getValue   // Function that extracts one measurement.
    )
    {
        // ------------------------------------------------------------
        // STEP 1: Handle a session with no measurements.
        // ------------------------------------------------------------

        // Average and Max need data.
        // This early return defines the empty result explicitly, so check ReadingCount before
        // interpreting a zero as a measurement.
        if (sorted.Count == 0)
        {
            return new MetricKpi(limit.Metric, 0, 0, 0, 0);
        }

        // ------------------------------------------------------------
        // STEP 2: Read the chosen property from each sample.
        // ------------------------------------------------------------

        // Equivalent loop after creating an empty List<double> named values
        // foreach (ReadingDto sample in sorted) values.Add(getValue(sample));
        // The position is preserved, so values[i] belongs to sorted[i].
        var values = sorted.Select(getValue).ToList();

        int alarmCount = 0;                // Number of samples over this limit.
        double secondsAboveTheAlarm = 0;   // Duration may include fractional seconds.

        // ------------------------------------------------------------
        // STEP 3: Count high values and accumulate their durations.
        // ------------------------------------------------------------

        // The first index is 0.
        // The test excludes Count itself.
        // The increment i++ runs after each pass, including when continue skips the rest of the
        // body.
        for (int i = 0; i < sorted.Count; i++)
        {
            // The ! operator negates the test.
            // Skip values at or below AlarmMax.
            if (!limit.IsAlarm(values[i]))
            {
                continue;
            }

            // Every high sample counts.
            // Estimate duration by treating the sample as constant until the next timestamp.
            // A final high sample has no known end.
            alarmCount++;

            // i is the current list position. Only access sorted[i + 1] if a next sample exists.
            if (i + 1 < sorted.Count)
            {
                // Subtracting DateTimeOffsets gives a TimeSpan. += adds its full duration in seconds.
                // High at seconds 1 and 4, then normal at 6, contributes 3 + 2 = 5 seconds.
                secondsAboveTheAlarm += (sorted[i + 1].Timestamp - sorted[i].Timestamp).TotalSeconds;
            }
        }

        // ------------------------------------------------------------
        // STEP 4: Return the completed summary.
        // ------------------------------------------------------------

        // Average and Max use all samples, including those skipped by continue in the duration loop.
        return new MetricKpi(
            limit.Metric,
            values.Average(),   // Sum divided by the number of samples.
            values.Max(),       // Largest measurement in this series.
            secondsAboveTheAlarm,
            alarmCount
        );
    }
}
