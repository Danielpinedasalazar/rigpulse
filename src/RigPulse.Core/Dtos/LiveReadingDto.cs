namespace RigPulse.Core.Dtos;

// One reading as the dashboard receives it live
public record LiveReadingDto(
    int EquipmentId,        // Which machine (EquipmentId), looked up from the run
    Guid RunId,             // Which run of that machine
    DateTimeOffset Timestamp,
    double Rpm,
    double Torque,
    double WeightOnBit,
    double Vibration,
    double Temperature
);