namespace RigPulse.Analyzer;

public class AnalyzerOptions
{
    public const string SectionName = "Analyzer";

    // how often the analyzer looks at the data, in seconds (loop mode)
    public int IntervalSeconds { get; set; } = 60;

    // how many of the latest readings of each run we give to ML.NET
    public int WindowSize { get; set; } = 300;

    // how sure ML.NET must be before it calls something a spike
    public double Confidence { get; set; } = 99;

    // true = do one pass and exit (for each cloud job). False = loop forever
    public bool Once { get; set; } = false;
}