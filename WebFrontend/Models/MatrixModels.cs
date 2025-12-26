namespace WebFrontend.Models;

public class MatrixRequest
{
    public int[][] MatrixA { get; set; } = Array.Empty<int[]>();
    public int[][] MatrixB { get; set; } = Array.Empty<int[]>();
    public string Algorithm { get; set; } = "ParallelRow";
    public int Threads { get; set; } = 0;
    public int BlockSize { get; set; } = 32;
}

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

public class AlgorithmResult
{
    public string Algorithm { get; set; } = "";
    public double TimeMs { get; set; }
    public double Speedup { get; set; }
    public double Efficiency { get; set; }
    public int ThreadsUsed { get; set; }
    public bool IsValid { get; set; } = true;
}

public class CompareAllResponse
{
    public List<AlgorithmResult> Results { get; set; } = new();
    public int MatrixSize { get; set; }
    public int BlockSize { get; set; }
    public string BestAlgorithm { get; set; } = "";
    public double BestSpeedup { get; set; }
}

public class ValidationResponse
{
    public bool IsValid { get; set; }
    public string Message { get; set; } = "";
    public double SequentialTimeMs { get; set; }
    public double TestedTimeMs { get; set; }
}

public class AutoBenchmarkResponse
{
    public List<BenchmarkEntry> Benchmarks { get; set; } = new();
    public int Threads { get; set; }
    public int BlockSize { get; set; }
}

public class BenchmarkEntry
{
    public int Size { get; set; }
    public List<AlgorithmResult> Results { get; set; } = new();
}

public class GeneratedMatrices
{
    public int[][] MatrixA { get; set; } = Array.Empty<int[]>();
    public int[][] MatrixB { get; set; } = Array.Empty<int[]>();
}
