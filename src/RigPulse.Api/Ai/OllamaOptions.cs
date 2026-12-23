namespace RigPulse.Api.Ai;

// The settings of the local AI model, read from the "AI:Ollama" section of the configuration
public class OllamaOptions
{
    // Where Ollama is listening. This default is used when no setting is given
    public string Endpoint { get; set; } = "http://localhost:11434";

    // Which model to use (the one in "ollama list")
    public string Model { get; set; } = "llama3.2";
}