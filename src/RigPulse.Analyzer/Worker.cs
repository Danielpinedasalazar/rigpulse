using Microsoft.EntityFrameworkCore;    // for ToListAsync, AnyAsync
using Microsoft.Extensions.Options;     // for IOptions
using RigPulse.Core;                    // for Limits
using RigPulse.Core.Analysis;           // for SpikeDetector
using RigPulse.Core.Models;             // for Reading, Alert, AlertSeverity
using RigPulse.Data;                    // for RigPulseDbContext

namespace RigPulse.Analyzer;

// IServiceFactory = a machine that makes "work areas" (scopes)
// The worker lives forever, but the DbContext must live only for one short job,
// so each pass asks for a new scope and gets a fresh DbContext inside it.
// logger = prints messages
// options = box with our settings from appsettings.json
// scopeFactory = make short lived work areas, each with its own DbContext
public class Worker(
    ILogger<Worker> logger,
    IOptions<AnalyzerOptions> options,
    IServiceScopeFactory scopeFactory,
    IHostApplicationLifetime lifetime
) : BackgroundService
{
    // _ : belongs to the whole class
    // readonly: can't be replaced later
    private readonly AnalyzerOptions _options = options.Value;

    // The metrics we check: its name and "how to read it from Reading"
    // Names must match the ones in Limits ("Vibration", "Temeperature")
    // Func<Reading, double> Get: its a funciton, gets a Reading, gives back a double (number)
    private static readonly (string Metric, Func<Reading, double> Get)[] Metrics =
    [
        // nameof returns the property name as a string.
        // r represents a Reading object; the lambda gets its value.
        (nameof(Reading.Vibration), r => r.Vibration),
        (nameof(Reading.Temperature), r => r.Temperature)
    ];

    // Runs once the program starts. It decides WHEN to work
    // RunPassAsync dows the work
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Analyzer started, one pass every {Seconds} s", _options.IntervalSeconds);

    // Alarm clock that rings every IntervalSeconds
    using var timer = new PeriodicTimer(TimeSpan.FromSeconds(_options.IntervalSeconds));

        // do { } while ( ) = do the block first, then check the condition
        // So the first pass happens right away, not after 60 seconds
        do
        {
            try
            {
                // Run one pass. "created" = how many NEW alerts it saved
                int created = await RunPassAsync(stoppingToken);
                logger.LogInformation("Pass finished: {Count} new alerts", created);
            }
            // If the pass fails, log it and keep running
            // "when" = don't catch Crtl + C (OperationCancelException), so the program can still stop
            catch (Exception ex) when (ex is not OperationCanceledException && !_options.Once)
            {
                logger.LogError(ex, "Pass failed, will try again at the next interval");
            }

            // --once mode: one pass was enough, so stop the hole program
            if (_options.Once)
            {
                lifetime.StopApplication();
                return;
            }
        }

        // Wait until the alarm clock rings. Returns false when the program is stopping
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    // One pass over all active runs. Returns the number of new alerts saved.
    // Task<int> = "a job finishes later and then gives an int"
    // ct = the stop signal, passed to the database calls so they stop on Ctrl + C too
    private async Task<int> RunPassAsync(CancellationToken ct)
    {
        // A new work area just for this pass. 
        // using = thrown away when the method ends
        // The worker lives forever, but DbContext should only live for one short job
        using var scope = scopeFactory.CreateScope();

        // Take a fresh DbContext out of that work area. 
        // "db" is how we read write in the database
        var db = scope.ServiceProvider.GetRequiredService<RigPulseDbContext>();

        // STEP 1 (database): ids of the run that have not ended
        // Run.Id = the id of a run (a Guid)
        // EndedAt == null = still going
        // Where/Select only build the question; ToListAsync sends it to PostgreSQL
        var ActiveRunIds = await db.Runs
            .Where(r => r.EndedAt == null)
            .Select(r => r.Id)
            .ToListAsync(ct);

        // Counts new alerts of this pass. Starts at 0
        int created = 0;

        // "runId" = the Run.Id of the run we are checking right now
        foreach (var runId in ActiveRunIds)
        {
            // STEP 2 (database): the 300 newest readings of this run
            // Reading.RunId = "which run this reading belongs to". Here it must equal our runId
            // (Reading.Id is different: it identifies that single reading)
            // OrderByDescending = newest first. Take(300) = keep only the first 300 of those
            // The sorting and Take happen inside PostgreSQL
            // ToListAsync brings the result into memory
            var window = await db.Readings
                .Where(r => r.RunId == runId)
                .OrderByDescending(r => r.Timestamp)
                .Take(_options.WindowSize)
                .ToListAsync(ct);

            // (memory) The list is newest -> oldest. Flip it to oldest -> newest,
            // because the spike detector needs time to go forward. Changes the list itself
            window.Reverse();

            // This run has no readings yet: Skip to the next run
            if (window.Count == 0)
            {
                continue;
            }

            // Step 3: check each metric. (metric, get) opens each pair of Metrics into two variables
            // First round: metric = "Vibration", get = r => r.Vibration
            foreach (var (metric, get) in Metrics)
            {
                // (memory) keep only this metric's numbers for the readings
                // Example: 300 readings objects -> [1.2, 1.4, 3.9, 1.3, ...]
                // Same order as "window": values[5] belongs to window[5]
                var values = window.Select(get).ToList();

                // Ask SpikeDetector which of those numbers look strange
                // Each spike has an Index (position in "values"), a Value and a Score
                var spikes = SpikeDetector.Detect(values, _options.Confidence);

                foreach (var spike in spikes)
                {
                    // Same position in "window" = the Reading that holds the strange number
                    // Example: spike.Index 2 -> window[2]
                    var reading = window[spike.Index];

                    // (database) Is there already an alert for this reading and this metric?
                    // Alert.ReadingId points to Reading.Id. Windows overlap between passes,
                    // so the same spike comes back ans we must not save it twice
                    bool exists = await db.Alerts.AnyAsync(
                        a => a.ReadingId == reading.Id && a.Metric == metric, ct
                    );

                    // Already saved in an earlier pass: skip to the next spike
                    if (exists)
                    {
                        continue;
                    }

                    // (memory) Create the alert and put it on the waiting list
                    // It is NOT in the database yet: that happens at SaveChangesAsync below
                    db.Alerts.Add(new Alert
                    {
                        RunId = runId,   // which run
                        ReadingId = reading.Id,  //Which exact reading was
                        Metric = metric,        // "Vibration" or "Temperature"
                        Value = spike.Value,    // the strange number
                        Score = spike.Score,     // How strange it is: bigger = stranger

                        // Over the alarm line (Vibration > 3.0) = Critical, otherwise Warning.
                        // Limits.For(metric) fings the rule by name; condition ? this : that
                        Severity = Limits.For(metric).IsAlarm(spike.Value)
                            ? AlertSeverity.Critical
                            : AlertSeverity.Warning,

                        CreatedAt = DateTimeOffset.UtcNow      // the moment we found it
                    });
                    
                    created++;
                }
            }

        }

        // STEP 4 (database): write all the waiting alerts to PostgreSQL in one go
        await db.SaveChangesAsync(ct);

        // Give the counter back to ExecuteAsync, which prints it
        return created;
    }

}