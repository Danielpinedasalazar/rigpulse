namespace RigPulse.Api.Ai;

// Program binds AI → Ollama to these properties.
// Endpoint is the address reached by the API process and Model is the requested model name.
// These defaults apply when no override is supplied.
public class OllamaOptions
{
    public string Endpoint { get; set; } = "http://localhost:11434";   // Address reached from the API process.
    public string Model { get; set; } = "llama3.2";                    // Model name passed to OllamaApiClient.
}
