namespace RigPulse.Core.Models;

// An enum gives names to integer codes.
// PostgreSQL stores these numbers and the API's JSON converters send the names to React.
// Changing the codes would reinterpret existing rows.
public enum AlertSeverity
{
    // A detected spike at or below the alarm maximum is Warning.
    // A spike strictly above it is Critical.
    Warning = 1,   // Detected spike at or below AlarmMax.
    Critical = 2   // Detected spike above AlarmMax.
}
