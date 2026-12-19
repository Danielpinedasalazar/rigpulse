using System.Net.Http.Json;
using RigPulse.Core.Dtos;

namespace RigPulse.Simulator;

// Talks to the RigPulse API. The worker uses this; it never touches HTTP itself
// "http" is an HTTPClient that .NET gives us already set up with the base address
public class RigPulseApiClient(HttpClient http, ILogger<RigPulseApiClient> logger)
{
    // Ask the API to start a run for one machine. Returns the new run's Id
    // Same as pressing Send on POST /api/runs in Scalar
        // Ask the API to start a run for one machine. Returns the new run's Id.
    // If the API is not ready yet (it may still be starting), wait and try again.
    public async Task<Guid> StartRunAsync(int equipmentId, CancellationToken ct)
    {
        const int maxAttempts = 10;     // const = a value that never changes

        // no stop condition here: we leave the loop with "return" (success)
        // or with the error being thrown (after the last attempt)
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                var response = await http.PostAsJsonAsync("/api/runs", new CreateRunRequest(equipmentId), ct);
                response.EnsureSuccessStatusCode();

                var run = await response.Content.ReadFromJsonAsync<RunResponse>(ct);
                return run!.Id;     // success: leave the method
            }
            // "when" = only catch the error if this is NOT the last attempt.
            // On the last attempt the error is not caught, so it stops the app with a clear message.
            catch (HttpRequestException ex) when (attempt < maxAttempts)
            {
                logger.LogWarning(
                    "API not ready (attempt {Attempt}/{Max}): {Message}. Trying again in 3 seconds",
                    attempt, maxAttempts, ex.Message);

                await Task.Delay(TimeSpan.FromSeconds(3), ct);  // wait 3 s without blocking
            }
        }
    }

    // Send a batch of readings. Same as POST /api/readings in Scalar
    public async Task SendReadingsAsync(List<ReadingDto> batch, CancellationToken ct)
    {
        var response = await http.PostAsJsonAsync("/api/readings", batch, ct);
        response.EnsureSuccessStatusCode();
    }

    // Only the part of the API answer we care about: the Id
    // private = only this class uses it
    private record RunResponse(Guid Id);
}