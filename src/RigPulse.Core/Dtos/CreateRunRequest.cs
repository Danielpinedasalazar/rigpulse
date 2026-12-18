namespace RigPulse.Core.Dtos;

// the body of "start a run": it onlu needs to say which machine
public record CreateRunRequest(int EquipmentId);