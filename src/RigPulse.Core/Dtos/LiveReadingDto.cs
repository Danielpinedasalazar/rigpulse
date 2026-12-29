namespace RigPulse.Core.Dtos;

// SignalR sends a list of these records in the readings event.
// The browser can group samples immediately without requesting run details for each point.
public record LiveReadingDto(
    int EquipmentId,            // Run.EquipmentId used to group readings in React.
    Guid RunId,                 // Reading.RunId identifies the monitoring session.
    DateTimeOffset Timestamp,   // Time the simulator sampled this machine.
    // These five measurements all belong to the same sample and timestamp.
    double Rpm,                 // Rotation speed in revolutions per minute.
    double Torque,              // Twisting force.
    double WeightOnBit,         // Load applied to the drill bit.
    double Vibration,           // Used by the vibration spike detector.
    double Temperature          // Used by the temperature spike detector.
);
