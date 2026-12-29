namespace RigPulse.Simulator;

// Defaults for the Simulator configuration section.
// The binder writes matching keys through the public setters.
// MachineCount controls how many sessions the worker opens.
public class SimulatorOptions
{
    public const string SectionName = "Simulator";   // Name of the appsettings.json section.
    public int MachineCount { get; set; } = 3;       // One model per seeded machine.
    public int IntervalMs { get; set; } = 1000;      // 1,000 ms = one second per tick.
    public int FaultEvery { get; set; } = 200;       // One chance in 200 per eligible tick.
}
