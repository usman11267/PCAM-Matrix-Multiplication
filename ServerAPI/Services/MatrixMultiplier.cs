using System.Diagnostics;

namespace ServerAPI.Services;

/// <summary>
/// Matrix multiplication service implementing PCAM methodology:
/// - Partitioning: Rows of Matrix A are partitioned among workers
/// - Communication: Results are aggregated back into result matrix C
/// - Agglomeration: Multiple rows assigned per task to reduce overhead
/// - Mapping: .NET Parallel.For maps tasks to CPU cores automatically
/// </summary>
public static class MatrixMultiplier
{
    public enum Algorithm
    {
        Sequential,
        ParallelRow,
        ParallelBlock,
        ParallelTiled
    }

    /// <summary>
    /// Validates that matrix dimensions are compatible for multiplication.
    /// Matrix A (m×n) × Matrix B (n×p) = Matrix C (m×p)
    /// </summary>
    public static bool ValidateDimensions(int[][] matrixA, int[][] matrixB, out string errorMessage)
    {
        errorMessage = string.Empty;

        if (matrixA == null || matrixA.Length == 0)
        {
            errorMessage = "Matrix A is null or empty.";
            return false;
        }

        if (matrixB == null || matrixB.Length == 0)
        {
            errorMessage = "Matrix B is null or empty.";
            return false;
        }

        int colsA = matrixA[0].Length;
        int rowsB = matrixB.Length;

        if (colsA != rowsB)
        {
            errorMessage = $"Matrix dimensions incompatible: A has {colsA} columns but B has {rowsB} rows. " +
                          "For A×B, columns of A must equal rows of B.";
            return false;
        }

        return true;
    }

    /// <summary>
    /// Validates multiplication result by comparing with sequential algorithm.
    /// </summary>
    public static bool ValidateResult(int[][] A, int[][] B, int[][] result)
    {
        var expected = MultiplySequential(A, B);
        
        if (result.Length != expected.Length) return false;
        
        for (int i = 0; i < result.Length; i++)
        {
            if (result[i].Length != expected[i].Length) return false;
            for (int j = 0; j < result[i].Length; j++)
            {
                if (result[i][j] != expected[i][j]) return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Sequential matrix multiplication (for comparison/benchmarking).
    /// </summary>
    public static int[][] MultiplySequential(int[][] A, int[][] B)
    {
        int rowsA = A.Length;
        int colsB = B[0].Length;
        int common = B.Length;

        int[][] C = new int[rowsA][];
        for (int i = 0; i < rowsA; i++)
            C[i] = new int[colsB];

        for (int i = 0; i < rowsA; i++)
        {
            for (int j = 0; j < colsB; j++)
            {
                int sum = 0;
                for (int k = 0; k < common; k++)
                    sum += A[i][k] * B[k][j];

                C[i][j] = sum;
            }
        }

        return C;
    }

    /// <summary>
    /// Parallel matrix multiplication using row-based partitioning (PCAM).
    /// </summary>
    public static int[][] MultiplyParallel(int[][] A, int[][] B, int? maxDegreeOfParallelism = null)
    {
        int rowsA = A.Length;
        int colsB = B[0].Length;
        int common = B.Length;

        int[][] C = new int[rowsA][];
        for (int i = 0; i < rowsA; i++)
            C[i] = new int[colsB];

        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism = maxDegreeOfParallelism ?? Environment.ProcessorCount
        };

        Parallel.For(0, rowsA, options, i =>
        {
            for (int j = 0; j < colsB; j++)
            {
                int sum = 0;
                for (int k = 0; k < common; k++)
                    sum += A[i][k] * B[k][j];

                C[i][j] = sum;
            }
        });

        return C;
    }

    /// <summary>
    /// Block-based parallel matrix multiplication for better cache utilization.
    /// Divides matrices into blocks and processes them in parallel.
    /// </summary>
    public static int[][] MultiplyParallelBlock(int[][] A, int[][] B, int blockSize = 32, int? maxDegreeOfParallelism = null)
    {
        int rowsA = A.Length;
        int colsB = B[0].Length;
        int common = B.Length;

        int[][] C = new int[rowsA][];
        for (int i = 0; i < rowsA; i++)
            C[i] = new int[colsB];

        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism = maxDegreeOfParallelism ?? Environment.ProcessorCount
        };

        // Process blocks in parallel
        int numBlocksI = (rowsA + blockSize - 1) / blockSize;
        int numBlocksJ = (colsB + blockSize - 1) / blockSize;

        Parallel.For(0, numBlocksI * numBlocksJ, options, blockIdx =>
        {
            int bi = blockIdx / numBlocksJ;
            int bj = blockIdx % numBlocksJ;

            int iStart = bi * blockSize;
            int iEnd = Math.Min(iStart + blockSize, rowsA);
            int jStart = bj * blockSize;
            int jEnd = Math.Min(jStart + blockSize, colsB);

            for (int kBlock = 0; kBlock < common; kBlock += blockSize)
            {
                int kEnd = Math.Min(kBlock + blockSize, common);

                for (int i = iStart; i < iEnd; i++)
                {
                    for (int j = jStart; j < jEnd; j++)
                    {
                        int sum = 0;
                        for (int k = kBlock; k < kEnd; k++)
                        {
                            sum += A[i][k] * B[k][j];
                        }
                        C[i][j] += sum;
                    }
                }
            }
        });

        return C;
    }

    /// <summary>
    /// Tiled parallel matrix multiplication with improved cache locality.
    /// </summary>
    public static int[][] MultiplyParallelTiled(int[][] A, int[][] B, int tileSize = 64, int? maxDegreeOfParallelism = null)
    {
        int rowsA = A.Length;
        int colsB = B[0].Length;
        int common = B.Length;

        int[][] C = new int[rowsA][];
        for (int i = 0; i < rowsA; i++)
            C[i] = new int[colsB];

        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism = maxDegreeOfParallelism ?? Environment.ProcessorCount
        };

        // Parallel over row tiles
        Parallel.For(0, (rowsA + tileSize - 1) / tileSize, options, ti =>
        {
            int iStart = ti * tileSize;
            int iEnd = Math.Min(iStart + tileSize, rowsA);

            for (int tj = 0; tj < colsB; tj += tileSize)
            {
                int jEnd = Math.Min(tj + tileSize, colsB);

                for (int tk = 0; tk < common; tk += tileSize)
                {
                    int kEnd = Math.Min(tk + tileSize, common);

                    for (int i = iStart; i < iEnd; i++)
                    {
                        for (int j = tj; j < jEnd; j++)
                        {
                            int sum = 0;
                            for (int k = tk; k < kEnd; k++)
                            {
                                sum += A[i][k] * B[k][j];
                            }
                            C[i][j] += sum;
                        }
                    }
                }
            }
        });

        return C;
    }

    /// <summary>
    /// Execute multiplication with specified algorithm.
    /// </summary>
    public static (int[][] Result, double TimeMs) ExecuteAlgorithm(
        int[][] A, int[][] B, Algorithm algorithm, int threads = 0, int blockSize = 32)
    {
        int numThreads = threads > 0 ? threads : Environment.ProcessorCount;
        var stopwatch = Stopwatch.StartNew();
        int[][] result;

        switch (algorithm)
        {
            case Algorithm.Sequential:
                result = MultiplySequential(A, B);
                break;
            case Algorithm.ParallelRow:
                result = MultiplyParallel(A, B, numThreads);
                break;
            case Algorithm.ParallelBlock:
                result = MultiplyParallelBlock(A, B, blockSize, numThreads);
                break;
            case Algorithm.ParallelTiled:
                result = MultiplyParallelTiled(A, B, blockSize, numThreads);
                break;
            default:
                result = MultiplySequential(A, B);
                break;
        }

        stopwatch.Stop();
        return (result, stopwatch.Elapsed.TotalMilliseconds);
    }

    /// <summary>
    /// Compare all algorithms and return their performance.
    /// </summary>
    public static List<AlgorithmResult> CompareAllAlgorithms(int[][] A, int[][] B, int threads = 0, int blockSize = 32)
    {
        var results = new List<AlgorithmResult>();
        int numThreads = threads > 0 ? threads : Environment.ProcessorCount;

        // Run sequential first to get baseline
        var (seqResult, seqTime) = ExecuteAlgorithm(A, B, Algorithm.Sequential, 1, blockSize);
        results.Add(new AlgorithmResult
        {
            Algorithm = "Sequential",
            TimeMs = seqTime,
            Speedup = 1.0,
            Efficiency = 1.0,
            ThreadsUsed = 1
        });

        // Run parallel algorithms
        var algorithms = new[] { Algorithm.ParallelRow, Algorithm.ParallelBlock, Algorithm.ParallelTiled };
        var names = new[] { "Parallel (Row)", "Parallel (Block)", "Parallel (Tiled)" };

        for (int i = 0; i < algorithms.Length; i++)
        {
            var (result, time) = ExecuteAlgorithm(A, B, algorithms[i], numThreads, blockSize);
            double speedup = seqTime / time;
            double efficiency = speedup / numThreads;

            results.Add(new AlgorithmResult
            {
                Algorithm = names[i],
                TimeMs = time,
                Speedup = Math.Round(speedup, 2),
                Efficiency = Math.Round(efficiency, 4),
                ThreadsUsed = numThreads,
                IsValid = ValidateResult(A, B, result)
            });
        }

        return results;
    }

    /// <summary>
    /// Performs both sequential and parallel multiplication with timing comparison.
    /// </summary>
    public static (int[][] Result, double SequentialMs, double ParallelMs, int ProcessorsUsed) 
        MultiplyWithBenchmark(int[][] A, int[][] B, int threads = 0, int blockSize = 32)
    {
        var stopwatch = new Stopwatch();
        int processorsUsed = threads > 0 ? threads : Environment.ProcessorCount;

        // Sequential timing
        stopwatch.Start();
        _ = MultiplySequential(A, B);
        stopwatch.Stop();
        double sequentialMs = stopwatch.Elapsed.TotalMilliseconds;

        // Parallel timing
        stopwatch.Restart();
        var result = MultiplyParallel(A, B, processorsUsed);
        stopwatch.Stop();
        double parallelMs = stopwatch.Elapsed.TotalMilliseconds;

        return (result, sequentialMs, parallelMs, processorsUsed);
    }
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
