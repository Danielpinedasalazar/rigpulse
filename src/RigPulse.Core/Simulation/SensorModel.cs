using RigPulse.Core.Dtos;

namespace RigPulse.Core.Simulation;

public class SensorModel
{
    private const double OffsetFraction = 0.05; // how different each machine is from the others
    private const double DriftFraction = 0.05;  // how much the numbers drift up and down over time
    private const double NoiseFraction = 0.05;  // how much it jumps each second
    private const int DriftPeriodTicks = 600;   // one slow wave = 600 seconds
    private const double SpikeMultiplier = 3.0; // shaking becomes 3 times bigger
    private const double RampPerTick = 1.2;     // degrees added each second
    private const int RampTicks = 30;           // heating lasts 30 seconds


    private readonly Random _random;            // random number maker
    private readonly int _faultEvery;           // how rarely it breaks
    private readonly double _machineOffset;     // -1, 0, or 1

    // the machine's memoty: these change over the time
    private long _tick;                         // seconds passed. long = big whole number
    private FaultKind _fault = FaultKind.None;  // current breakdown
    private int _faultTick;                     // counts up during a fault
    private int _faultTicksLeft;                // counts down until it ends

    // constructor: runs one, when you write "new SensorModel(...)"
    // Random? = may be empty
    // = null means you don't have to give one
    public SensorModel(int machineIndex, int faultEvery, Random? random = null)
    {
        _faultEvery = faultEvery;                  
        _random = random ?? Random.Shared;          // ?? == if empty, use the right side
        _machineOffset = (machineIndex % 3) - 1;    // % = remainder of dividing
    }

    public FaultKind CurrentFault => _fault;        // others can look, not change

    // start a breakdown
    // void = gives nothing back
    public void StartFault(FaultKind kind)
    {
        _fault = kind;
        _faultTick = 0;
        _faultTicksLeft = kind switch                           // switch = pick by case
        {
            FaultKind.VibrationSpike => _random.Next(5, 11),    // 5 to 10 seconds
            FaultKind.TemperatureRamp => RampTicks,             // 30 seconds
            _ => 0                                              // None or unknown
        };
    }

    // make one reading. Gives back a ReadingDto object with the values for this second
    public ReadingDto Next(Guid runId, DateTimeOffset timestamp)
    {
        _tick++;                    // ++ = add 1
        MaybeStartRandomFault();    // maybe breakdown

        double vibration = NormalValue(Limits.Vibration);       // healthy values
        double temperature = NormalValue(Limits.Temperature);

        if (_fault == FaultKind.VibrationSpike) // if it's shaking
        {
            vibration *= SpikeMultiplier;       // make it shake more
        }
        else if (_fault == FaultKind.TemperatureRamp)   // othwewise, if heating
        {
            temperature += RampPerTick * (_faultTick + 1);     // += add to itself
        }

        AdvanceFault();     // one second less of fault

        return new ReadingDto(
            runId,
            timestamp,
            Rpm: NormalValue(Limits.Rpm),
            Torque: NormalValue(Limits.Torque),
            WeightOnBit: NormalValue(Limits.WeightOnBit),
            Vibration: vibration,
            Temperature: temperature
        );
    }

    // a healty number for one kind of sensor
    private double NormalValue(MetricLimit limit)
    {
        double middle = (limit.NormalMin + limit.NormalMax) / 2;    // center
        double width = limit.NormalMax - limit.NormalMin;           // how wide the range is

        // Math.Sin = a smooth wave between -1 and 1
        double drift = Math.Sin(2 * Math.PI * _tick / DriftPeriodTicks);

        // NextDouble = 0 to 1, this retursn -1 to 1
        double noise = _random.NextDouble() * 2 - 1;

        // center plus a little movement
        return middle + width * (OffsetFraction * _machineOffset
                                + DriftFraction * drift
                                + NoiseFraction * noise);
    }

    private void MaybeStartRandomFault()
    {
        // already broken, or breaking is turned off? leave
        if (_fault != FaultKind.None || _faultEvery <= 0)
        {
            return;
        }

        // Next(200) gives 0 to 199. Only 0 breaks the machine
        if (_random.Next(_faultEvery) != 0)
        {
            return;
        }

        // coin flip: which breakdown
        var kind = _random.Next(2) == 0 ? FaultKind.VibrationSpike : 
        FaultKind.TemperatureRamp;

        StartFault(kind);
    }

    private void AdvanceFault()
    {
        if (_fault == FaultKind.None)   // nothing broken
        {
            return;
        }

        _faultTick++;           // one more second broken
        _faultTicksLeft--;      // -- = substract 1

        if (_faultTicksLeft <= 0)    // time is over
        {
            _fault = FaultKind.None;    // healthy again
        }
    }
}