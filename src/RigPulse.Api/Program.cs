using Microsoft.EntityFrameworkCore;    // for UseNpgsql
using RigPulse.Data;                    // for RigPulseDbContext
using RigPulse.Api.Endpoints;           // for MapEquipmentEndpoints
using Scalar.AspNetCore;                // for MapScalarApiReferenc
using System.Text.Json.Serialization;
using RigPulse.Api.Hubs;
using RigPulse.Api;

// prepare the web app
var builder = WebApplication.CreateBuilder(args);

// adds a description page of your API
builder.Services.AddOpenApi();

// same enum-as-text rule, this time for the SignalR messages
builder.Services.AddSignalR()
    .AddJsonProtocol(o =>
        o.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// send enums as text ("critical") and not as numbers (2) in the JSON
builder.Services.ConfigureHttpJsonOptions(o => 
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

//put the database connection in the toolbox
builder.Services.AddDbContext<RigPulseDbContext>(o => 
    o.UseNpgsql(builder.Configuration.GetConnectionString("Db")));  // Use postgreSQL at Db

builder.Services.AddHostedService<AlertPublisher>();

var app = builder.Build();      // the app now exists

// If the setting Database:MigrateOnStartup is true, create/update the tables now.
// A missing setting counts as false, so a normal "dotnet run" does nothing here.
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    // The DbContext lives in a "scope" (a short-lived work area).
    // Normally ASP.NET makes one per web request; at startup there is no request,
    // so we make one ourselves. "using" = clean it up when this block ends.
    using var scope = app.Services.CreateScope();

    // take a RigPulseDbContext out of the toolbox
    var db = scope.ServiceProvider.GetRequiredService<RigPulseDbContext>();

    // = what "dotnet ef database update" does: apply the migrations that are missing
    db.Database.Migrate();
}

if (app.Environment.IsDevelopment())    // Only in this Pc, not online
{
    app.MapOpenApi();
    app.MapScalarApiReference();        // the page with buttons, at /scalar
}

app.MapEquipmentEndpoints();    // turn on the /api/equipment endpoints 
app.MapRunEndpoints();          // turn on the /api/run  
app.MapReadingEndpoints();      // turn on the /api/readings
app.MapAlertEndpoints();        // turn on the /api/alerts endpoints
app.MapHub<TelemetryHub>("/hubs/telemetry");       // Browsers connects at this address
app.Run();                      // Start listening