using RigPulse.Core.Analysis;

namespace RigPulse.Tests;

public class SpikeDetectorTests
{
    // helper: 300 numbers that wobble around 1.3 (between 1.15 and 1.45), like a healthy vibration.
    // new Random(1) = "random" numbers, but the same every run, so the test never changes its mind
    private static List<double> HealthySeries()
    {
        var random = new Random(1);
        return Enumerable.Range(0, 300)
            .Select(_ => 1.3 + (random.NextDouble() - 0.5) * 0.3)
            .ToList();
    }

    [Fact]
    public void SpikeAtPosition150_IsFound()
    {
        var values = HealthySeries();
        values[150] = 3.9;      // inject the fault: about 3 times the normal vibration

        var spikes = SpikeDetector.Detect(values);

        // Any = "is there at least one spike where Index is 150?"
        Assert.Contains(spikes, s => s.Index == 150);
    }

    [Fact]
    public void HealthySeries_HasNoSpikes()
    {
        var spikes = SpikeDetector.Detect(HealthySeries());

        Assert.Empty(spikes);
    }

    [Fact]
    public void TooFewNumbers_ReturnsNothing()
    {
        // only 10 numbers: not enough history to know what is normal
        var spikes = SpikeDetector.Detect(HealthySeries().Take(10).ToList());

        Assert.Empty(spikes);
    }
}