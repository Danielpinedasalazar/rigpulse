using RigPulse.Core.Models;     // for AlertSeverity

namespace RigPulse.Core.Dtos;

// What the API returns for one alert
public record AlertDto(
    long Id,                    // Alert.Id: identifies the alert itself
    Guid RunId,                 // which run it happened in
    int EquipmentId,            // which machine (taken from the Run, not stored in Alert)
    long ReadingId,             // Reading.Id: the exact reading that was strange
    string Metric,              // "Vibration" or "Temperature"
    double Value,
    double Score,
    AlertSeverity Severity,
    DateTimeOffset CreatedAt,
    bool Acknowledged
);