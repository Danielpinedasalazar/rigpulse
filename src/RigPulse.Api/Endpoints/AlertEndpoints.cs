using Microsoft.EntityFrameworkCore;   // EF Core queries and database mapping methods.
using RigPulse.Core.Dtos;              // Request and response shapes shared between projects.
using RigPulse.Core.Models;            // Entity classes and alert severity codes.
using RigPulse.Data;                   // RigPulseDbContext gives access to PostgreSQL through EF Core.

namespace RigPulse.Api.Endpoints;

// Register the alert history and acknowledgement handlers.
// The analyzer creates alerts independently.
// These routes read and update existing rows.
public static class AlertEndpoints
{
    // Extension method. The this parameter lets Program.cs call app.MapAlertEndpoints().
    public static void MapAlertEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/alerts");

        // ============================================================
        // ENDPOINT 1: READ AND FILTER ALERT HISTORY
        // ============================================================

        // GET /api/alerts can filter by creation time, severity and machine.
        // Each ? allows an omitted query parameter.
        // The server supplies db and ct.
        group.MapGet("/", async (
            DateTimeOffset? from,      // Optional earliest Alert.CreatedAt.
            AlertSeverity? severity,   // Optional Warning or Critical.
            int? equipmentId,          // Optional Equipment.Id from the URL.
            RigPulseDbContext db,      // Context supplied by ASP.NET.
            CancellationToken ct       // Cancellation signal for this HTTP request.
        ) =>
        {
            // Alert has no EquipmentId.
            // Join matches Alert.RunId with Run.Id.
            // The last lambda constructs a temporary anonymous shape containing the alert and
            // Run.EquipmentId.
            var query = db.Alerts.Join(
                db.Runs,                                    // Second table in the inner join.
                a => a.RunId,                               // a represents an Alert. Use its foreign key.
                r => r.Id,                                  // r represents a Run. Use its primary key.
                (a, r) => new { Alert = a, r.EquipmentId}   // Keep the Alert and add the machine number.
            );

            // Each supplied filter becomes another AND condition.
            // The time comparison uses Alert.CreatedAt, so a delayed detection can appear after its
            // sample's timestamp.
            if (from is not null)
            {
                query = query.Where(x => x.Alert.CreatedAt >= from);  // x is one joined row.
            }
            if (severity is not null)
            {
                query = query.Where(x => x.Alert.Severity == severity);  // Compare the enum values.
            }
            if (equipmentId is not null)
            {
                query = query.Where(x => x.EquipmentId == equipmentId);  // EquipmentId came from Run.
            }

            // Equivalent SQL when all three filters are supplied:
            // SELECT a.*, r."EquipmentId"
            // FROM "Alerts" a
            // JOIN "Runs" r ON a."RunId" = r."Id"
            // WHERE a."CreatedAt" >= @from AND a."Severity" = @severity
            //   AND r."EquipmentId" = @equipmentId
            // ORDER BY a."CreatedAt" DESC;
            // EF omits each absent filter. ToListAsync executes the resulting query.
            var alerts = await query
                // Place the latest detected alert first, even when its sample arrived earlier.
                .OrderByDescending(x => x.Alert.CreatedAt)
                // x.Alert.Id identifies the alert. x.Alert.ReadingId identifies its sample.
                // x.EquipmentId came from Run.EquipmentId during the join.
                .Select(x => new AlertDto(
                    x.Alert.Id, x.Alert.RunId, x.EquipmentId, x.Alert.ReadingId,
                    x.Alert.Metric, x.Alert.Value, x.Alert.Score,
                    x.Alert.Severity, x.Alert.CreatedAt, x.Alert.Acknowledged
                )).ToListAsync(ct);

            return Results.Ok(alerts);
        });

        // ============================================================
        // ENDPOINT 2: ACKNOWLEDGE ONE ALERT
        // ============================================================

        // The path supplies Alert.Id as a 64-bit integer.
        // FindAsync looks up this primary key and returns a tracked entity or null, which leads to a
        // 404.
        group.MapPost("/{id:long}/ack", async (
            long id,                   // Alert.Id from the route.
            RigPulseDbContext db,      // Tracks the entity we will update.
            CancellationToken ct) =>   // Signals HTTP cancellation.
        {
            var alert = await db.Alerts.FindAsync([id], ct);

            if (alert is null)
            {
                return Results.NotFound($"Alert {id} does not exist.");
            }

            // EF tracks the Alert returned by FindAsync. Changing this flag marks it for update.
            // Equivalent SQL when the flag changes:
            // UPDATE "Alerts" SET "Acknowledged" = TRUE WHERE "Id" = @id;
            alert.Acknowledged = true;
            await db.SaveChangesAsync(ct);  // Write the flag before returning success.

            return Results.NoContent();   // HTTP 204 means success with no JSON body.
        });
    }
}
