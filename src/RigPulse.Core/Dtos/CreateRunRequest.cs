namespace RigPulse.Core.Dtos;

// The simulator posts JSON such as {"equipmentId":1}.
// ASP.NET binds that number to this record.
// The server checks Equipment.Id and supplies the new Run.Id and start time itself.
public record CreateRunRequest(int EquipmentId);  // 1 refers to Equipment.Id for Rig Alpha.
