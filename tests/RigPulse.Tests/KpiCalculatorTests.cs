using RigPulse.Core.Dtos;
using RigPulse.Core.Kpis;

namespace RigPulse.Tests;

public class KpiCalculatorTests
{
    // a fixed start time, so the tests give the same result every run
    private static readonly DateTimeOffset Start = new(2026, 12, 18, 10, 0, 0, TimeSpan.Zero);

    // helper: build one reading at "second" seconds after Start.
    // Only vibration changes; the other 4 metrics stay normal, so they never trigger alarms.
    private static ReadingDto Reading(int second, double vibration) =>
        new(Guid.Empty, Start.AddSeconds(second), 120, 20, 100, vibration, 72);

    // helper: from the result, take the row of the Vibration metric
    private static MetricKpi Vibration(RunKpis kpis) =>
        kpis.Metrics.Single(m => m.Metric == "Vibration");

    [Fact]
    public void Average_IsTheMeanOfTheValues()
    {
        var readings = new List<ReadingDto> { Reading(0, 1.0), Reading(1, 2.0), Reading(2, 3.0) };

        var result = KpiCalculator.Calculate(readings);

        // (1 + 2 + 3) / 3 = 2
        Assert.Equal(2.0, Vibration(result).Average, precision: 3);
    }

    [Fact]
    public void Max_IsTheBiggestValue()
    {
        var readings = new List<ReadingDto> { Reading(0, 1.0), Reading(1, 2.5), Reading(2, 1.5) };

        var result = KpiCalculator.Calculate(readings);

        Assert.Equal(2.5, Vibration(result).Max, precision: 3);
    }

    [Fact]
    public void TimeAboveLimit_CountsSecondsAndReadingsOverTheAlarm()
    {
        // seconds 0..4, values 1.2, 3.4, 3.6, 1.3, 1.2 -> readings at 1 and 2 are over 3.0
        var readings = new List<ReadingDto>
        {
            Reading(0, 1.2), Reading(1, 3.4), Reading(2, 3.6), Reading(3, 1.3), Reading(4, 1.2)
        };

        var result = KpiCalculator.Calculate(readings);

        Assert.Equal(2, Vibration(result).AlarmCount);
        Assert.Equal(2.0, Vibration(result).SecondsAboveAlarm, precision: 3);
    }

    [Fact]
    public void EmptyList_ReturnsZeros()
    {
        var result = KpiCalculator.Calculate(new List<ReadingDto>());

        Assert.Equal(0, result.ReadingCount);
        Assert.Equal(0.0, Vibration(result).Average);
        Assert.Equal(0, Vibration(result).AlarmCount);
    }
}