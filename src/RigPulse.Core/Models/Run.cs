namespace RigPulse.Core.Models;

// A run is one monitoring session.
// Starting the same machine twice produces two runs whose readings can be queried
// separately.
public class Run
{
    public Guid Id { get; set; }                    // Session key created by Guid.NewGuid().
    public int EquipmentId { get; set; }            // Foreign key to Equipments.Id.
    // EquipmentId remains available even when EF has not loaded the navigation property.
    public Equipment? Equipment { get; set; }       // Related object, if loaded by EF.
    public DateTimeOffset StartedAt { get; set; }   // Time the API created the session.
    public DateTimeOffset? EndedAt { get; set; }    // Null while the session is open.
    // => evaluates this expression each time C# reads IsActive.
    // In an EF query use EndedAt == null because IsActive has no database column.
    public bool IsActive => EndedAt is null;        // Recomputed whenever the getter is read.
}
