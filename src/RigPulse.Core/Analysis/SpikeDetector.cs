using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Transforms.TimeSeries;

namespace RigPulse.Core.Analysis;

public static class SpikeDetector
{
    // What we give to ML.NET: one row = one number
    // (ML.NET wants a float, a smaller nymber type than double)
    public class Input
    {
        public float Value { get; set; }
    }

    // What ML.NET gives back for each row: 3 numbers in an array
    // [0] = spike flag (1 = spike, 0 = normal)
    // [1] = score (how strange)
    // [3] = p-value (chance this is only normal noise: small = strange)
    public class Output
    {
        [VectorType(3)]       // "this array always has exactly 3 numbers
        public double[] Prediction { get; set; } = [];
    }

    // The one public door: numbers in, spikes out
    // confidence 99 = "only flag values that have less than 1% chance of being normal noise"
    // historyLength = how many of the latest numbers ML.NET remembers as "normal"
    public static List<SpikePoint> Detect(
        IReadOnlyList<double> values,
        double confidence = 99,
        int historyLength = 30
    )
    {
        // too few numbers to know what "normal" looks like: nothing to report
        if (values.Count < historyLength)
        {
            return [];
        }

        // MLContext = the ML.NET toolbox
        // seed: 0 = same random choices every time
        var ml = new MLContext(seed: 0);

        // put our numbers in a table that ML.NET understands
        // Select turns each double into an Input row
        // IDataView: ML.NET own kind of table. We load our list into one, run the job and read the answe back
        IDataView data = ml.Data.LoadFromEnumerable(
            values.Select(v => new Input { Value = (float)v })
        );

        //describe the job: "look at the column Value, write the answer in the column Prediction"
        var pipeline = ml.Transforms.DetectIidSpike(
            outputColumnName: nameof(Output.Prediction),
            inputColumnName: nameof(Input.Value),
            confidence: confidence,
            pvalueHistoryLength: historyLength
        );

        // Fit = prepare the job. Transform = run it over our numbers
        IDataView transformed = pipeline.Fit(data).Transform(data);

        // turn the result table back into normal C# list of Output
        var predictions = ml.Data
            .CreateEnumerable<Output>(transformed, reuseRowObject: false)
            .ToList();

        // keep only the position where the flag is 1
        var spikes = new List<SpikePoint>();
        for (int i = 0; i < predictions.Count; i++)
        {
            double[] p = predictions[i].Prediction;
            if(p[0] == 1)
            {
                spikes.Add(new SpikePoint(i, values[i], p[1]));     // position, value, score
            }
        }

        return spikes;
    }
}