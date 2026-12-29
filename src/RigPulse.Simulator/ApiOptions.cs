namespace RigPulse.Simulator;

// The simulator reads the Api section independently of its sensor settings.
// BaseUrl identifies the receiving server.
// BatchSeconds controls how long readings accumulate between send attempts.
public class ApiOptions
{
    public const string SectionName = "Api";                         // Matches the Api settings section.
    public string BaseUrl { get; set; } = "http://localhost:8080";   // Base address for the simulator HTTP client.
    public int BatchSeconds { get; set; } = 5;                       // Wait five seconds between send attempts.
}
