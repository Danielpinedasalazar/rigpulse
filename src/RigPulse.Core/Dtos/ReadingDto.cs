namespace RigPulse.Core.Dtos;

// record = holds data, can't be changed after
public record ReadingDto(
    Guid RunId,
    DateTimeOffset Timestamp,
    double Rpm,
    double Torque,
    double WeightOnBit,
    double Vibration,
    double Temperature
);