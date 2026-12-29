using Microsoft.EntityFrameworkCore;   // EF Core queries and database mapping methods.
using RigPulse.Core.Dtos;              // Request and response shapes shared between projects.
using RigPulse.Core.Models;            // Entity classes and alert severity codes.
using RigPulse.Data;                   // RigPulseDbContext gives access to PostgreSQL through EF Core.

namespace RigPulse.Api.Endpoints;

// A run groups one machine's samples between a start time and an optional end time.
// This extension method registers handlers for opening, closing and listing sessions.
public static class RunEndpoints
{
    // Extension method. The this parameter lets Program.cs call app.MapRunEndpoints().
    public static void MapRunEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/runs");

        // ============================================================
        // ENDPOINT 1: START A RUN
        // ============================================================

        // POST /api/runs binds the JSON body to CreateRunRequest.
        // The server supplies db from dependency injection and ct from the request lifetime.
        group.MapPost("/", async (
            CreateRunRequest request, // Contains the equipment ID from the JSON body.
            RigPulseDbContext db,      // Resolves the machine and saves its new session.
            CancellationToken ct) =>   // Passed to all database operations below.
        {
            // e represents one Equipment row. e.Id is the primary key in PostgreSQL.
            // request.EquipmentId is the integer from the JSON request body.
            // AnyAsync returns true when the query finds at least one match.
            // Equivalent SQL:
            // SELECT EXISTS (SELECT 1 FROM "Equipments" WHERE "Id" = @equipmentId);
            bool exists = await db.Equipments.AnyAsync(e => e.Id == request.EquipmentId, ct);

            // An unknown machine returns HTTP 404 immediately, before a run is allocated.
            if (!exists)                  // ! reverses the boolean returned by AnyAsync.
            {
                return Results.NotFound($"Equipment {request.EquipmentId} does not exists");
            }

            // An object initializer assigns three properties.
            // Generate a fresh session Guid, reuse the machine's integer key and record server time.
            // EndedAt remains null.
            var run = new Run
            {
                Id = Guid.NewGuid(),                 // Run.Id changes for every monitoring session.
                EquipmentId = request.EquipmentId,   // The number comes from CreateRunRequest.EquipmentId.
                StartedAt = DateTimeOffset.UtcNow    // Use the API server clock in UTC.
            };

            // Add registers the entity in memory. SaveChangesAsync sends the pending insert.
            // Equivalent SQL:
            // INSERT INTO "Runs" ("Id", "EquipmentId", "StartedAt", "EndedAt")
            // VALUES (@runId, @equipmentId, @startedAt, NULL);
            db.Runs.Add(run);

            await db.SaveChangesAsync(ct);  // Insert the new Runs row before responding.

            // HTTP 201 includes the new object and a Location header.
            // The simulator reads Id from the body.
            // This file defines no individual GET handler at that Location.
            return Results.Created($"/api/runs/{run.Id}", run);
        });

        // ============================================================
        // ENDPOINT 2: END AN EXISTING RUN
        // ============================================================

        // The guid route constraint matches a session key.
        // FindAsync checks tracked entities first, then looks up Runs.Id in the database.
        // [id] supplies the key values as a collection.
        group.MapPost("/{id:guid}/end", async (
            Guid id,                   // Run.Id from the route.
            RigPulseDbContext db,      // Tracks the entity we will update.
            CancellationToken ct) =>   // Signals HTTP cancellation.
        {
            var run = await db.Runs.FindAsync([id], ct);

            if (run is null)              // FindAsync found no matching Run.Id.
            {
                return Results.NotFound();
            }

            // ??= assigns the UTC time only when EndedAt is null.
            // Repeating this operation later preserves the stored end time.
            // Equivalent SQL when the property changes:
            // UPDATE "Runs" SET "EndedAt" = @end WHERE "Id" = @id;
            run.EndedAt ??= DateTimeOffset.UtcNow;

            await db.SaveChangesAsync(ct);  // Persist a changed EndedAt on the tracked Run.
            return Results.Ok(run);
        });

        // ============================================================
        // ENDPOINT 3: LIST RUNS FOR ALL MACHINES OR ONE MACHINE
        // ============================================================

        // GET /api/runs accepts an optional integer query parameter.
        // A missing equipmentId leaves the query unrestricted.
        group.MapGet("/", async (int? equipmentId, RigPulseDbContext db, CancellationToken ct) =>
        {
            // IQueryable<Run> describes work for EF to translate.
            // Assigning the result of Where retains the filter without executing SQL yet.
            var query = db.Runs.AsQueryable();

            if (equipmentId is not null)
            {
                // r represents a Run. equipmentId comes from the query string.
                // Example: /api/runs?equipmentId=2 keeps only sessions belonging to Rig Bravo.
                query = query.Where(r => r.EquipmentId == equipmentId);
            }

            // OrderByDescending puts the newest session first. ToListAsync executes the query.
            // Equivalent SQL for /api/runs?equipmentId=1:
            // SELECT * FROM "Runs" WHERE "EquipmentId" = 1 ORDER BY "StartedAt" DESC;
            return await query.OrderByDescending(r => r.StartedAt).ToListAsync(ct);
        });
    }
}
