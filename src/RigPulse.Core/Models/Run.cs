namespace RigPulse.Core.Models;

public class Run
{
    public Guid Id { get; set; }

    public int EquipmentId { get; set; }

    public Equipment? Equipment { get; set; }

    public DateTimeOffset StartedAt { get; set; }

    public DateTimeOffset? EndedAt { get; set; }

    public bool IsActive => EndedAt is null;
}