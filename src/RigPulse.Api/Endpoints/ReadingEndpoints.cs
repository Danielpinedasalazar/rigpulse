using Microsoft.EntityFrameworkCore;   // EF Core queries and database mapping methods.
using Microsoft.AspNetCore.SignalR;    // SignalR hub types for real-time communication.
using RigPulse.Api.Hubs;               // TelemetryHub connects the API to live dashboard clients.
using RigPulse.Core.Dtos;              // Request and response shapes shared between projects.
using RigPulse.Core.Kpis;              // Calculator and run statistics.
using RigPulse.Core.Models;            // Entity classes and alert severity codes.
using RigPulse.Data;                   // RigPulseDbContext gives access to PostgreSQL through EF Core.

namespace RigPulse.Api.Endpoints;

// Three paths use the same samples.
// The simulator uploads batches, the chart requests ordered history and the KPI endpoint
// summarizes a whole run.
// Only uploads broadcast live data.
public static class ReadingEndpoints
{
    // Extension method. The this parameter lets Program.cs call app.MapReadingEndpoints().
    public static void MapReadingEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/readings");  // Prefix for the batch endpoint.

        // ============================================================
        // ENDPOINT 1: SAVE A BATCH AND SEND IT TO CONNECTED BROWSERS
        // ============================================================

        // A single batch may contain readings from several machines and runs.
        group.MapPost("/", async (
            List<ReadingDto> batch,   // JSON array sent by the simulator.
            RigPulseDbContext db,     // Request-scoped access to PostgreSQL.
            IHubContext<TelemetryHub> hub, // Sends live readings to the browser.
            CancellationToken ct) =>       // Signals a cancelled HTTP request.
        {
            // ------------------------------------------------------------
            // STEP 1: Reject empty submissions.
            // ------------------------------------------------------------

            // Return HTTP 400 before querying the database if there is nothing to store.
            if (batch.Count == 0)
            {
                return Results.BadRequest("The batch is empty.");
            }

            // ------------------------------------------------------------
            // STEP 2: Validate the run IDs and look up their machines.
            // ------------------------------------------------------------

            // r represents one incoming ReadingDto. r.RunId was assigned when its run started.
            // Example with shortened IDs: [A, A, B] becomes [A, B].
            var runIds = batch
                .Select(r => r.RunId)   // List entries become session keys.
                .Distinct()             // Keep each requested key once.
                .ToList();              // Materialize a List<Guid> in API memory.

            // Build a Dictionary<Guid, int>. The key is Run.Id and the value is Run.EquipmentId.
            // Equivalent SQL before constructing the dictionary in memory:
            // SELECT * FROM "Runs" WHERE "Id" IN (@runA, @runB);
            var runEquipment = await db.Runs
                // Here r represents a Run entity. Contains checks whether its primary key is in our list.
                .Where(r => runIds.Contains(r.Id))
                // The first lambda chooses the dictionary key. The second chooses its value.
                // Example: run A belongs to machine 1, so runEquipment[A] returns 1.
                .ToDictionaryAsync(r => r.Id, r => r.EquipmentId, ct);

            // The dictionary can only contain requested IDs.
            // Comparing its size with the DISTINCT count catches a missing run before saving any
            // samples.
            // This check accepts ended runs too.
            if (runEquipment.Count != runIds.Count)
            {
                return Results.BadRequest("One or more runs do not exist");
            }

            // ------------------------------------------------------------
            // STEP 3: Convert incoming DTOs to entities and save them.
            // ------------------------------------------------------------

            // dto represents one ReadingDto. The lambda after => returns a new Reading.
            // Select applies that conversion once per sample. ToList runs it now so the
            // same entity objects can be saved and then reused for the live payload.
            // With a helper called ToEntity containing the initializer below, the loop is
            // var readings = new List<Reading>();
            // foreach (ReadingDto sample in batch) readings.Add(ToEntity(sample));
            var readings = batch.Select(dto => new Reading
            {
                RunId = dto.RunId,           // Left side belongs to Reading. Right side belongs to ReadingDto.
                Timestamp = dto.Timestamp,   // Preserve sample time even if the batch arrived later.
                Rpm = dto.Rpm,
                Torque = dto.Torque,
                WeightOnBit = dto.WeightOnBit,
                Vibration = dto.Vibration,
                Temperature = dto.Temperature
            }).ToList();

            // AddRange registers all new entities.
            // SaveChangesAsync performs the inserts and EF obtains the generated Reading.Id values.
            // One save can involve multiple SQL statements.
            db.Readings.AddRange(readings);
            await db.SaveChangesAsync(ct);  // PostgreSQL now assigns each Reading.Id.

            // ------------------------------------------------------------
            // STEP 4: Attach each machine ID and broadcast the saved samples.
            // ------------------------------------------------------------

            // The source is now a List<Reading>.
            // Lookup by RunId adds EquipmentId for React.
            // For example, if run A belongs to machine 1, runEquipment[A] supplies 1 for every sample
            // from A.
            var live = readings.Select(r => new LiveReadingDto(
                runEquipment[r.RunId], r.RunId, r.Timestamp,
                r.Rpm, r.Torque, r.WeightOnBit, r.Vibration, r.Temperature
            )).ToList();

            // Push the list to connected clients after the database save.
            // A failed broadcast cannot undo that save.
            // The separate HTTP response below reports the number of submitted rows.
            await hub.Clients.All.SendAsync("readings", live, ct);

            return Results.Ok(new { saved = readings.Count });  // Example HTTP 200 body: {"saved":15}.
        });

        // ============================================================
        // ENDPOINT 2: GET THE MEASUREMENT HISTORY OF ONE RUN
        // ============================================================

        // The route supplies Run.Id.
        // Nullable from and to set inclusive sample-time boundaries.
        // Optional last limits how many of the newest matching samples to return.
        app.MapGet("/api/runs/{id:guid}/readings", async (
            Guid id,                // Run.Id from the URL path.
            DateTimeOffset? from,   // Optional ?from= lower bound.
            DateTimeOffset? to,     // Optional ?to= upper bound.
            int? last,              // Example: ?last=600.
            RigPulseDbContext db,   // Scoped EF Core context.
            CancellationToken ct    // Request cancellation signal.
        ) =>
        {
            // Distinguish a nonexistent run (404) from an existing run with no readings (200 with an
            // empty list).
            bool exists = await db.Runs.AnyAsync(r => r.Id == id, ct);  // r.Id is Runs.Id.

            if (!exists)
            {
                return Results.NotFound($"Run {id} does not exist.");
            }

            // Build IQueryable<Reading> using Reading.RunId, the foreign key.
            // Each reassignment adds a condition to the same eventual database command.
            var query = db.Readings.Where(r => r.RunId == id);

            if (from is not null)
            {
                query = query.Where(r => r.Timestamp >= from);  // Include the lower boundary.
            }

            if (to is not null)
            {
                query = query.Where(r => r.Timestamp <= to);  // Include the upper boundary.
            }

            // A null, zero or negative limit leaves all matches.
            // A positive last makes .Value safe and selects the newest N before reordering them for the
            // chart.
            if (last > 0)
            {
                query = query.OrderByDescending(r => r.Timestamp).Take(last.Value);
            }

            // Equivalent SQL with last supplied and no time bounds (columns abbreviated)
            // SELECT * FROM (
            //     SELECT * FROM "Readings" WHERE "RunId" = @id
            //     ORDER BY "Timestamp" DESC LIMIT @last
            // ) AS recent ORDER BY "Timestamp" ASC;
            // For times 1, 2, 3 and last=2 the inner query keeps 3, 2 and the outer query returns
            // 2, 3. Select projects only the DTO columns. ToListAsync executes the composed query.
            var readings = await query
                // Restore chronological order after taking the newest rows.
                .OrderBy(r => r.Timestamp)
                // r represents a stored Reading. The DTO omits its database key.
                .Select(r => new ReadingDto(
                    r.RunId, r.Timestamp, r.Rpm, r.Torque,
                    r.WeightOnBit, r.Vibration, r.Temperature
                )).ToListAsync(ct);

            return Results.Ok(readings);
        });

        // ============================================================
        // ENDPOINT 3: CALCULATE STATISTICS FOR ONE RUN
        // ============================================================

        // The KPI route also checks existence.
        // It deliberately loads the whole run, even if the browser is displaying just a short chart
        // window.
        app.MapGet("/api/runs/{id:guid}/kpis", async (
            Guid id,
            RigPulseDbContext db,
            CancellationToken ct
        ) =>
        {
            bool exists = await db.Runs.AnyAsync(r => r.Id == id, ct);  // Missing run returns 404.

            if (!exists)
            {
                return Results.NotFound($"Run {id} does not exists");
            }

            // Select returns the fields needed by ReadingDto for every sample in this run.
            // Equivalent SQL:
            // SELECT "RunId", "Timestamp", "Rpm", "Torque", "WeightOnBit", "Vibration", "Temperature"
            // FROM "Readings" WHERE "RunId" = @id;
            var readings = await db.Readings
                // Compare Reading.RunId with the Run.Id captured from the URL.
                .Where(r => r.RunId == id)
                // Only the properties needed by KpiCalculator are projected.
                .Select(r => new ReadingDto(
                    r.RunId, r.Timestamp, r.Rpm, r.Torque,
                    r.WeightOnBit, r.Vibration, r.Temperature
                )).ToListAsync(ct);

            // After materialization the C# calculator sorts and computes statistics in API memory.
            // Results.Ok serializes the resulting RunKpis as an HTTP 200 response.
            RunKpis kpis = KpiCalculator.Calculate(readings);

            return Results.Ok(kpis);
        });
    }
}
