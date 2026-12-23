using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using RigPulse.Api.Hubs;
using RigPulse.Core.Dtos;
using RigPulse.Data;

namespace RigPulse.Api;

// Every 5 seconds: look for alerts we have not sent yet and push them to the dashboards
public class AlertPublisher(
    ILogger<AlertPublisher> logger,
    IServiceScopeFactory scopeFactory,
    IHubContext<TelemetryHub> hub
) : BackgroundService
{
    // The biggest alert Id we already sent. Lives in memory while the API runs.
    // null = first pass: we hace not looked at the databse yet
    private long? _lastSentId;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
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

    private async Task PublishNewAlertsAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RigPulseDbContext>();

        // First pass: do not send the old alerts. Just remember where we are.
        // MaxAsync on an empty table throws, so we use "?? 0" with a nullable cast
        if (_lastSentId is null)
        {
            _lastSentId = await db.Alerts.MaxAsync(a => (long?)a.Id, ct) ?? 0;
            return;
        }

        long lastId = _lastSentId.Value;

        // (database) alerts newer than the last one we sent, with their machine id
        var fresh = await db.Alerts
            .Where(a => a.Id > lastId)
            // Sort while these are still Alert rows: EF Core can turn this into SQL.
            // It can't sort after "new AlertDto(...)", because SQL doesn't know that C# record.
            .OrderBy(a => a.Id)
            // Join adds the Run of each alert, to get r.EquipmentId (the machine).
            .Join(db.Runs, a => a.RunId, r => r.Id, (a, r) => new AlertDto(
                a.Id, a.RunId, r.EquipmentId, a.ReadingId,
                a.Metric, a.Value, a.Score,
                a.Severity, a.CreatedAt, a.Acknowledged
            ))
            // Runs the query now.
            .ToListAsync(ct);

        if (fresh.Count == 0)
        {
            return;
        }

        // push first, then move the bookmark: if SendAsync throws, we try the same alerts again
        await hub.Clients.All.SendAsync("alerts", fresh, ct);
        // fresh[^1]: ^1 means "the last item of the list" (the same as fresh[fresh.Count - 1]).
        _lastSentId = fresh[^1].Id;

        logger.LogInformation("Published {Count} new alerts", fresh.Count);
    }
}