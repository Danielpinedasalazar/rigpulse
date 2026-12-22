using Microsoft.EntityFrameworkCore;
using RigPulse.Core.Dtos;
using RigPulse.Core.Models;
using RigPulse.Data;

namespace RigPulse.Api.Endpoints;

public static class AlertEndpoints
{
    public static void MapAlertEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/alerts");

        // GET /api/alerts?from=...&severity=Critical&equipmentId=1 (all three optional)
        // AlertSeverity? severity: the text in the url ("Critical") is turned into the enum for us
        group.MapGet("/", async (
            DateTimeOffset? from,
            AlertSeverity? severity,
            int? equipmentId,
            RigPulseDbContext db,
            CancellationToken ct
        ) =>
        {
            // Join = glue two tables. For each alert, find the run where Run.Id == Alert.RunId,
            // so we can also read that run's EquipmentId. The result has two parts:
            // x.Alert and x.EquipmentId
            // Still only a plan; nothing is asked from the database yet
            var query = db.Alerts.Join(
                db.Runs,
                a => a.RunId,
                r => r.Id,
                (a, r) => new { Alert = a, r.EquipmentId}
            );

            // add a filter only if the caller sent that value
            if (from is not null)
            {
                query = query.Where(x => x.Alert.CreatedAt >= from);
            }
            if (severity is not null)
            {
                query = query.Where(x => x.Alert.Severity == severity);
            }
            if (equipmentId is not null)
            {
                query = query.Where(x => x.EquipmentId == equipmentId);
            }

            // newest first, turn each row into an AlertDto, and ask the database now
            var alerts = await query
                .OrderByDescending(x => x.Alert.CreatedAt)
                .Select(x => new AlertDto(
                    x.Alert.Id, x.Alert.RunId, x.EquipmentId, x.Alert.ReadingId,
                    x.Alert.Metric, x.Alert.Value, x.Alert.Score,
                    x.Alert.Severity, x.Alert.CreatedAt, x.Alert.Acknowledged
                )).ToListAsync(ct); // without "ct" if the caller cancels the request the database query keeps running

            return Results.Ok(alerts);
        });

        // POST: /api/alerts/5/ack
        // {id:long} = the id in the URL must be a number
        group.MapPost("/{id:long}/ack", async (long id, RigPulseDbContext db, CancellationToken ct) =>
        {
            // FindAsync = look up one row by its primary key (Alert.Id)
            var alert = await db.Alerts.FindAsync([id], ct);

            if (alert is null)
            {
                return Results.NotFound($"Alert {id} does not exist.");
            }

            alert.Acknowledged = true;
            await db.SaveChangesAsync(ct);


            return Results.NoContent();
        });
    }
}