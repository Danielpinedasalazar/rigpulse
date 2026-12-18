using System.Net.Http.Json;
using RigPulse.Core.Dtos;

namespace RigPulse.Simulator;

// Talks to the RigPulse API. The worker uses this; it never touches HTTP itself
// "http" is an HTTPClient that .NET gives us already set up with the base address
public class RigPulseApiClient(HttpClient http)
{
    // Ask the API to start a run for one machine. Returns the new run's Id
    // Same as pressing Send on POST /api/runs in Scalar
    public async Task<Guid> StartRunAsync(int equipmentId, CancellationToken ct)
    {
        // POST /api/runs with body { "equipmentId": 1 }
        var response = await http.PostAsJsonAsync("/api/runs", new 
        CreateRunRequest(equipmentId), ct);

        // if the API answered 400/404/500, throw an error here instead of going on
        response.EnsureSuccessStatusCode();

        // the answer is the created Run as JSON; we only need its id
        var run = await response.Content.ReadFromJsonAsync<RunResponse>(ct);
        return run!.Id;     // ! = I promise it is not null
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