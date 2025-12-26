using ServerAPI.Services;

namespace ServerAPI.Models;

/// <summary>
/// Response model containing the result matrix and performance metrics.
/// </summary>
public class MatrixResponse
{
    public int[][] Result { get; set; } = Array.Empty<int[]>();
    public double ExecutionTimeMs { get; set; }
    public double SequentialTimeMs { get; set; }
    public double ParallelTimeMs { get; set; }
    public double SpeedupFactor { get; set; }
    public double Efficiency { get; set; }
    public int ProcessorsUsed { get; set; }
    public string Algorithm { get; set; } = "";
    public bool IsValid { get; set; } = true;
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Response for comparing all algorithms.
/// </summary>
public class CompareAllResponse
{
    public List<AlgorithmResult> Results { get; set; } = new();
    public int MatrixSize { get; set; }
    public int BlockSize { get; set; }
    public string BestAlgorithm { get; set; } = "";
    public double BestSpeedup { get; set; }
}

/// <summary>
/// Response for validation.
/// </summary>
public class ValidationResponse
{
    public bool IsValid { get; set; }
    public string Message { get; set; } = "";
    public double SequentialTimeMs { get; set; }
    public double TestedTimeMs { get; set; }
}

/// <summary>
/// Export data model.
/// </summary>
public class ExportData
{
    public DateTime Timestamp { get; set; }
    public int MatrixSize { get; set; }
    public int BlockSize { get; set; }
    public int Threads { get; set; }
    public List<AlgorithmResult> Results { get; set; } = new();
}
