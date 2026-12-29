namespace RigPulse.Core.Models;

// One physical machine in the simulation.
// EF Core maps this mutable class to Equipments.
// Each object represents one row.
// Public getters read the properties and setters let EF fill them from the query result.
public class Equipment
{
    public int Id { get; set; }                        // Referenced by Run.EquipmentId.
    // Both strings start empty until EF or an object initializer supplies their values.
    public string Name { get; set; } = string.Empty;   // Example: "Rig Alpha".
    public string Type { get; set; } = string.Empty;   // Example: "Top drive".
}
