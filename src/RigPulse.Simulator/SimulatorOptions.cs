namespace RigPulse.Simulator;

// Public = anyone can use it.
public class SimulatorOptions
{
    // const = never changes.
    public const string SectionName = "Simulator";

    // get = can be read
    // set = can be changed
    public int MachineCount { get; set; } = 3; // how many machines
    public int IntervalMs { get; set; } = 1000; // miliseconds between readings
    public int FaultEvery { get; set; } = 200;  // how rarely a machine breaks
}