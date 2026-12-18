using Microsoft.EntityFrameworkCore;    // for UseNpgsql
using RigPulse.Data;                    // for RigPulseDbContext
using RigPulse.Api.Endpoints;           // for MapEquipmentEndpoints
using Scalar.AspNetCore;                // for MapScalarApiReferenc

// prepare the web app
var builder = WebApplication.CreateBuilder(args);

// adds a description page of your API
builder.Services.AddOpenApi();

//put the database connection in the toolbox
builder.Services.AddDbContext<RigPulseDbContext>(o => 
    o.UseNpgsql(builder.Configuration.GetConnectionString("Db")));  // Use postgreSQL at Db

var app = builder.Build();      // the app now exists

if (app.Environment.IsDevelopment())    // Only in this Pc, not online
{
    app.MapOpenApi();
    app.MapScalarApiReference();        // the page with buttons, at /scalar
}

app.MapEquipmentEndpoints();    // turn on the /api/equipment endpoints 
app.MapRunEndpoints();          // turn on the /api/run  
app.MapReadingEndpoints();      // turn on the /api/readings
app.Run();                      // Start listening