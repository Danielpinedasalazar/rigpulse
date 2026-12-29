using Microsoft.EntityFrameworkCore;   // EF Core queries and database mapping methods.
using RigPulse.Data;                   // RigPulseDbContext gives access to PostgreSQL through EF Core.

namespace RigPulse.Api.Endpoints;

// The equipment list lets the UI match numeric equipment IDs with names and types.
// This static class groups the registration code without requiring a new instance.
public static class EquipmentEndpoints
{
    // The this parameter makes this an extension method, so Program can call
    // app.MapEquipmentEndpoints().
    // MapGroup supplies the shared URL prefix.
    // Extension method. The this parameter lets Program.cs call app.MapEquipmentEndpoints().
    public static void MapEquipmentEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/equipment");

        // ============================================================
        // ENDPOINT 1: LIST THE AVAILABLE MACHINES
        // ============================================================

        // For GET /api/equipment the framework supplies the scoped context and request
        // cancellation token. The async lambda returns a list serialized to JSON. Equivalent SQL
        // SELECT * FROM "Equipments". No ordering is requested.
        group.MapGet("/", async (RigPulseDbContext db, CancellationToken ct) =>

        // ToListAsync runs the query now. ASP.NET turns the result into a JSON array.
        // Example item: {"id":1,"name":"Rig Alpha","type":"Top drive"}.
        await db.Equipments.ToListAsync(ct)
        );
    }
}
