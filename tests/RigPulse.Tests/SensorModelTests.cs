using RigPulse.Core;              // Shared sensor limits and alarm rules.
using RigPulse.Core.Simulation;   // SensorModel and simulated fault types.

namespace RigPulse.Tests;

// Test the generator directly.
// A fixed random seed makes the sequence reproducible for the same implementation.
// Setting faultEvery to zero disables spontaneous faults.
public class SensorModelTests
{
    // ============================================================
    // TEST 1: NORMAL OPERATION
    // ============================================================

    // Fact marks a test for xUnit.
    // Generate 1000 consecutive samples on the same model to exercise changing drift and noise.
    // Only vibration and temperature are asserted here.
    [Fact]
    public void HealthyMachine_StaysInNormalRange()
    {
        var model = new SensorModel(0, faultEvery: 0, new Random(42));

        for (int i = 0; i < 1000; i++)
        {
            var reading = model.Next(Guid.NewGuid(), DateTimeOffset.UtcNow);

            Assert.True(Limits.Vibration.IsNormal(reading.Vibration));
            Assert.True(Limits.Temperature.IsNormal(reading.Temperature));
        }
    }

    // ============================================================
    // TEST 2: FORCED VIBRATION SPIKE
    // ============================================================

    // Force a vibration spike explicitly.
    // The first Next call must produce a vibration above the alarm threshold for this seed.
    // This checks generation independently of ML detection.
    [Fact]
    public void VibrationSpike_GoesOverTheAlarmLimit()
    {
        var model = new SensorModel(0, faultEvery: 0, new Random(42));

        model.StartFault(FaultKind.VibrationSpike);  // Bypass random selection and force this state.

        var reading = model.Next(Guid.NewGuid(), DateTimeOffset.UtcNow);

        Assert.True(Limits.Vibration.IsAlarm(reading.Vibration));  // The first affected sample should exceed 3.0.
    }
}
