using RigPulse.Core.Dtos;                  // Request and response shapes shared between projects.

namespace RigPulse.Core.Simulation;

// One instance remembers one machine's simulated behavior between calls.
// Next produces one sample per call.
// All durations below count calls, so changing IntervalMs changes the real time a fault
// lasts.
public class SensorModel
{
    // ------------------------------------------------------------
    // STEP 1: Configure the simulated baseline and fault durations.
    // ------------------------------------------------------------

    // A const is fixed at compile time.
    // Each fraction scales the width of the normal range.
    // Offset varies by machine, drift varies smoothly and noise varies randomly.
    private const double OffsetFraction = 0.05;   // Fraction of the range used for machine differences.
    private const double DriftFraction = 0.05;    // Strength of the slow oscillation.
    private const double NoiseFraction = 0.05;    // Strength of the random variation.
    // Each call to Next advances the model by one tick, even if the real interval changes.
    private const int DriftPeriodTicks = 600;     // 600 calls to Next complete one sine wave.
    private const double SpikeMultiplier = 3.0;   // Multiply normal vibration by three.
    private const double RampPerTick = 1.2;       // Add 1.2 more units per ramp tick.
    private const int RampTicks = 30;             // End the ramp after 30 samples.

    // ------------------------------------------------------------
    // STEP 2: Remember the state of this individual machine.
    // ------------------------------------------------------------

    // Readonly fields keep the same generator, probability setting and offset for the lifetime
    // of this instance.
    // Calling the generator still advances its internal state.
    private readonly Random _random;
    private readonly int _faultEvery;
    private readonly double _machineOffset;

    // These mutable fields start at zero or None.
    // _tick tracks all calls, while _faultTick and _faultTicksLeft track progress within the
    // current fault.
    private long _tick;                          // Lifetime sample counter.
    private FaultKind _fault = FaultKind.None;   // Current state of this machine.
    private int _faultTick;                      // Completed ticks in this fault.
    private int _faultTicksLeft;                 // Ticks remaining before recovery.

    // ------------------------------------------------------------
    // STEP 3: Initialize a model for one machine index.
    // ------------------------------------------------------------

    // The constructor runs once per machine.
    // Tests can inject a seeded Random.
    // If the optional argument is null, ?? chooses the shared generator.
    public SensorModel(int machineIndex, int faultEvery, Random? random = null)
    {
        _faultEvery = faultEvery;
        _random = random ?? Random.Shared;
        // % gives the remainder.
        // Machine indexes 0, 1, 2 become offsets -1, 0, +1 before scaling.
        _machineOffset = (machineIndex % 3) - 1;
    }

    // This getter exposes the current state without letting the caller assign the field
    // directly.
    public FaultKind CurrentFault => _fault;

    // ------------------------------------------------------------
    // STEP 4: Choose the duration of a new fault.
    // ------------------------------------------------------------

    // Starting a fault replaces the current state and resets elapsed ticks.
    // The switch expression returns a duration.
    // Next(5, 11) excludes 11, and _ matches any remaining case.
    public void StartFault(FaultKind kind)
    {
        _fault = kind;
        _faultTick = 0;               // Restart the elapsed fault counter.
        _faultTicksLeft = kind switch
        {
            FaultKind.VibrationSpike => _random.Next(5, 11),   // Draw a duration from 5 through 10 ticks.
            FaultKind.TemperatureRamp => RampTicks,            // Use the fixed ramp length.
            _ => 0                                             // Fallback when neither fault matches.
        };
    }

    // ------------------------------------------------------------
    // STEP 5: Generate the next measurement.
    // ------------------------------------------------------------

    // The worker supplies the session key and UTC instant.
    // Increment the clock and choose a possible fault before generating this tick's values.
    public ReadingDto Next(Guid runId, DateTimeOffset timestamp)
    {
        _tick++;                      // ++ adds one to the previous value.
        MaybeStartRandomFault();

        // Start with a fresh baseline every tick.
        // Only these two sensors have fault behavior.
        double vibration = NormalValue(Limits.Vibration);
        double temperature = NormalValue(Limits.Temperature);

        if (_fault == FaultKind.VibrationSpike)
        {
            // The compound assignment multiplies the current value by 3.
            // For example, 1.3 becomes 3.9.
            vibration *= SpikeMultiplier;
        }
        else if (_fault == FaultKind.TemperatureRamp)
        {
            // On tick one add 1.2, on tick two add 2.4 and on tick thirty add 36.
            // Each addition uses that tick's fresh baseline.
            temperature += RampPerTick * (_faultTick + 1);
        }

        // Update the state for the NEXT call.
        // Even if the fault ends here, this sample keeps its already computed values.
        AdvanceFault();

        // Named constructor arguments pair each sensor with its value.
        // The remaining three sensors use their normal ranges throughout the fault.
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

    // ------------------------------------------------------------
    // STEP 6: Calculate the baseline for a given sensor.
    // ------------------------------------------------------------

    private double NormalValue(MetricLimit limit)
    {
        // For vibration, midpoint = (0.5 + 2.0) / 2 = 1.25 and width = 1.5.
        // The following terms shift that midpoint by fractions of 1.5.
        double middle = (limit.NormalMin + limit.NormalMax) / 2;
        double width = limit.NormalMax - limit.NormalMin;

        // One turn of a sine wave spans 2π radians.
        // NextDouble draws from [0, 1), so multiplying by two and subtracting one produces noise in
        // [-1, 1).
        double drift = Math.Sin(2 * Math.PI * _tick / DriftPeriodTicks);  // Sin returns a value from -1 to 1.

        double noise = _random.NextDouble() * 2 - 1;  // Rescale the random draw around zero.

        return middle + width * (OffsetFraction * _machineOffset
                                + DriftFraction * drift
                                + NoiseFraction * noise);
    }

    // ------------------------------------------------------------
    // STEP 7: Decide whether to start a random fault.
    // ------------------------------------------------------------

    private void MaybeStartRandomFault()
    {
        // Either condition (||) stops the method.
        // This prevents overlapping random faults and lets tests disable random starts with zero.
        if (_fault != FaultKind.None || _faultEvery <= 0)
        {
            return;
        }

        // Exactly one possible draw starts a fault.
        // With 200 choices that is 1/200 per eligible tick, with no fixed schedule.
        if (_random.Next(_faultEvery) != 0)
        {
            return;
        }

        // The conditional operator chooses the first kind for a zero draw and the second for a one.
        var kind = _random.Next(2) == 0 ? FaultKind.VibrationSpike :
        FaultKind.TemperatureRamp;

        StartFault(kind);
    }

    // ------------------------------------------------------------
    // STEP 8: Update the counters for the next sample.
    // ------------------------------------------------------------

    // A healthy tick leaves both counters alone.
    // Otherwise ++ adds one elapsed tick and -- subtracts one remaining tick.
    // Reaching zero restores normal operation.
    private void AdvanceFault()
    {
        if (_fault == FaultKind.None)
        {
            return;
        }

        _faultTick++;
        _faultTicksLeft--;            // -- subtracts one remaining tick.

        if (_faultTicksLeft <= 0)
        {
            _fault = FaultKind.None;
        }
    }
}
