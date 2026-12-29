using Microsoft.AspNetCore.SignalR;    // SignalR hub types for real-time communication.
using Microsoft.EntityFrameworkCore;   // EF Core queries and database mapping methods.
using RigPulse.Api.Hubs;               // TelemetryHub connects the API to live dashboard clients.
using RigPulse.Core.Dtos;              // Request and response shapes shared between projects.
using RigPulse.Data;                   // RigPulseDbContext gives access to PostgreSQL through EF Core.

namespace RigPulse.Api;

// Bridge the analyzer's database writes to the API's live connections.
// This hosted service uses a separate scope per poll so its context can be released after
// each query.
public class AlertPublisher(
    ILogger<AlertPublisher> logger,
    IServiceScopeFactory scopeFactory,
    IHubContext<TelemetryHub> hub
) : BackgroundService
{
    // A nullable 64-bit cursor lives only in this process.
    // Null means no baseline yet.
    // Zero means the initial query saw no alerts.
    private long? _lastSentId;

    // ============================================================
    // METHOD 1: POLL FOR NEW ALERTS
    // ============================================================

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Wait five seconds before the first poll and await each publish before polling again.
        // The exception filter allows shutdown cancellation to propagate.
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await PublishNewAlertsAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Alert publishing failed, will retry");
            }
        }
    }

    // ============================================================
    // METHOD 2: PUBLISH ONE BATCH
    // ============================================================

    private async Task PublishNewAlertsAsync(CancellationToken ct)
    {
        // Resolve a fresh scoped context even though there is no incoming HTTP request.
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RigPulseDbContext>();

        // ------------------------------------------------------------
        // STEP 1: Initialize the cursor on the first poll.
        // ------------------------------------------------------------

        // On the first poll, SELECT MAX("Id") FROM "Alerts" establishes the baseline.
        // The nullable cast permits SQL NULL for an empty table and ?? supplies zero.
        // Existing rows are skipped, including arrivals before this poll.
        if (_lastSentId is null)
        {
            _lastSentId = await db.Alerts.MaxAsync(a => (long?)a.Id, ct) ?? 0;
            return;
        }

        // ------------------------------------------------------------
        // STEP 2: Retrieve alerts created since the previous send.
        // ------------------------------------------------------------

        // The early return guarantees a value here.
        // Copy it into a local long for the query parameter.
        long lastId = _lastSentId.Value;

        // Find IDs greater than the cursor and join Alert.RunId to Run.Id to obtain EquipmentId.
        // Ascending ID order puts the largest returned ID last.
        var fresh = await db.Alerts
            .Where(a => a.Id > lastId)   // a.Id is Alert.Id, the generated primary key.
            .OrderBy(a => a.Id)          // The highest ID will be at the end.
            // a is an Alert, r is a Run. Match Alert.RunId to Run.Id.
            // The browser needs r.EquipmentId for its Critical alert notification.
            .Join(db.Runs, a => a.RunId, r => r.Id, (a, r) => new AlertDto(
                a.Id, a.RunId, r.EquipmentId, a.ReadingId,
                a.Metric, a.Value, a.Score,
                a.Severity, a.CreatedAt, a.Acknowledged
            ))
            .ToListAsync(ct);             // Execute the query before inspecting fresh.Count.

        // An empty result has no last element and needs no broadcast.
        if (fresh.Count == 0)
        {
            return;
        }

        // ------------------------------------------------------------
        // STEP 3: Publish to SignalR and advance the cursor.
        // ------------------------------------------------------------

        // Send the alerts event to all connected clients.
        // Advance only after SendAsync completes.
        // This tracks the server's send operation without collecting individual browser
        // acknowledgements.
        await hub.Clients.All.SendAsync("alerts", fresh, ct);
        // The index ^1 counts back one position from the end.
        // Changes to older IDs, such as acknowledgement, will not be picked up by this cursor.
        _lastSentId = fresh[^1].Id;

        logger.LogInformation("Published {Count} new alerts", fresh.Count);
    }
}
