namespace RigPulse.Simulator; 
using RigPulse.Core;
using RigPulse.Core.Simulation;
using Microsoft.Extensions.Options; //for IOptions

// ILogger<Worker> = a printer for worker
// IOptions<SimulatorOptions> = a box with the settings
// ": BackgroundService" = a thing that runs in the background
public class Worker(ILogger<Worker> logger, IOptions<SimulatorOptions> options) : BackgroundService
{
    // private = only Worker can use it
    // readonly = can't be replaced later
    // _options: "_" is a habit meaning "belongs to the whole class"
    // .Value = open the box
    private readonly SimulatorOptions _options = options.Value;

    // protected = used by this class and its family (subclasses)
    // override = my version of the job
    // async = it can wait
    // Task = work in progress
    // stoppingToken = the "stop" signal
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Range(0, 3) = numbers 0, 1, 2 -> from 0 and counting 3 numbers
        var machines = Enumerable.Range(0, _options.MachineCount)
            // Select = turn each number "i" into a machine
            .Select(i => new Machine(   // new = create one
                EquipmentId: i + 1,     // 1, 2, 3 instead of 0, 1, 2
                RunId: Guid.NewGuid(),  //random unique ID
                Model: new SensorModel(i, _options.FaultEvery)  // its number maker
            )).ToList();    //Do it now, keep the list
        
        // print a start message. { } words are blanks, filled in order
        logger.LogInformation(
            "Simulating {Count} machines every {IntervalMs} ms, a fault about every {FaultEvery} ticks",
            machines.Count, _options.IntervalMs, _options.FaultEvery
        );

        // an alarm clock
        // TimeSpan = a length of time
        // using = clean it up at the end
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(_options.IntervalMs));

        // while = repeat
        // await = wait until the clock rings
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            var now = DateTimeOffset.UtcNow;    // date and time now

            foreach (var machine in machines)   // once per machine
            {
                // Next = your method: "give me your new numbers"
                var reading = machine.Model.Next(machine.RunId, now);

                // Is vibration or temperature outside the limits? If so, it's an alarm.
                bool alarm = Limits.Vibration.IsAlarm(reading.Vibration) || 
                Limits.Temperature.IsAlarm(reading.Temperature);

                logger.Log( //Pring oen line
                    // yes ? this : else this
                    alarm ? LogLevel.Warning : LogLevel.Information, 
                    "Machine {EquipmentId} | RPM {Rpm:F1} | Torque {Torque:F1} | WOB {WeightOnBit:F1} | Vib {Vibration:F2} | Temp {Temperature:F1}",
                    machine.EquipmentId, reading.Rpm, reading.Torque, reading.WeightOnBit,reading.Vibration, reading.Temperature
                );
            }
        }
    }
        // record = a class just for data
        // sealed = nothing can be built on top of it
        private sealed record Machine(int EquipmentId, Guid RunId, SensorModel Model);
}

