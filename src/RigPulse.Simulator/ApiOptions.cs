namespace RigPulse.Simulator;

// Settings read from appsettings.json, section "Api"
public class ApiOptions
{
    public const string SectionName = "Api";

    // where the API lives, e.g. http://localhost:8080
    public string BaseUrl { get; set; } = "http://localhost:8080";

    // how often we send a batch, in seconds
    public int BatchSeconds { get; set; } = 5;
}