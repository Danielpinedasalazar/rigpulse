using RigPulse.Core.Dtos;   // Request and response shapes shared between projects.
using RigPulse.Core.Kpis;   // Calculator and run statistics.

namespace RigPulse.Tests;

// These xUnit tests exercise Core in memory.
// A fixed UTC origin lets us control elapsed time without sleeping or connecting to
// PostgreSQL.
public class KpiCalculatorTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 18, 10, 0, 0, TimeSpan.Zero);  // Fixed UTC test origin.

    // The helper varies only the time and vibration.
    // Guid.Empty is a placeholder because the calculator receives an already selected series.
    private static ReadingDto Reading(int second, double vibration) =>
        new(Guid.Empty, Start.AddSeconds(second), 120, 20, 100, vibration, 72);

    // Single requires exactly one vibration summary.
    // A missing or duplicate summary would fail the test before the numeric assertion.
    private static MetricKpi Vibration(RunKpis kpis) =>
        kpis.Metrics.Single(m => m.Metric == "Vibration");  // m represents one MetricKpi result.

    // ============================================================
    // TEST 1: AVERAGE
    // ============================================================

    // Fact marks a runnable test.
    // Arrange three samples, call Calculate, then assert the mean (1 + 2 + 3) / 3 = 2 with three
    // decimal places of precision.
    [Fact]
    public void Average_IsTheMeanOfTheValues()
    {
        var readings = new List<ReadingDto> { Reading(0, 1.0), Reading(1, 2.0), Reading(2, 3.0) };

        var result = KpiCalculator.Calculate(readings);

        Assert.Equal(2.0, Vibration(result).Average, precision: 3);
    }

    // ============================================================
    // TEST 2: MAXIMUM
    // ============================================================

    // Putting the maximum in the middle catches a calculator that simply returns the final
    // value.
    [Fact]
    public void Max_IsTheBiggestValue()
    {
        var readings = new List<ReadingDto> { Reading(0, 1.0), Reading(1, 2.5), Reading(2, 1.5) };

        var result = KpiCalculator.Calculate(readings);

        Assert.Equal(2.5, Vibration(result).Max, precision: 3);
    }

    // ============================================================
    // TEST 3: DURATION AND SAMPLE COUNT
    // ============================================================

    // High readings at seconds 1 and 2 contribute intervals [1, 2) and [2, 3).
    // The two assertions check a sample count and an elapsed duration separately.
    [Fact]
    public void TimeAboveLimit_CountsSecondsAndReadingsOverTheAlarm()
    {
        var readings = new List<ReadingDto>
        {
            Reading(0, 1.2), Reading(1, 3.4), Reading(2, 3.6), Reading(3, 1.3), Reading(4, 1.2)
        };

        var result = KpiCalculator.Calculate(readings);

        Assert.Equal(2, Vibration(result).AlarmCount);                          // Two samples exceed 3.0.
        Assert.Equal(2.0, Vibration(result).SecondsAboveAlarm, precision: 3);   // Each contributes one second.
    }

    // ============================================================
    // TEST 4: EMPTY RUN
    // ============================================================

    // Even an empty run should have a vibration summary.
    // This checks the early return that avoids averaging an empty sequence.
    [Fact]
    public void EmptyList_ReturnsZeros()
    {
        var result = KpiCalculator.Calculate(new List<ReadingDto>());

        Assert.Equal(0, result.ReadingCount);
        Assert.Equal(0.0, Vibration(result).Average);
        Assert.Equal(0, Vibration(result).AlarmCount);
    }
}
