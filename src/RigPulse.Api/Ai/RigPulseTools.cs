using System.ComponentModel;           // Description attributes explain functions to the AI.
using Microsoft.EntityFrameworkCore;   // EF Core queries and database mapping methods.
using RigPulse.Core.Dtos;              // Request and response shapes shared between projects.
using RigPulse.Core.Kpis;              // Calculator and run statistics.
using RigPulse.Core.Models;            // Entity classes and alert severity codes.
using RigPulse.Data;                   // RigPulseDbContext gives access to PostgreSQL through EF Core.

namespace RigPulse.Api.Ai;

// These methods give the chat client specific read operations.
// C# constructs the database queries.
// Description attributes supply tool and parameter guidance to the model.
public class RigPulseTools(RigPulseDbContext db)
{
    // ============================================================
    // TOOL 1: FIND THE NEWEST RUN AND READING FOR EACH MACHINE
    // ============================================================

    // Task<object> allows each tool to return its own shape.
    // An omitted ct defaults to a token without a cancellation signal.
    [Description("Current sensor values and latest run id of every machine. Not for counting anything.")]
    public async Task<object> GetFleetStatus(CancellationToken ct = default)
    {
        // Load the equipment rows once, then assemble one in-memory status object per machine.
        var machines = await db.Equipments.ToListAsync(ct);

        var status = new List<object>();  // Each element will describe one machine.

        foreach (var machine in machines)
        {
            // Match Run.EquipmentId to Equipment.Id.
            // ORDER BY "StartedAt" DESC LIMIT 1 picks the newest session even if it has ended.
            // FirstOrDefaultAsync returns null for an empty result.
            var run = await db.Runs
                // r is a Run. machine is the Equipment from the outer foreach.
                .Where(r => r.EquipmentId == machine.Id)
                .OrderByDescending(r => r.StartedAt)   // Newest run first.
                .FirstOrDefaultAsync(ct);              // Null when the machine has no runs.

            // The conditional skips this second lookup if no run exists.
            // Otherwise match Reading.RunId to Run.Id and take the newest sample.
            // A newly opened session may have no samples yet.
            var latest = run is null ? null : await db.Readings
                // Here r is a Reading. run.Id came from the previous database query.
                .Where(r => r.RunId == run.Id)
                .OrderByDescending(r => r.Timestamp)  // Newest reading in that run.
                .Select(r => new ReadingDto(
                    r.RunId, r.Timestamp, r.Rpm, r.Torque,
                    r.WeightOnBit, r.Vibration, r.Temperature
                ))
                .FirstOrDefaultAsync(ct);     // Null if the run has no readings yet.

            // new { ... } creates an anonymous type.
            // The ?. operator yields null when run is missing, so the machine can still appear in the
            // result.
            status.Add(new
            {
                Machine = machine.Name,
                LatestRunId = run?.Id,    // ?. avoids accessing Id on a missing run.
                LatestReading = latest,   // A ReadingDto or null.
            });
        }

        return status;
    }

    // ============================================================
    // TOOL 2: CALCULATE ONE RUN SUMMARY
    // ============================================================

    // The model supplies a run Guid, often from the fleet tool.
    // Project matching rows to DTOs and materialize them before calling the shared in-memory
    // calculator.
    [Description("Gets the KPIs (average, max, time above alarm) of one run.")]
    public async Task<object> GetRunKpis(
        [Description("The run id. Get it from GetFleetStatus.")] Guid runId,
        CancellationToken ct = default
    ){
        var readings = await db.Readings
            // Compare each Reading.RunId with the Guid supplied to this tool.
            .Where(r => r.RunId == runId)
            .Select(r => new ReadingDto(
                r.RunId, r.Timestamp, r.Rpm, r.Torque,
                r.WeightOnBit, r.Vibration, r.Temperature
            )).ToListAsync(ct);

        // An empty result returns a string.
        // This tool alone cannot distinguish an unknown run from one awaiting its first sample.
        // The report endpoint checks existence separately.
        if (readings.Count == 0)
        {
            return "No readings found for this run";
        }

        return KpiCalculator.Calculate(readings);  // Use all matching rows in application memory.
    }

    // ============================================================
    // TOOL 3: COUNT ALERTS BY MACHINE, METRIC AND SEVERITY
    // ============================================================

    // Optional bounds and severity allow a single tool to answer several kinds of alert
    // questions.
    // The time axis here is detection time.
    [Description("Counts alerts per machine and metric (Vibration, Temperature). Use it for every question about alerts, such as which machine had the most or how many there were. Without dates it covers the last 24 hours.")]
    public async Task<object> GetAlerts(
        [Description("Start of the range, ISO 8601. Optional.")] DateTimeOffset? from = null,
        [Description("End of the range, ISO 8601. Optional.")] DateTimeOffset? to = null,
        [Description("Warning or Critical. Optional.")] string? severity = null,
        CancellationToken ct = default)
    {
        // ?? picks the supplied bound when present.
        // Otherwise end defaults to now and start defaults to 24 hours before that end.
        // Convert both to UTC for comparison.
        var end = (to ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var start = (from ?? end.AddHours(-24)).ToUniversalTime();  // With no bounds, start is 24 hours before now.

        // Keep the query deferred.
        // Both endpoints are inclusive.
        // TryParse writes an enum into level when parsing succeeds. true allows different letter
        // cases.
        // A failed parse leaves all severities in scope.
        var query = db.Alerts.Where(a => a.CreatedAt >= start && a.CreatedAt <= end);

        if (Enum.TryParse<AlertSeverity>(severity, true, out var level))
        {
            query = query.Where(a => a.Severity == level);  // level is the parsed AlertSeverity enum.
        }

        // The first join follows Alert.RunId to Run.Id.
        // The second follows Run.EquipmentId to Equipment.Id.
        // Each result selector carries only fields needed by the next operation.
        var counts = await query
            // a is an Alert and r is a Run. Match the foreign key to the session primary key.
            .Join(db.Runs, a => a.RunId, r => r.Id,
                (a, r) => new { a.Metric, a.Severity, r.EquipmentId })
            // x is the previous join result. e is an Equipment. Match the machine IDs.
            .Join(db.Equipments, x => x.EquipmentId, e => e.Id,
                (x, e) => new { Machine = e.Name, x.Metric, x.Severity })
            // SQL groups by machine NAME, metric and severity.
            // COUNT(*) is computed per combination.
            // A machine with two warnings and one critical for vibration contributes two rows with
            // counts 2 and 1.
            .GroupBy(x => new { x.Machine, x.Metric, x.Severity })
            // g.Key holds the three shared fields. Count counts alerts in just this group.
            .Select(g => new { g.Key.Machine, g.Key.Metric, g.Key.Severity, Count = g.Count() })
            // Execute the grouped SQL query and load the results into memory.
            .ToListAsync(ct);

        // After ToListAsync, ordering and enum-to-string conversion run in memory.
        // The largest group may belong to a different machine than the one with the largest overall
        // total.

        // Equivalent SQL without the optional severity filter:
        // SELECT e."Name", a."Metric", a."Severity", COUNT(*)
        // FROM "Alerts" a JOIN "Runs" r ON r."Id" = a."RunId"
        // JOIN "Equipments" e ON e."Id" = r."EquipmentId"
        // WHERE a."CreatedAt" BETWEEN @start AND @end
        // GROUP BY e."Name", a."Metric", a."Severity";
        return counts
            .OrderByDescending(c => c.Count)  // c is a single category count.
            .Select(c => new { c.Machine, c.Metric, Severity = c.Severity.ToString(), c.Count });
    }

    // ============================================================
    // TOOL 4: COMPARE TWO RUN SUMMARIES
    // ============================================================

    // Await two calls sequentially on the same scoped DbContext.
    // The anonymous result labels the summaries RunA and RunB.
    // Interpreting the difference is left to the caller.
    [Description("Compares the KPIs of two runs.")]
    public async Task<object> CompareRuns(
        [Description("First run id.")] Guid runA,
        [Description("Second run id.")] Guid runB,
        CancellationToken ct = default)
    {
        return new
        {
            RunA = await GetRunKpis(runA, ct),   // Await the first summary before using the same context again.
            RunB = await GetRunKpis(runB, ct)    // The second result has its own label in the JSON response.
        };
    }
}
