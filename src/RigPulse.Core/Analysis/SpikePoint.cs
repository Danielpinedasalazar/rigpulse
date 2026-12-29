namespace RigPulse.Core.Analysis;

// A detector result refers to a position in the caller's ordered list.
// Index 0 means its first sample.
// Value preserves the original double and Score copies the raw ML.NET output.
// Only the caller knows the database reading ID.
public record SpikePoint(
    int Index,      // Zero-based position in the ordered sensor series.
    double Value,   // Original measurement before conversion to float.
    double Score    // Raw score from the detector.
);
