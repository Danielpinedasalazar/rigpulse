namespace RigPulse.Core.Models;

// One sample combines five measurements at a single instant.
// The simulator supplies the measurements and the API creates this entity for EF Core to
// save.
public class Reading
{
    public long Id { get; set; }                    // Generated key referenced by Alert.ReadingId.
    public Guid RunId { get; set; }                 // Foreign key referencing Run.Id.
    public DateTimeOffset Timestamp { get; set; }   // Measurement time before HTTP batching.
    public double Rpm { get; set; }                 // Example: 120 revolutions per minute.
    public double Torque { get; set; }              // Example: 20.
    public double WeightOnBit { get; set; }         // Example: 100.
    // The analyzer processes these last two sensors. KPIs use all five.
    public double Vibration { get; set; }           // Example: 3.9 exceeds the limit of 3.
    public double Temperature { get; set; }         // Example: 74 lies inside the normal band.
}
