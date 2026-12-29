namespace RigPulse.Analyzer;

// The Analyzer section controls two different windows.
// IntervalSeconds schedules passes in real time.
// WindowSize limits how many recent rows each pass reads per active run.
public class AnalyzerOptions
{
    public const string SectionName = "Analyzer";    // Configuration section used by Bind.
    public int IntervalSeconds { get; set; } = 60;   // Time between scheduled scans.
    public int WindowSize { get; set; } = 300;       // Maximum readings per active run.
    public double Confidence { get; set; } = 99;     // Sensitivity passed to DetectIidSpike.
    public bool Once { get; set; } = false;          // True for a one-shot scan.
}
