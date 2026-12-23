using Microsoft.EntityFrameworkCore;    // for CountAsync
using Microsoft.AspNetCore.SignalR;     // IHubContext
using RigPulse.Api.Hubs;                // TelemetryHub
using RigPulse.Core.Dtos;               // for ReadingDto
using RigPulse.Core.Kpis;
using RigPulse.Core.Models;             // for Reading
using RigPulse.Data;                    // for RigPulseDbContext

namespace RigPulse.Api.Endpoints;

public static class ReadingEndpoints
{
    public static void MapReadingEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/readings");

        // POST /api/readings : the body is a LIST of ReadingDto
        group.MapPost("/", async (List<ReadingDto> batch, 
        RigPulseDbContext db, IHubContext<TelemetryHub> hub,CancellationToken ct) =>
        {
            if (batch.Count == 0)
            {
                return Results.BadRequest("The batch is empty.");
            }

            // Which runs are mentioned?
            // Select = pick RunId from each
            // Distinct = remove repeats
            var runIds = batch.Select(r => r.RunId).Distinct().ToList();

            // Look up the runs that exist, as a dictionary: run id -> machine id
            // (database) one query: WHERE "Id" IN (...)
            var runEquipment = await db.Runs
                .Where(r => runIds.Contains(r.Id))
                .ToDictionaryAsync(r => r.Id, r => r.EquipmentId, ct);

            // If some run was not found, the dictionary is shorter than the list we asked for
            if (runEquipment.Count != runIds.Count)
            {
                return Results.BadRequest("One or more runs do not exist");
            }

            // turn each ReadingDto (the message) into a Reading (the database row)
            // we do not set Id: the database numbers the rows by itself
            var readings = batch.Select(dto => new Reading
            {
                RunId = dto.RunId,
                Timestamp = dto.Timestamp,
                Rpm = dto.Rpm,
                Torque = dto.Torque,
                WeightOnBit = dto.WeightOnBit,
                Vibration = dto.Vibration,
                Temperature = dto.Temperature
            }).ToList();

            db.Readings.AddRange(readings);     // AddRange = add many at once
            await db.SaveChangesAsync(ct);      // write them all in one line

            // (memory) Same readings, in the shape the dashboard wants, plus the machine id.
            // runEquipment[r.RunId] = "give me the value for this key
            var live = readings.Select(r => new LiveReadingDto(
                runEquipment[r.RunId], r.RunId, r.Timestamp,
                r.Rpm, r.Torque, r.WeightOnBit, r.Vibration, r.Temperature
            )).ToList();

            // Send to every browser connected to the hub
            // "readings" is the event name: the dashboard will listen for exactly that word
            await hub.Clients.All.SendAsync("readings", live, ct);

            // "200 ok" with a small answer { "saved": 3 }
            return Results.Ok(new { saved = readings.Count });
        });

        // GET /api/runs/{id}/readings?from=...&to=...
        // `app` (not group) becuase this path starts with /api/runs, not /api/readings
        app.MapGet("/api/runs/{id:guid}/readings", async (
            Guid id,                    // comes from the {id} in the path
            DateTimeOffset? from,       // comes from ?from=... (? optional)   
            DateTimeOffset? to,         // comes from ?to=...
            int? last,                  // comes from ?last=600: only the newest 600
            RigPulseDbContext db,   
            CancellationToken ct
        ) =>
        {
            //does this run exist? if not, 404
            bool exists = await db.Runs.AnyAsync(r => r.Id == id, ct);

            if (!exists)
            {
                return Results.NotFound($"Run {id} does not exist.");
            }

            // start with "all readings of this runs"
            // AsQueryable = still a plan, nothing is read from the database yet
            var query = db.Readings.Where(r => r.RunId == id);

            // add filters only if the caller gave a value
            if (from is not null)
            {
                query = query.Where(r => r.Timestamp >= from);
            }

            if (to is not null)
            {
                query = query.Where(r => r.Timestamp <= to);
            }

            // "last > 0" is false when the caller did not send it (null)
            if (last > 0)
            {
                // newest first, keep that many (SQL: ORDER BY ... DESC LIMIT).
                // The OrderBy below puts them back in oldest-first order.
                query = query.OrderByDescending(r => r.Timestamp).Take(last.Value);
            }

            // sort oldest first, then really go to the database
            var readings = await query
                .OrderBy(r => r.Timestamp)
                .Select(r => new ReadingDto(
                    r.RunId, r.Timestamp, r.Rpm, r.Torque,
                    r.WeightOnBit, r.Vibration, r.Temperature
                )).ToListAsync(ct);

            
            return Results.Ok(readings);
        });

        // GET /api/runs/{id}/kpis
        // Loads the readings of one run and returns the calculated numbers
        app.MapGet("/api/runs/{id:guid}/kpis", async (
            Guid id,
            RigPulseDbContext db,
            CancellationToken ct
        ) =>
        {
            // Does the run exist? if not 404
            bool exists = await db.Runs.AnyAsync(r => r.Id == id, ct);

            if (!exists)
            {
                return Results.NotFound($"Run {id} does not exists");
            }

            // load all readings of the run as ReadingDto
            var readings = await db.Readings 
                .Where(r => r.RunId == id)
                .Select(r => new ReadingDto(
                    r.RunId, r.Timestamp, r.Rpm, r.Torque,
                    r.WeightOnBit, r.Vibration, r.Temperature
                )).ToListAsync(ct);
            
            RunKpis kpis = KpiCalculator.Calculate(readings);

            return Results.Ok(kpis);
        });
    }
}