using Microsoft.EntityFrameworkCore;   // EF Core queries and database mapping methods.
using Microsoft.Extensions.Options;    // IOptions<T> supplies the configured settings.
using RigPulse.Core;                   // Shared sensor limits and alarm rules.
using RigPulse.Core.Analysis;          // SpikeDetector and its SpikePoint results.
using RigPulse.Core.Models;            // Entity classes and alert severity codes.
using RigPulse.Data;                   // RigPulseDbContext gives access to PostgreSQL through EF Core.

namespace RigPulse.Analyzer;

// This BackgroundService polls PostgreSQL independently of the API.
// The primary constructor receives logging, settings, a factory for short-lived scopes and a
// way to request shutdown.
public class Worker(
    ILogger<Worker> logger,              // Writes pass results and exceptions.
    IOptions<AnalyzerOptions> options,   // Supplies the bound Analyzer settings.
    IServiceScopeFactory scopeFactory,   // Creates a scope for each scan.
    IHostApplicationLifetime lifetime    // Allows --once to stop the host.
) : BackgroundService
{
    // Read the configured options once for this worker.
    // The readonly field cannot be reassigned later.
    private readonly AnalyzerOptions _options = options.Value;

    // An array of pairs (tuples) connects a metric name to a function. nameof(Reading.Vibration)
    // produces "Vibration".
    // The accompanying lambda accepts one Reading and returns its vibration as a double.
    private static readonly (string Metric, Func<Reading, double> Get)[] Metrics =
    [
        (nameof(Reading.Vibration), r => r.Vibration),      // r is a Reading. The lambda returns a double.
        (nameof(Reading.Temperature), r => r.Temperature)   // The same sample supplies a different sensor.
    ];

    // ============================================================
    // METHOD 1: SCHEDULE ANALYSIS PASSES
    // ============================================================

    // The host calls this override and supplies a token to signal shutdown.
    // ExecuteAsync schedules work and RunPassAsync performs one scan.
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Analyzer started, one pass every {Seconds} s", _options.IntervalSeconds);

        // The using declaration disposes the timer on exit.
        // The do/while loop runs immediately, then awaits the next tick after each pass.
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(_options.IntervalSeconds));

        do
        {
            try
            {
                // Await unwraps Task<int> to the number of new alerts saved across all active runs.
                int created = await RunPassAsync(stoppingToken);
                logger.LogInformation("Pass finished: {Count} new alerts", created);
            }
            // The when filter catches a failure only in recurring mode and lets cancellation propagate.
            // In one-shot mode a failed scan escapes instead of being logged as a future retry.
            catch (Exception ex) when (ex is not OperationCanceledException && !_options.Once)
            {
                logger.LogError(ex, "Pass failed, will try again at the next interval");
            }

            // Request shutdown of the entire host after the first successful pass and leave
            // ExecuteAsync.
            if (_options.Once)
            {
                lifetime.StopApplication();
                return;
            }
        }

        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    // ============================================================
    // METHOD 2: ANALYZE ALL ACTIVE RUNS
    // ============================================================

    private async Task<int> RunPassAsync(CancellationToken ct)
    {
        // ------------------------------------------------------------
        // STEP 1: Open a database scope and get active session IDs.
        // ------------------------------------------------------------

        // The worker outlives a DbContext.
        // Create a fresh scope for this pass so tracked entities are released when the method
        // returns or throws.
        using var scope = scopeFactory.CreateScope();

        // Resolve the scoped EF Core context. ct carries the host's cancellation signal into each
        // database operation.
        var db = scope.ServiceProvider.GetRequiredService<RigPulseDbContext>();

        // r represents one Run. An absent EndedAt means the session is still open.
        // Equivalent SQL:
        // SELECT "Id" FROM "Runs" WHERE "EndedAt" IS NULL;
        var ActiveRunIds = await db.Runs
            .Where(r => r.EndedAt == null)   // r represents a Run whose end time is missing.
            .Select(r => r.Id)               // Extract Run.Id, a Guid.
            .ToListAsync(ct);                // Execute the SQL and return List<Guid>.

        // Count new alert objects across all runs and metrics.
        // The method returns this count only after saving.
        int created = 0;

        foreach (var runId in ActiveRunIds)
        {
            // ------------------------------------------------------------
            // STEP 2: Read the most recent measurements for one session.
            // ------------------------------------------------------------

            // runId came from the active run list. Each matching Reading.RunId points to it.
            // Equivalent SQL:
            // SELECT * FROM "Readings" WHERE "RunId" = @runId
            // ORDER BY "Timestamp" DESC LIMIT @windowSize;
            var window = await db.Readings
                .Where(r => r.RunId == runId)          // Here r represents a Reading belonging to the chosen Run.
                .OrderByDescending(r => r.Timestamp)   // Newest measurements first.
                .Take(_options.WindowSize)             // Keep at most WindowSize rows.
                .ToListAsync(ct);                      // Return a List<Reading> in analyzer memory.

            // Reverse the downloaded List<Reading> in place.
            // Choosing newest first in SQL and reversing here gives the most recent samples in
            // chronological order.
            window.Reverse();

            // A run can be created before its first upload.
            // Continue moves on to the next run.
            if (window.Count == 0)
            {
                continue;
            }

            // ------------------------------------------------------------
            // STEP 3: Extract one ordered list of numbers for each sensor.
            // ------------------------------------------------------------

            // Deconstruct each pair into a string and a function.
            // In memory, Select(get) is like looping over the window and appending get(sample) to a
            // List<double>.
            foreach (var (metric, get) in Metrics)
            {
                var values = window.Select(get).ToList();  // Example: [1.2, 1.3, 3.9, ...].

                // Detect receives one series at a time.
                // WindowSize caps the input list, while the detector's history length controls its internal
                // comparison window.
                var spikes = SpikeDetector.Detect(values, _options.Confidence);

                foreach (var spike in spikes)
                {
                    // ------------------------------------------------------------
                    // STEP 4: Find the original measurement and check for a duplicate.
                    // ------------------------------------------------------------

                    // Example with a flagged position 12.
                    // The 13th Reading in this list might have database Id 907.
                    // Use 907 as the foreign key, never 12.
                    var reading = window[spike.Index];

                    // A later scan may include samples that the previous scan already examined.
                    // Equivalent SQL:
                    // SELECT EXISTS (SELECT 1 FROM "Alerts"
                    //                WHERE "ReadingId" = @readingId AND "Metric" = @metric);
                    bool exists = await db.Alerts.AnyAsync(
                        // a represents a stored Alert. && requires both the reading ID and sensor to match.
                        a => a.ReadingId == reading.Id && a.Metric == metric, ct
                    );

                    // Continue skips only the current spike.
                    // The unique database index also enforces this pair if simultaneous passes race.
                    if (exists)
                    {
                        continue;
                    }

                    // ------------------------------------------------------------
                    // STEP 5: Build the Alert object in memory.
                    // ------------------------------------------------------------

                    // Stage a new entity in EF's change tracker.
                    // RunId came from the active run list and ReadingId came from the matching sample.
                    // PostgreSQL supplies Alert.Id during insertion.
                    db.Alerts.Add(new Alert
                    {
                        RunId = runId,            // Current Run.Id from ActiveRunIds.
                        ReadingId = reading.Id,   // Primary key of the exact Reading.
                        Metric = metric,          // For example, "Vibration".
                        Value = spike.Value,      // The original measurement, such as 3.9.
                        Score = spike.Score,      // Raw score from SpikePoint.

                        // The ternary expression chooses Critical when the measured value strictly exceeds the
                        // metric limit, otherwise Warning.
                        // CreatedAt records this scan's UTC time.
                        Severity = Limits.For(metric).IsAlarm(spike.Value)
                            ? AlertSeverity.Critical   // Value exceeds AlarmMax.
                            : AlertSeverity.Warning,   // Detected spike within the alarm maximum.

                        CreatedAt = DateTimeOffset.UtcNow
                    });

                    created++;                    // Increment once per staged alert.
                }
            }

        }

        // ------------------------------------------------------------
        // STEP 6: Commit the pending alerts for all runs.
        // ------------------------------------------------------------

        // Flush all staged inserts for this pass.
        // The API's AlertPublisher can discover committed rows on a later poll.
        await db.SaveChangesAsync(ct);

        return created;
    }

}
