using Microsoft.ML;                         // MLContext and IDataView for the detection pipeline.
using Microsoft.ML.Data;                    // VectorType describes a prediction column.
using Microsoft.ML.Transforms.TimeSeries;   // Types for statistical time-series detection.

namespace RigPulse.Core.Analysis;

// Look for unusual positions in one ordered series.
// This method has no run IDs, timestamps or alarm limits.
// The analyzer connects results back to readings by index.
public static class SpikeDetector
{
    // ------------------------------------------------------------
    // STEP 1: Describe the input row and prediction vector.
    // ------------------------------------------------------------

    // ML.NET expects one single-precision number per row.
    // A float uses less precision than the double held by Reading.
    public class Input
    {
        public float Value { get; set; }
    }

    // VectorType describes the expected three-element column.
    // [] initializes the property to an empty array until ML.NET supplies a row.
    public class Output
    {
        [VectorType(3)]
        public double[] Prediction { get; set; } = [];
    }

    // ------------------------------------------------------------
    // STEP 2: Check whether the series contains enough observations.
    // ------------------------------------------------------------

    // The optional parameters default to confidence 99 and 30 observations for p-value history.
    // Confidence controls sensitivity.
    // It does not tell us the probability of a machine failure.
    public static List<SpikePoint> Detect(
        IReadOnlyList<double> values,   // Measurements for one sensor in time order.
        double confidence = 99,         // Detector confidence setting.
        int historyLength = 30          // Number of observations used for p-value history.
    )
    {
        // RigPulse skips short series completely.
        // Exactly 30 points pass this guard at the default setting.
        if (values.Count < historyLength)
        {
            return [];
        }

        // ------------------------------------------------------------
        // STEP 3: Convert the series into an ML.NET data view.
        // ------------------------------------------------------------

        // Create a fresh ML.NET context with a fixed seed for this call.
        // No detector state is carried from the previous analyzer pass.
        var ml = new MLContext(seed: 0);

        // Select creates one Input per value in the original order.
        // The explicit (float) conversion may round.
        // IDataView exposes the sequence as a table ML.NET can read.
        IDataView data = ml.Data.LoadFromEnumerable(
            // v represents one double. Each Input stores a single float after the explicit cast.
            values.Select(v => new Input { Value = (float)v })
        );

        // ------------------------------------------------------------
        // STEP 4: Specify the detection settings.
        // ------------------------------------------------------------

        // IID means independent and identically distributed.
        // The detector compares values against recent history under that assumption. nameof supplies
        // column names from C# properties, so renaming them also changes these strings.
        var pipeline = ml.Transforms.DetectIidSpike(
            outputColumnName: nameof(Output.Prediction),   // Name of the result column.
            inputColumnName: nameof(Input.Value),          // Input.Value supplies the float.
            confidence: confidence,                        // Pass the caller’s confidence setting.
            pvalueHistoryLength: historyLength             // Use the caller’s history length.
        );

        // ------------------------------------------------------------
        // STEP 5: Apply the transformer and read each prediction.
        // ------------------------------------------------------------

        // Fit prepares the transformer.
        // Transform describes a view with predictions.
        // Enumerating it below actually reads the rows.
        IDataView transformed = pipeline.Fit(data).Transform(data);

        // Materialize a List<Output>.
        // With reuseRowObject false, each list entry retains its own prediction instead of sharing a
        // mutable row.
        var predictions = ml.Data
            .CreateEnumerable<Output>(transformed, reuseRowObject: false)
            .ToList();

        // ------------------------------------------------------------
        // STEP 6: Keep only the flagged positions.
        // ------------------------------------------------------------

        var spikes = new List<SpikePoint>();
        // Prediction i corresponds to input i.
        // The three slots are [0] spike flag, [1] raw score and [2] p-value.
        // Only the flag decides which positions survive.
        for (int i = 0; i < predictions.Count; i++)
        {
            double[] p = predictions[i].Prediction;   // p belongs to the sample at index i.
            if(p[0] == 1)                             // 1 marks a spike. The raw score is stored separately.
            {
                // Keep the original double and the raw score.
                // The analyzer uses Index to recover Reading.Id and compares Value against the alarm
                // threshold.
                spikes.Add(new SpikePoint(i, values[i], p[1]));
            }
        }

        return spikes;
    }
}
