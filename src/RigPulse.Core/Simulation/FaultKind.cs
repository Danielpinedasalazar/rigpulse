namespace RigPulse.Core.Simulation;

// The model holds one state at a time.
// Zero is the default enum value, so an uninitialized state represents healthy operation.
// The other choices change one sensor each.
public enum FaultKind
{
    None = 0,             // Normal operation.
    VibrationSpike = 1,   // Multiply vibration for a few ticks.
    TemperatureRamp = 2   // Increase the temperature offset each tick.
}
