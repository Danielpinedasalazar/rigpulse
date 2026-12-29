namespace RigPulse.Core.Dtos;

// Answer contains model text.
// ToolsUsed is a list of distinct function names extracted by the API.
// Repeated calls to one tool produce one name here.
public record AskResponse(string Answer, List<string> ToolsUsed);  // Example tool list: ["GetAlerts"].
