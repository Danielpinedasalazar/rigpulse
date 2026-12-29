using RigPulse.Core.Models;                // Entity classes and alert severity codes.

namespace RigPulse.Core.Dtos;

// HTTP history and SignalR share this payload.
// Both join Alerts to Runs before constructing the record, so the browser receives the same
// property names on both paths.
public record AlertDto(
    long Id,                    // Alert.Id used by the acknowledgement endpoint.
    Guid RunId,                 // Alert.RunId references Run.Id.
    int EquipmentId,            // Run.EquipmentId comes from the join with Runs.
    long ReadingId,             // Alert.ReadingId references Reading.Id.
    string Metric,              // Sensor name, for example "Vibration".
    double Value,               // Observed measurement, for example 3.9.
    double Score,               // Raw output from prediction[1].
    AlertSeverity Severity,     // Warning or Critical.
    DateTimeOffset CreatedAt,   // UTC time the analyzer created the alert.
    bool Acknowledged           // True after someone acknowledges it.
);
