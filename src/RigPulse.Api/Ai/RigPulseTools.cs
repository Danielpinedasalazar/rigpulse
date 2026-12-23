using System.ComponentModel;            // for [Description]
using Microsoft.EntityFrameworkCore;    // for ToListAsync, CountAsync
using RigPulse.Core.Dtos;               // for ReadingDto
using RigPulse.Core.Kpis;               // for KpiCalculator
using RigPulse.Core.Models;             // for AlertSeverity
using RigPulse.Data;                    // for RigPulseDbContext

namespace RigPulse.Api.Ai;

// (RigPulseDbContext db) = a "primary constructor": db can be used in every method
// All methods only READ. The model has no way to change or delete data
public class RigPulseTools(RigPulseDbContext db)
{
    [Description("Lists every machine with its latest run id, latest reading and number of alerts in the last 24 hours.")]
    public async Task<object> GetFleetStatus(CancellationToken ct = default)
    {
        var since = DateTimeOffset.UtcNow.AddHours(-24);
        var machines = await db.Equipments.ToListAsync(ct);

        // object = "any type": we fill the list with small unnamed objects
        var status = new List<object>();

        foreach (var machine in machines)
        {
            // the newest run of this machine, or null if it has none
            var run = await db.Runs
                .Where(r => r.EquipmentId == machine.Id)
                .OrderByDescending(r => r.StartedAt)
                .FirstOrDefaultAsync(ct);

                // the newest reading of that run
                var latest = run is null ? null : await db.Readings
                    .Where(r => r.RunId == run.Id)
                    .OrderByDescending(r => r.Timestamp)
                    .Select(r => new ReadingDto(
                        r.RunId, r.Timestamp, r.Rpm, r.Torque,
                    r.WeightOnBit, r.Vibration, r.Temperature
                    ))
                    .FirstOrDefaultAsync(ct);

                // (database) count the alerts whose run belongs to this machine
                var alerts = await db.Alerts.CountAsync(a => 
                    a.CreatedAt >= since &&
                    db.Runs.Any(r => r.Id == a.RunId && r.EquipmentId == machine.Id), ct);

            // "new { ... }" = an anonymous object. run?.id = null if there is no run
            status.Add(new
            {
                Machine = machine.Name,
                LatestRunId = run?.Id,
                LatestReading = latest,
                AlertsLast24Hours = alerts
            });
        }

        return status;
    }

    [Description("Gets the KPIs (average, max, time above alarm) of one run.")]
    public async Task<object> GetRunKpis(
        [Description("The run id. Get it from GetFleetStatus.")] Guid runId,
        CancellationToken ct = default
    ){
        var readings = await db.Readings
            .Where(r => r.RunId == runId)
            .Select(r => new ReadingDto(
                r.RunId, r.Timestamp, r.Rpm, r.Torque,
                r.WeightOnBit, r.Vibration, r.Temperature
            )).ToListAsync(ct);

        // Tell the model in words, so it does'nt invent numbers
        if (readings.Count == 0)
        {
            return "No readings found for this run";
        }

        return KpiCalculator.Calculate(readings);
    }

    [Description("Counts alerts per machine, metric and severity in a time range. Without dates it uses the last 24 hours.")]
    public async Task<object> GetAlerts(
        [Description("Start of the range, ISO 8601. Optional.")] DateTimeOffset? from = null,
        [Description("End of the range, ISO 8601. Optional.")] DateTimeOffset? to = null,
        [Description("Warning or Critical. Optional.")] string? severity = null,
        CancellationToken ct = default)
    {
        // PostgreSQL only accepts UTC times here, and the model may send local ones
        var end = (to ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var start = (from ?? end.AddHours(-24)).ToUniversalTime();

        var query = db.Alerts.Where(a => a.CreatedAt >= start && a.CreatedAt <= end);

        // TryParse = turn the text into the enum. false if it isn't a valid name
        // true = ignore upper/lower case. out var level = where the result goes
        if (Enum.TryParse<AlertSeverity>(severity, true, out var level))
        {
            query = query.Where(a => a.Severity == level);
        }

        // Send counts, not hundreds of rows: a small model gets lost in long lists
        var counts = await query
            // alert -> its run (to know the machine id)
            .Join(db.Runs, a => a.RunId, r => r.Id,
                (a, r) => new { a.Metric, a.Severity, r.EquipmentId })
            // machine id -> machine name
            .Join(db.Equipments, x => x.EquipmentId, e => e.Id,
                (x, e) => new { Machine = e.Name, x.Metric, x.Severity })
            // GroupBy = one group per combination (SQL: GROUP BY)
            .GroupBy(x => new { x.Machine, x.Metric, x.Severity })
            // g.Key = the combination, g.Count() = how many alerts are in it
            .Select(g => new { g.Key.Machine, g.Key.Metric, g.Key.Severity, Count = g.Count() })
            .ToListAsync(ct);
        
        // (memory) biggest count first, so the model sees the "winner" at the top.
        // Severity as a word, "Critical", not as a number.
        return counts
            .OrderByDescending(c => c.Count)
            .Select(c => new { c.Machine, c.Metric, Severity = c.Severity.ToString(), c.Count });
    }

    [Description("Compares the KPIs of two runs.")]
    public async Task<object> CompareRuns(
        [Description("First run id.")] Guid runA,
        [Description("Second run id.")] Guid runB,
        CancellationToken ct = default)
    {
        // reuse the method above, once for each run
        return new
        {
            RunA = await GetRunKpis(runA, ct),
            RunB = await GetRunKpis(runB, ct)
        };
    }
}