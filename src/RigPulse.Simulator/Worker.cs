namespace RigPulse.Simulator; 
using RigPulse.Core;
using RigPulse.Core.Simulation;
using Microsoft.Extensions.Options; //for IOptions
using RigPulse.Core.Dtos;

// ILogger<Worker> = a printer for worker
// IOptions<SimulatorOptions> = a box with the settings
// ": BackgroundService" = a thing that runs in the background
public class Worker(ILogger<Worker> logger, IOptions<SimulatorOptions> options,
                    IOptions<ApiOptions> apiOptions, RigPulseApiClient api) : BackgroundService
{
    // private = only Worker can use it
    // readonly = can't be replaced later
    // _options: "_" is a habit meaning "belongs to the whole class"
    // .Value = open the box
    private readonly SimulatorOptions _options = options.Value;

    private readonly ApiOptions _apiOptions = apiOptions.Value;

    // protected = used by this class and its family (subclasses)
    // override = my version of the job
    // async = it can wait
    // Task = work in progress
    // stoppingToken = the "stop" signal
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Ask the API to start one run per machine and keep the Id it gives us.
        // A plain for loop, because "await" does not work inside a .Select lambda.
        var machines = new List<Machine>();
        for (int i = 0; i < _options.MachineCount; i++)
        {
            int equipmentId = i + 1;                                            // 1, 2, 3
            Guid runId = await api.StartRunAsync(equipmentId, stoppingToken);   // POST /api/runs
            machines.Add(new Machine(equipmentId, runId, new SensorModel(i, _options.FaultEvery)));
        }

        logger.LogInformation(
            "Simulating {Count} machines every {IntervalMs} ms, a fault about every {FaultEvery} ticks",
            machines.Count, _options.IntervalMs, _options.FaultEvery
        );

        // the waiting room: readings stay here until the next batch goes out
        var buffer = new List<ReadingDto>();
        var lastSend = DateTimeOffset.UtcNow;   // when we last sent a batch

        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(_options.IntervalMs));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            var now = DateTimeOffset.UtcNow;

            foreach (var machine in machines)
            {
                var reading = machine.Model.Next(machine.RunId, now);

                buffer.Add(reading);    // put it in the waiting room

                bool alarm = Limits.Vibration.IsAlarm(reading.Vibration) ||
                             Limits.Temperature.IsAlarm(reading.Temperature);

                logger.Log(
                    alarm ? LogLevel.Warning : LogLevel.Information,
                    "Machine {EquipmentId} | RPM {Rpm:F1} | Torque {Torque:F1} | WOB {WeightOnBit:F1} | Vib {Vibration:F2} | Temp {Temperature:F1}",
                    machine.EquipmentId, reading.Rpm, reading.Torque, reading.WeightOnBit, reading.Vibration, reading.Temperature
                );
            }

            // has enough time passed since the last batch?
            if ((now - lastSend).TotalSeconds >= _apiOptions.BatchSeconds)
            {
                try
                {
                    await api.SendReadingsAsync(buffer, stoppingToken);     // POST /api/readings
                    logger.LogInformation("Sent {Count} readings to the API", buffer.Count);
                    buffer.Clear();     // sent: empty the waiting room
                }
                catch (HttpRequestException ex)
                {
                    // API down or it answered an error: keep the buffer and try again next time
                    logger.LogWarning(ex, "Could not send {Count} readings, will retry", buffer.Count);
                }

                lastSend = now;
            }
        }
    }
        // record = a class just for data
        // sealed = nothing can be built on top of it
        private sealed record Machine(int EquipmentId, Guid RunId, SensorModel Model);
}

