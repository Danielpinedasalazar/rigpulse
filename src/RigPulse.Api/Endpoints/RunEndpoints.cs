using Microsoft.EntityFrameworkCore;    // for AnyAsync
using RigPulse.Core.Dtos;               // for CreateRunRequest
using RigPulse.Core.Models;             // for Run
using RigPulse.Data;                    // for RigPulseDbConext

namespace RigPulse.Api.Endpoints;

public static class RunEndpoints
{
    public static void MapRunEndpoints(this WebApplication app)
    {
         // a group: every address inside starts with /api/runs
        var group = app.MapGroup("/api/runs");  // all addresses starts with /api/runs

        // Start a run: POST /api/runs
        // "request" = the JSON message the caller sent, turned into a CreateRunRequest
        group.MapPost("/", async (CreateRunRequest request, RigPulseDbContext db,
        CancellationToken ct) =>
        {
            // AnyAsync = "is there at least one row like this?" => true or false
            // e => e.Id == ... : "e" is each machine; keep the ones with this Id
            bool exists = await db.Equipments.AnyAsync(e => e.Id == request.EquipmentId, ct);

            if (!exists)
            {
                // answer "404 not found" with a message, and stop
                return Results.NotFound($"Equipment {request.EquipmentId} does not exists");
            }

            // Build the new run. The ID is made here, we don't wait dor the database
            var run = new Run                           // create an empty Run object. like a blank form
            {
                // fill in each box of the form
                Id = Guid.NewGuid(),                
                EquipmentId = request.EquipmentId,
                StartedAt = DateTimeOffset.UtcNow
            };

            db.Runs.Add(run);   // put it in the "to save" pile (not saved yet)

            await db.SaveChangesAsync(ct);  // NOW write the pile to the database

            // Asnwer "201 created", with the address of the new run and the run itself
            return Results.Created($"/api/runs/{run.Id}", run);
        });

        // END A RUN: POST /api/runs/{id}/end
        // {id: guid} = a piece of the address that must look like a Guid; it gois into "id"
        group.MapPost("/{id:guid}/end", async (Guid id, RigPulseDbContext db, CancellationToken ct) =>
        {
            // FindAsync = look up one row by its primary key (its id)
            var run = await db.Runs.FindAsync([id], ct); 

            if (run is null)
            {
                return Results.NotFound();
            }

            // ??= means "if EndedAt is still empty, put this; if it already has a value, leave it"
            run.EndedAt ??= DateTimeOffset.UtcNow;

            await db.SaveChangesAsync(ct);    // save the change
            return Results.Ok(run);           // answer "200 ok" with the run  
        });

        // LIST RUNS: GET /api/runs or GET /api/runs?equipmentId=1
        // "int?" = a number that may be missing (when the caller does not sent it)
        group.MapGet("/", async (int? equipmentId, RigPulseDbContext db, CancellationToken ct) =>
        {
            var query = db.Runs.AsQueryable();      // a question to the databse, not asked yet

            if (equipmentId is not null)
            {
                query = query.Where(r => r.EquipmentId == equipmentId); // add a filter
            }

            // newest first, then ask the database now
            return await query.OrderByDescending(r => r.StartedAt).ToListAsync(ct);
        });
    }
}