namespace RigPulse.Core.Simulation;

// enum = a fix listed of choices
public enum FaultKind
{
    None = 0,   // working fine (each choice has a number)
    VibrationSpike = 1,     // sudden increase in vibration
    TemperatureRamp = 2     // gradual increase in temperature
}