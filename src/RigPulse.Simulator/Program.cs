using RigPulse.Simulator;                  // Worker, API client and settings for this executable.

// ------------------------------------------------------------
// STEP 1: Prepare the simulator host and validate the timing settings.
// ------------------------------------------------------------

// These top-level statements are the simulator's entry point.
// The host builder reads configuration such as appsettings.json, environment variables and
// command-line arguments.
var builder = Host.CreateApplicationBuilder(args);

// Register typed settings with dependency injection, the host's system for constructing
// objects and supplying their dependencies.
// Bind matches property names to configuration keys.
builder.Services
    .AddOptions<SimulatorOptions>()
    .Bind(builder.Configuration.GetSection(SimulatorOptions.SectionName))  // Map configuration keys to public option properties.
    // The pattern includes both endpoints.
    // There are three seeded equipment IDs.
    // ValidateOnStart checks these conditions before the worker begins sampling.
    .Validate(o => o.MachineCount is >= 1 and <= 3, "Simulator:MachineCount must be between 1 and 3.")
    .Validate(o => o.IntervalMs >= 100, "Simulator:IntervalMs must be at least 100.")
    .ValidateOnStart();               // Reject invalid values before the first pass.

// ------------------------------------------------------------
// STEP 2: Register the worker and batch settings.
// ------------------------------------------------------------

// The host will construct Worker and run its ExecuteAsync method when the host starts.
builder.Services.AddHostedService<Worker>();

// Batching uses its own settings object.
// Reject intervals below one second at startup.
builder.Services
    .AddOptions<ApiOptions>()
    .Bind(builder.Configuration.GetSection(ApiOptions.SectionName))
    .Validate(o => o.BatchSeconds >= 1, "Api:BatchSeconds must be at least 1.")
    .ValidateOnStart();

// ------------------------------------------------------------
// STEP 3: Supply a configured HTTP client to the simulator.
// ------------------------------------------------------------

// Register a typed HTTP client.
// When one is requested, the callback receives the service provider and a client to
// configure before RigPulseApiClient receives it.
builder.Services.AddHttpClient<RigPulseApiClient>((serviceProvider, client) =>
{
    // Resolve IOptions<ApiOptions> and unwrap Value.
    // A missing required service throws immediately.
    var api = serviceProvider
        .GetRequiredService<Microsoft.Extensions.Options.IOptions<ApiOptions>>().Value;

    // With the default base address, posting to /api/runs targets
    // http://localhost:8080/api/runs.
    client.BaseAddress = new Uri(api.BaseUrl);
});

// ------------------------------------------------------------
// STEP 4: Start the background service.
// ------------------------------------------------------------

// Build creates the host from the registrations.
// Run starts it and waits for shutdown.
var host = builder.Build();
host.Run();
