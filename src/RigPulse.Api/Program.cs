// Using directives bring names and extension methods into scope.
// For example, RigPulse.Api.Endpoints lets the app call the route mapping methods below.
using Microsoft.EntityFrameworkCore;       // EF Core queries and database mapping methods.
using RigPulse.Data;                       // RigPulseDbContext gives access to PostgreSQL through EF Core.
using RigPulse.Api.Endpoints;              // Extension methods that register HTTP routes.
using Scalar.AspNetCore;                   // Interactive API reference in development.
using System.Text.Json.Serialization;      // JsonStringEnumConverter writes enum names in JSON.
using RigPulse.Api.Hubs;                   // TelemetryHub connects the API to live dashboard clients.
using RigPulse.Api;                        // AlertPublisher runs alongside the HTTP server.
using Microsoft.Extensions.AI;             // Chat client registration and function invocation.
using OllamaSharp;                         // OllamaApiClient communicates with the model server.
using RigPulse.Api.Ai;                     // Ollama settings and the tools available to the model.
using Microsoft.AspNetCore.RateLimiting;   // Fixed-window request limits.
using Azure.Monitor.OpenTelemetry.AspNetCore; // UseAzureMonitor sends the data to Azure.
using OpenTelemetry.Trace;                    // AddSource chooses which spans to collect.
using Microsoft.AspNetCore.Diagnostics.HealthChecks; // HealthCheckOptions.
using System.ClientModel.Primitives;       // BearerTokenPolicy adds the token to each request.
using Azure.Identity;                      // Gets tokens with your Azure identity.
using OpenAI;                              // OpenAIClientOptions.
using OpenAI.Chat;                         // ChatClient talks to the model.

// API entry point.
// Top-level statements run in order at startup.
// Register dependencies first, build the server, then connect incoming requests to handlers.
// var infers a fixed type from the expression on the right.
var builder = WebApplication.CreateBuilder(args);

// ------------------------------------------------------------
// STEP 1: Register API documentation and JSON serialization.
// ------------------------------------------------------------

// Register the service that describes HTTP routes in OpenAPI format.
// The development block later exposes the document.
builder.Services.AddOpenApi();

// SignalR handles live connections.
// It has its own JSON settings, so configure enum conversion here and again for HTTP.
// The browser compares severity with the string "Critical".
builder.Services.AddSignalR()
    .AddJsonProtocol(o =>
        o.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// ------------------------------------------------------------
// STEP 2: Connect the API to PostgreSQL and start the alert publisher with the host.
// ------------------------------------------------------------

// Register one EF context per dependency injection scope, typically one HTTP request.
// UseNpgsql selects PostgreSQL and reads the connection string under ConnectionStrings → Db.
builder.Services.AddDbContext<RigPulseDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Db")));

// The API hosts a background publisher alongside its request handlers.
// A separate executable detects spikes and inserts the alerts this publisher reads.
builder.Services.AddHostedService<AlertPublisher>();

// ------------------------------------------------------------
// STEP 3: Configure the model client and its callable tools.
// ------------------------------------------------------------

// Only declared here. The if below decides which client goes inside.
IChatClient model;

if (builder.Configuration["AI:Provider"] == "Azure")
{
    var azure = builder.Configuration.GetSection("AI:Azure").Get<AzureAiOptions>()
        ?? new AzureAiOptions();

    // The API's identity, the one from ai.tf. This only works inside Azure.
    var identity = new ManagedIdentityCredential(
        ManagedIdentityId.FromUserAssignedClientId(azure.ClientId));

    // Gets a temporary token with that identity and adds it to every request.
    // It also asks for a new one before it expires. The address says what it's for.
    var login = new BearerTokenPolicy(identity, "https://cognitiveservices.azure.com/.default");

    // The library marks this constructor as "may change", and that stops the build.
    // pragma says "I know, continue", only for these lines.
#pragma warning disable OPENAI001
    model = new ChatClient(azure.Deployment, login,
        new OpenAIClientOptions { Endpoint = new Uri(azure.Endpoint) })
        .AsIChatClient();   // Converts OpenAI's client into the shared interface.
#pragma warning restore OPENAI001
}
else
{
    // Your Mac: the same Ollama client as before.
    var ollama = builder.Configuration.GetSection("AI:Ollama").Get<OllamaOptions>()
        ?? new OllamaOptions();

    model = new OllamaApiClient(new Uri(ollama.Endpoint), ollama.Model);
}

// From here on, nobody needs to know which model was chosen.
builder.Services
    .AddChatClient(model)
    .UseFunctionInvocation()
    .UseOpenTelemetry()   // Creates a span for each call to the AI model.
    .UseLogging();

// A request gets a RigPulseTools instance using its scoped database context.
// This keeps EF's tracked objects scoped to that request.
builder.Services.AddScoped<RigPulseTools>();

// ------------------------------------------------------------
// STEP 4: Define the shared AI request limit.
// ------------------------------------------------------------

// Configure the named ask policy.
// It permits ten requests per fixed minute window and rejects excess requests with HTTP 429.
// There is no per-user partition here.
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;      // HTTP 429 means Too Many Requests.
    o.AddFixedWindowLimiter("ask", w =>
    {
        w.PermitLimit = 10;                   // Allow ten requests across the named policy.
        w.Window = TimeSpan.FromMinutes(1);   // Reset the allowance each minute.
    });
});

// Only Azure has this connection string. On your Mac it's empty, so this block
// is skipped. Without the if, the API would crash at startup on your Mac.
if (!string.IsNullOrEmpty(builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]))
{
    builder.Services.AddOpenTelemetry()
        // Collects every HTTP request and sends it to Application Insights.
        // It finds the connection string by itself, using that same name.
        .UseAzureMonitor()

        // A source is a library that creates spans. We ask for two more:
        .WithTracing(t => t
            .AddSource("Npgsql")                                  // Database queries.
            .AddSource("Experimental.Microsoft.Extensions.AI"));  // AI calls.
}

// Checks the DTO rules before each endpoint runs. If one fails, it answers 400.
builder.Services.AddValidation();

// Sends errors as JSON with a title, a status and a traceId.
// You can search that traceId in Application Insights.
builder.Services.AddProblemDetails();

// Adds a check that tries to connect to PostgreSQL.
builder.Services.AddHealthChecks()
    .AddDbContextCheck<RigPulseDbContext>();

// ------------------------------------------------------------
// STEP 5: Build the application and optionally migrate the database.
// ------------------------------------------------------------

// Build turns configuration and service registrations into the WebApplication used for
// routing.
var app = builder.Build();

// If enabled, create a temporary scope outside a request, apply pending database migrations,
// then dispose the scope and context at the closing brace.
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();

    var db = scope.ServiceProvider.GetRequiredService<RigPulseDbContext>();

    db.Database.Migrate();            // Apply migrations missing from the target database.
}

// ------------------------------------------------------------
// STEP 6: Register routes and start serving requests.
// ------------------------------------------------------------

// Development is an environment name.
// Here it enables the OpenAPI document and the interactive Scalar reference.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();              // Expose the machine-readable route descriptions.
    app.MapScalarApiReference();   // Display the interactive browser for those routes.
}

// If an endpoint crashes, answer a clean 500 without showing internal details.
app.UseExceptionHandler();

// Runs all the checks, so it answers 503 if the database is down.
app.MapHealthChecks("/health");

// Predicate chooses which checks to run. _ => false means none,
// so it only proves that the API itself can answer.
app.MapHealthChecks("/alive", new HealthCheckOptions { Predicate = _ => false });

// These extension methods register route handlers.
// Their lambdas run later when an HTTP request matches the method and path.
app.MapEquipmentEndpoints();   // List the machines.
app.MapRunEndpoints();         // Start, end and list monitoring sessions.
app.MapReadingEndpoints();     // Save readings, get history and calculate KPIs.
app.MapAlertEndpoints();       // Read or acknowledge alerts.
// Enable rate limiting middleware.
// RequireRateLimiting inside MapAskEndpoints selects the named policy for the question and
// report routes.
app.UseRateLimiter();
app.MapAskEndpoints();                // Register the question and report handlers.
// React's useTelemetry hook connects to this path.
// Run then starts serving traffic and waits for shutdown.
app.MapHub<TelemetryHub>("/hubs/telemetry");
app.Run();                            // Keep the server running until shutdown.
