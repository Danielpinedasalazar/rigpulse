namespace RigPulse.Core.Dtos;

// The JSON question field becomes this string.
// The endpoint checks for blank or oversized input before it creates a user message for the
// chat model.
public record AskRequest(string Question);  // Example JSON: {"question":"How many alerts?"}
