using System.ComponentModel.DataAnnotations; // Required, StringLength and Range.

namespace RigPulse.Core.Dtos;

// The simulator posts JSON such as {"equipmentId":1}.
// ASP.NET binds that number to this record.
// The server checks Equipment.Id and supplies the new Run.Id and start time itself.
// Ids start at 1, so 0 and negative numbers are always wrong.
public record CreateRunRequest([Range(1, int.MaxValue)] int EquipmentId);