using RigPulse.Core;            // For limits
using RigPulse.Core.Simulation; // For SensorModel and FaultKind

namespace RigPulse.Tests;

// A group of tests about SensorModel
public class SensorModelTests
{
    [Fact] // a lebel: "this method is a test"
    public void HealthyMachine_StaysInNormalRange()
    {
        // 1. Prepare
        // machine 0, faultEvery 0 = never breaks
        // new Random(42) = "random" numbers that are the same every run
        var model = new SensorModel(0, faultEvery: 0, new Random(42));

        // repeat 1000 times
        for (int i = 0; i < 1000; i++)
        {
            // 2. DO: get one reading (made-up session ID, current time)
            var reading = model.Next(Guid.NewGuid(), DateTimeOffset.UtcNow);

            // 3. Check: Asssert
            // True = "This must be yes, or the test fails"
            Assert.True(Limits.Vibration.IsNormal(reading.Vibration));
            Assert.True(Limits.Temperature.IsNormal(reading.Temperature));
        }
    }

    [Fact]
    public void VibrationSpike_GoesOverTheAlarmLimit()
    {
        // Prepare: a machone that only breaks when we tell it to
        var model = new SensorModel(0, faultEvery: 0, new Random(42));

        // break it on purpose
        model.StartFault(FaultKind.VibrationSpike);

        // DO: take one reading
        var reading = model.Next(Guid.NewGuid(), DateTimeOffset.UtcNow);

        // Check: the alarm must go off
        Assert.True(Limits.Vibration.IsAlarm(reading.Vibration));
    }
}