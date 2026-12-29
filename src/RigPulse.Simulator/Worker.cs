namespace RigPulse.Simulator;
using RigPulse.Core;                  // Shared sensor limits and alarm rules.
using RigPulse.Core.Simulation;       // SensorModel and simulated fault types.
using Microsoft.Extensions.Options;   // IOptions<T> supplies the configured settings.
using RigPulse.Core.Dtos;             // Request and response shapes shared between projects.

// This background service owns the sampling loop.
// The host supplies logging, two sets of configuration and the HTTP client through the
// primary constructor.
public class Worker(ILogger<Worker> logger, IOptions<SimulatorOptions> options,
                    IOptions<ApiOptions> apiOptions, RigPulseApiClient api) : BackgroundService
{
    // Value unwraps the configured object.
    // These fields preserve the startup settings across timer ticks.
    private readonly SimulatorOptions _options = options.Value;  // Sampling options from the Simulator section.

    private readonly ApiOptions _apiOptions = apiOptions.Value;  // Batch timing from the Api section.

    // Override supplies the implementation expected by BackgroundService.
    // This Task represents the lifetime of the loop.
    // The host signals stoppingToken during shutdown.
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // ------------------------------------------------------------
        // STEP 1: Open one monitoring session per machine.
        // ------------------------------------------------------------

        // Start each run in sequence.
        // The zero-based loop index selects a model offset, while the database uses equipment IDs 1
        // through 3.
        var machines = new List<Machine>();
        for (int i = 0; i < _options.MachineCount; i++)
        {
            int equipmentId = i + 1;      // Index 0 maps to Equipment.Id 1.
            // Wait for the API to create the session before storing its Guid beside a fresh sensor
            // model.
            // Every later sample for this machine reuses that Guid.
            Guid runId = await api.StartRunAsync(equipmentId, stoppingToken);  // The API returns a new Run.Id.
            machines.Add(new Machine(equipmentId, runId, new SensorModel(i, _options.FaultEvery)));
        }

        // Structured logging pairs the named placeholders with arguments in order.
        // This message describes settings, without generating any readings.
        logger.LogInformation(
            "Simulating {Count} machines every {IntervalMs} ms, a fault about every {FaultEvery} ticks",
            machines.Count, _options.IntervalMs, _options.FaultEvery
        );

        // ------------------------------------------------------------
        // STEP 2: Prepare a shared batch and a sampling timer.
        // ------------------------------------------------------------

        // One List<ReadingDto> collects every machine's samples. lastSend starts as the time
        // buffering began and later records the tick of the last attempt.
        var buffer = new List<ReadingDto>();
        var lastSend = DateTimeOffset.UtcNow;

        // Using disposes the timer when the method exits.
        // The loop awaits each tick before starting a new round.
        // Slow HTTP work can delay the next round.
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(_options.IntervalMs));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            // ------------------------------------------------------------
            // STEP 3: Generate one measurement per machine on this tick.
            // ------------------------------------------------------------

            // Capture a single timestamp for the entire round so samples from different machines line
            // up.
            var now = DateTimeOffset.UtcNow;

            foreach (var machine in machines)
            {
                // Each Machine has its own stateful model.
                // Next returns a new ReadingDto and Add appends it to the same buffer across ticks.
                var reading = machine.Model.Next(machine.RunId, now);

                buffer.Add(reading);          // Append one DTO without making an HTTP call.

                // Short-circuit OR stops evaluating when vibration is high.
                // The result chooses the log level only.
                // F1 and F2 format one or two decimal places without rounding the stored samples.
                bool alarm = Limits.Vibration.IsAlarm(reading.Vibration) ||
                             Limits.Temperature.IsAlarm(reading.Temperature);

                logger.Log(
                    alarm ? LogLevel.Warning : LogLevel.Information,  // The ternary chooses the log severity.
                    "Machine {EquipmentId} | RPM {Rpm:F1} | Torque {Torque:F1} | WOB {WeightOnBit:F1} | Vib {Vibration:F2} | Temp {Temperature:F1}",
                    machine.EquipmentId, reading.Rpm, reading.Torque, reading.WeightOnBit, reading.Vibration, reading.Temperature
                );
            }

            // ------------------------------------------------------------
            // STEP 4: Upload the accumulated batch when its interval expires.
            // ------------------------------------------------------------

            // Subtract the two UTC times to measure elapsed seconds.
            // With three machines and five one-second ticks, a typical send includes 15 records.
            if ((now - lastSend).TotalSeconds >= _apiOptions.BatchSeconds)
            {
                try
                {
                    // Await before clearing so the HTTP client can finish reading the list.
                    // Clear reuses the list for the next batch.
                    await api.SendReadingsAsync(buffer, stoppingToken);
                    logger.LogInformation("Sent {Count} readings to the API", buffer.Count);
                    buffer.Clear();               // Only reached after a successful response.
                }
                // A caught HTTP error leaves the samples in memory.
                // New samples join them before the next attempt.
                // A process restart loses this buffer.
                catch (HttpRequestException ex)
                {
                    logger.LogWarning(ex, "Could not send {Count} readings, will retry", buffer.Count);
                }

                // Both success and a caught error restart the batching interval.
                // The worker does not call the end-run endpoint here.
                lastSend = now;               // Record this attempt even after a caught HTTP failure.
            }
        }
    }
    // This nested record keeps related objects together.
    // Sealed prevents inheritance.
    // The Model reference stays the same while its internal counters change.
    private sealed record Machine(int EquipmentId, Guid RunId, SensorModel Model);
}
