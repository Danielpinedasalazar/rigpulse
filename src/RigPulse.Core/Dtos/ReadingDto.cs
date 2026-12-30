using System.ComponentModel.DataAnnotations; // Required, StringLength and Range.

namespace RigPulse.Core.Dtos;

// A data transfer object (DTO) defines the fields that travel over HTTP.
// This positional record gives each constructor parameter a public property with an init
// accessor.
// The simulator constructs it and the API also returns this shape for history.
public record ReadingDto(
    Guid RunId,                 // Run.Id returned by POST /api/runs.
    DateTimeOffset Timestamp,   // Time the simulator sampled this machine.
    // These five measurements all belong to the same sample and timestamp.
    // Range only blocks impossible values, like a negative vibration.
    // It's much wider than your alarm limits, so real faults still get in.
    [Range(0, 1000)] double Rpm,           // Rotation speed in revolutions per minute.
    [Range(0, 1000)] double Torque,        // Twisting force.
    [Range(0, 1000)] double WeightOnBit,   // Load applied to the drill bit.
    [Range(0, 1000)] double Vibration,     // Used by the vibration spike detector.
    [Range(0, 1000)] double Temperature    // Used by the temperature spike detector.
);
