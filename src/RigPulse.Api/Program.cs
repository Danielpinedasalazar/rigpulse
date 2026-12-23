using Microsoft.EntityFrameworkCore;    // for UseNpgsql
using RigPulse.Data;                    // for RigPulseDbContext
using RigPulse.Api.Endpoints;           // for MapEquipmentEndpoints
using Scalar.AspNetCore;                // for MapScalarApiReferenc
using System.Text.Json.Serialization;
using RigPulse.Api.Hubs;
using RigPulse.Api;
using Microsoft.Extensions.AI;          // for AddChatClient and UseFunctionInvocation
using OllamaSharp;                      // for OllamaApiClient
using RigPulse.Api.Ai;                  // for OllamaOptions
using Microsoft.AspNetCore.RateLimiting;    // for AddFixedWindowLimiter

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

// Read the "AI:Ollama" settings into an OllamaOptions object.
// GetSection = that part of the settings. Get<T> = turn it into a T.
// ?? new OllamaOptions() = if the section doesn't exist, use the defaults.
var ollama = builder.Configuration.GetSection("AI:Ollama").Get<OllamaOptions>()
    ?? new OllamaOptions();

// Put an IChatClient in the toolbox. IChatClient = "something you can chat with".
// The rest of the code only knows this interface, so later we can swap
// Ollama for Azure OpenAI by changing just these lines.
builder.Services
    // the real client that talks to Ollama
    .AddChatClient(new OllamaApiClient(new Uri(ollama.Endpoint), ollama.Model))
    // when the model asks for one of our C# methods, run it and give it the result
    .UseFunctionInvocation()
    // write what happens to the logs
    .UseLogging();

// Scoped = a new RigPulseTools for each request, like the DbContext it uses.
builder.Services.AddScoped<RigPulseTools>();

// The "ask" rule: 10 requests in each window of 1 minute.
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;            // 429 = "too many requests"
    o.AddFixedWindowLimiter("ask", w =>
    {
        w.PermitLimit = 10;
        w.Window = TimeSpan.FromMinutes(1);
    });
});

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
app.UseRateLimiter();           // turn the limiter on
app.MapAskEndpoints();          // turn on /api/ask
app.MapHub<TelemetryHub>("/hubs/telemetry");       // Browsers connects at this address
app.Run();                      // Start listening