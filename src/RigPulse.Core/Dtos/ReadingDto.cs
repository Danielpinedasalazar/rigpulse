namespace RigPulse.Core.Dtos;

// A data transfer object (DTO) defines the fields that travel over HTTP.
// This positional record gives each constructor parameter a public property with an init
// accessor.
// The simulator constructs it and the API also returns this shape for history.
public record ReadingDto(
    Guid RunId,                 // Run.Id returned by POST /api/runs.
    DateTimeOffset Timestamp,   // Time the simulator sampled this machine.
    // These five measurements all belong to the same sample and timestamp.
    double Rpm,                 // Rotation speed in revolutions per minute.
    double Torque,              // Twisting force.
    double WeightOnBit,         // Load applied to the drill bit.
    double Vibration,           // Used by the vibration spike detector.
    double Temperature          // Used by the temperature spike detector.
);
