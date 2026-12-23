namespace RigPulse.Core.Dtos;

// What we answer: the text, and the names of the tools the model called.
public record AskResponse(string Answer, List<string> ToolsUsed);