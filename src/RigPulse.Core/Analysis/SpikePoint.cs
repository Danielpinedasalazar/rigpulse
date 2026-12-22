namespace RigPulse.Core.Analysis;

// One spike that ML.NET found in a list of numbers
// Example: new SpikePoint(Intex: 150, value: 3.9, Score: 3.9)
public record SpikePoint(
    // The analyzer uses this to find the matching Reading
    int Index,          // position in the list we gave it (0 = first number)
    double Value,       // the number itself, e.g the vibration 3.9
    double Score        // how strange it is: bigger = stranger
);