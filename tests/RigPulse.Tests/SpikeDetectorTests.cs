using RigPulse.Core.Analysis;              // SpikeDetector and its SpikePoint results.

namespace RigPulse.Tests;

// These tests isolate detection from database queries.
// Each call to HealthySeries starts a seeded generator so the same baseline can be tested
// with and without an injected spike.
public class SpikeDetectorTests
{
    private static List<double> HealthySeries()
    {
        var random = new Random(1);
        // Range supplies 300 positions.
        // The lambda ignores the position and draws a value from 1.15 up to but excluding 1.45.
        // ToList allows the test to replace a single value.
        return Enumerable.Range(0, 300)
            .Select(_ => 1.3 + (random.NextDouble() - 0.5) * 0.3)
            .ToList();
    }

    // ============================================================
    // TEST 1: KNOWN SPIKE
    // ============================================================

    // Overwrite index 150 (sample 151) with 3.9.
    // Contains requires at least one result with that index.
    // Other detections would not fail this particular assertion.
    [Fact]
    public void SpikeAtPosition150_IsFound()
    {
        var values = HealthySeries();
        values[150] = 3.9;            // Replace the 151st value in this list.

        var spikes = SpikeDetector.Detect(values);

        Assert.Contains(spikes, s => s.Index == 150);  // s represents a returned SpikePoint.
    }

    // ============================================================
    // TEST 2: HEALTHY SERIES
    // ============================================================

    // Assert.Empty checks that this specific unchanged baseline produces no detections.
    [Fact]
    public void HealthySeries_HasNoSpikes()
    {
        var spikes = SpikeDetector.Detect(HealthySeries());

        Assert.Empty(spikes);
    }

    // ============================================================
    // TEST 3: INSUFFICIENT HISTORY
    // ============================================================

    // Ten values fall below the default history length of 30.
    // Detect should exit before constructing its ML.NET pipeline.
    [Fact]
    public void TooFewNumbers_ReturnsNothing()
    {
        var spikes = SpikeDetector.Detect(HealthySeries().Take(10).ToList());

        Assert.Empty(spikes);
    }
}
