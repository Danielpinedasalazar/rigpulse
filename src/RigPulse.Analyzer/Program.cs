using Microsoft.EntityFrameworkCore;
using RigPulse.Analyzer;
using RigPulse.Data;

var builder = Host.CreateApplicationBuilder(args);

// "--once" on the command line is a shortcut for the setting Analyzer: Once = true
if (args.Contains("--once"))
{
    builder.Configuration["Analyzer:Once"] = "true";
}

builder.Services
    .AddOptions<AnalyzerOptions>()
    .Bind(builder.Configuration.GetSection(AnalyzerOptions.SectionName))
    .Validate(o => o.IntervalSeconds >= 1, "Analyzer: IntervalSeconds must be at least 1")
    .Validate(o => o.WindowSize >= 30, "Analyzer:WindowSize must be at least 30.")
    .ValidateOnStart();

builder.Services.AddDbContext<RigPulseDbContext>(o => 
    o.UseNpgsql(builder.Configuration.GetConnectionString("Db")));

builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();