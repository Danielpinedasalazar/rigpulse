using Microsoft.EntityFrameworkCore;    // for ToListAsync
using RigPulse.Data;                    // for RigPulseDbContext

namespace RigPulse.Api.Endpoints;

// static = a toolbox of methods
public static class EquipmentEndpoints
{
    public static void MapEquipmentEndpoints(this WebApplication app)
    {
        // a group: every address inside starts with /api/equipment
        var group = app.MapGroup("/api/equipment");

        // MapGet = "When someone asks (GET) for the address /api/equipment/, run this"
        // The lambda gets two things by itself:
        // db = the database connection
        // ct = a "please cancel" signal (for example, te browser tab closed)
        group.MapGet("/", async (RigPulseDbContext db, CancellationToken ct) => 
        
        // read ALL rows of Equipments into a list, without freezing the app (async/await)
        // whatever the lambda returns is sent back as JSON
        await db.Equipments.ToListAsync(ct)
        );
    }
}