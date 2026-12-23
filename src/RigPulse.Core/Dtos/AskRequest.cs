namespace RigPulse.Core.Dtos;

// What the caller sends: { "question": "..." }
public record AskRequest(string Question);