using System.Net.Http.Json;   // Serialize HTTP requests and read JSON responses.
using RigPulse.Core.Dtos;     // Request and response shapes shared between projects.

namespace RigPulse.Simulator;

// The simulator's HTTP boundary.
// The primary constructor receives a configured HttpClient and a logger whose category is
// this class.
// No database connection is needed here.
public class RigPulseApiClient(HttpClient http, ILogger<RigPulseApiClient> logger)
{
    // ============================================================
    // METHOD 1: START A RUN AND READ ITS GUID
    // ============================================================

    // The caller provides Equipment.Id and eventually receives Run.Id.
    // The cancellation token lets host shutdown interrupt network calls and retry delays.
    public async Task<Guid> StartRunAsync(int equipmentId, CancellationToken ct)
    {
        const int maxAttempts = 10;   // The first request counts as attempt 1.

        // The empty middle clause means there is no loop condition.
        // Success returns immediately.
        // On the tenth HTTP failure the catch filter fails and the exception leaves this method.
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                // Serialize CreateRunRequest to JSON.
                // Await resumes when the HTTP operation finishes.
                // EnsureSuccessStatusCode throws HttpRequestException for a response outside 200–299.
                var response = await http.PostAsJsonAsync("/api/runs", new CreateRunRequest(equipmentId), ct);
                response.EnsureSuccessStatusCode();  // A non-2xx status enters the HTTP error path.

                // Read just the Id property from the returned JSON.
                // The ! suppresses a nullable warning at compile time.
                // It cannot prevent a null dereference if the body represents null.
                var run = await response.Content.ReadFromJsonAsync<RunResponse>(ct);
                return run!.Id;               // Return only the new session key to Worker.
            }
            // Only matching HTTP errors on attempts 1 through 9 are retried.
            // The logger fills the placeholders from the following arguments.
            // Task.Delay waits without blocking a thread.
            catch (HttpRequestException ex) when (attempt < maxAttempts)
            {
                logger.LogWarning(
                    "API not ready (attempt {Attempt}/{Max}): {Message}. Trying again in 3 seconds",
                    attempt, maxAttempts, ex.Message);

                await Task.Delay(TimeSpan.FromSeconds(3), ct);  // Cancellation can interrupt this wait.
            }
        }
    }

    // ============================================================
    // METHOD 2: UPLOAD A BATCH OF READINGS
    // ============================================================

    // This Task has no result value.
    // Send a JSON array and let Worker decide whether to retain it on failure.
    // The response's saved count is unused.
    public async Task SendReadingsAsync(List<ReadingDto> batch, CancellationToken ct)
    {
        var response = await http.PostAsJsonAsync("/api/readings", batch, ct);
        response.EnsureSuccessStatusCode();  // An HTTP failure propagates to Worker.
    }

    // Private restricts this small response shape to the client.
    // Extra run fields in the server response are unnecessary for subsequent uploads.
    private record RunResponse(Guid Id);
}
