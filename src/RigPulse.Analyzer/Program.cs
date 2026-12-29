using Microsoft.EntityFrameworkCore;   // EF Core queries and database mapping methods.
using RigPulse.Analyzer;               // AnalyzerOptions and the analysis Worker.
using RigPulse.Data;                   // RigPulseDbContext gives access to PostgreSQL through EF Core.

// ------------------------------------------------------------
// STEP 1: Read startup settings and the optional --once flag.
// ------------------------------------------------------------

// Entry point for the independent analyzer process.
// The generic host supplies logging, configuration and a lifetime for background services.
var builder = Host.CreateApplicationBuilder(args);

// A standalone --once argument overrides the nested Analyzer setting before binding.
// The binder converts the string "true" into a bool.
if (args.Contains("--once"))
{
    builder.Configuration["Analyzer:Once"] = "true";
}

// ------------------------------------------------------------
// STEP 2: Bind and validate the analyzer settings.
// ------------------------------------------------------------

// Bind settings and check them at startup.
// A window smaller than 30 could never pass SpikeDetector's default minimum sample check.
builder.Services
    .AddOptions<AnalyzerOptions>()
    .Bind(builder.Configuration.GetSection(AnalyzerOptions.SectionName))  // Map configuration keys to public option properties.
    .Validate(o => o.IntervalSeconds >= 1, "Analyzer: IntervalSeconds must be at least 1")
    .Validate(o => o.WindowSize >= 30, "Analyzer:WindowSize must be at least 30.")
    .ValidateOnStart();               // Reject invalid values before the first pass.

// ------------------------------------------------------------
// STEP 3: Configure PostgreSQL and launch the worker.
// ------------------------------------------------------------

// Configure EF Core to use PostgreSQL via Npgsql.
// The key Db resolves under ConnectionStrings.
// To see incoming samples this process must target the same database as the API.
builder.Services.AddDbContext<RigPulseDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Db")));

// Register the long-lived worker.
// Build assembles the host and Run starts it and waits for shutdown.
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
