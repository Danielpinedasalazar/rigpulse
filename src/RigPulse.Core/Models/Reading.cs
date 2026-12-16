namespace RigPulse.Core.Models;

public class Reading
{
    public long Id { get; set; }

    public Guid RunId { get; set; }

    public DateTimeOffset Timestamp { get; set; }

    // Rotary speed, revolutions per minute
    public double Rpm { get; set; }

    // Rotational force, kN·m
    public double Torque { get; set; }

    // Downward force on the drill bit, kN
    public double WeightOnBit { get; set; }

    // Vibration velocity, mm/s
    public double Vibration { get; set; }

    // Temperature, °C
    public double Temperature { get; set; }
}