using Microsoft.AspNetCore.Mvc;
using ServerAPI.Models;
using ServerAPI.Services;
using System.Text.Json;

namespace ServerAPI.Controllers;

/// <summary>
/// API Controller for distributed matrix multiplication.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class MatrixController : ControllerBase
{
    private readonly ILogger<MatrixController> _logger;

    public MatrixController(ILogger<MatrixController> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Multiplies two matrices using the specified algorithm.
    /// POST api/matrix/multiply
    /// </summary>
    [HttpPost("multiply")]
    public IActionResult Multiply([FromBody] MatrixRequest request)
    {
        _logger.LogInformation("Received matrix multiplication request with algorithm: {Algorithm}", request.Algorithm);

        if (!MatrixMultiplier.ValidateDimensions(request.MatrixA, request.MatrixB, out string error))
        {
            _logger.LogWarning("Validation failed: {Error}", error);
            return BadRequest(new { error });
        }

        try
        {
            // Parse algorithm
            if (!Enum.TryParse<MatrixMultiplier.Algorithm>(request.Algorithm, true, out var algorithm))
            {
                algorithm = MatrixMultiplier.Algorithm.ParallelRow;
            }

            int threads = request.Threads > 0 ? request.Threads : Environment.ProcessorCount;

            // Execute selected algorithm
            var (result, timeMs) = MatrixMultiplier.ExecuteAlgorithm(
                request.MatrixA, request.MatrixB, algorithm, threads, request.BlockSize);

            // Get sequential time for comparison
            var (_, seqTime) = MatrixMultiplier.ExecuteAlgorithm(
                request.MatrixA, request.MatrixB, MatrixMultiplier.Algorithm.Sequential, 1, request.BlockSize);

            double speedup = seqTime / timeMs;
            double efficiency = speedup / threads;

            var response = new MatrixResponse
            {
                Result = result,
                ExecutionTimeMs = Math.Round(timeMs, 4),
                SequentialTimeMs = Math.Round(seqTime, 4),
                ParallelTimeMs = Math.Round(timeMs, 4),
                SpeedupFactor = Math.Round(speedup, 2),
                Efficiency = Math.Round(efficiency, 4),
                ProcessorsUsed = threads,
                Algorithm = request.Algorithm,
                IsValid = true,
                Message = $"Matrix multiplication completed using {request.Algorithm} with {threads} threads."
            };

            _logger.LogInformation(
                "Multiplication completed: {Rows}x{Cols}, Time: {Time}ms, Speedup: {Speedup}x",
                result.Length, result[0].Length, timeMs, speedup);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during matrix multiplication");
            return StatusCode(500, new { error = "An error occurred during matrix multiplication.", details = ex.Message });
        }
    }

    /// <summary>
    /// Compare all algorithms.
    /// POST api/matrix/compare
    /// </summary>
    [HttpPost("compare")]
    public IActionResult CompareAll([FromBody] MatrixRequest request)
    {
        if (!MatrixMultiplier.ValidateDimensions(request.MatrixA, request.MatrixB, out string error))
        {
            return BadRequest(new { error });
        }

        try
        {
            int threads = request.Threads > 0 ? request.Threads : Environment.ProcessorCount;
            var results = MatrixMultiplier.CompareAllAlgorithms(
                request.MatrixA, request.MatrixB, threads, request.BlockSize);

            var best = results.OrderByDescending(r => r.Speedup).First();

            var response = new CompareAllResponse
            {
                Results = results,
                MatrixSize = request.MatrixA.Length,
                BlockSize = request.BlockSize,
                BestAlgorithm = best.Algorithm,
                BestSpeedup = best.Speedup
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during comparison");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Validate multiplication result.
    /// POST api/matrix/validate
    /// </summary>
    [HttpPost("validate")]
    public IActionResult Validate([FromBody] MatrixRequest request)
    {
        if (!MatrixMultiplier.ValidateDimensions(request.MatrixA, request.MatrixB, out string error))
        {
            return BadRequest(new { error });
        }

        try
        {
            if (!Enum.TryParse<MatrixMultiplier.Algorithm>(request.Algorithm, true, out var algorithm))
            {
                algorithm = MatrixMultiplier.Algorithm.ParallelRow;
            }

            int threads = request.Threads > 0 ? request.Threads : Environment.ProcessorCount;

            // Execute algorithm
            var (result, timeMs) = MatrixMultiplier.ExecuteAlgorithm(
                request.MatrixA, request.MatrixB, algorithm, threads, request.BlockSize);

            // Validate against sequential
            var (seqResult, seqTime) = MatrixMultiplier.ExecuteAlgorithm(
                request.MatrixA, request.MatrixB, MatrixMultiplier.Algorithm.Sequential, 1, request.BlockSize);

            bool isValid = MatrixMultiplier.ValidateResult(request.MatrixA, request.MatrixB, result);

            return Ok(new ValidationResponse
            {
                IsValid = isValid,
                Message = isValid ? "Result is valid and matches sequential computation." : "Result does NOT match sequential computation!",
                SequentialTimeMs = Math.Round(seqTime, 4),
                TestedTimeMs = Math.Round(timeMs, 4)
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Generate random matrices.
    /// POST api/matrix/generate
    /// </summary>
    [HttpPost("generate")]
    public IActionResult Generate([FromBody] GenerateMatrixRequest request)
    {
        try
        {
            var random = new Random();
            var matrixA = new int[request.Size][];
            var matrixB = new int[request.Size][];

            for (int i = 0; i < request.Size; i++)
            {
                matrixA[i] = new int[request.Size];
                matrixB[i] = new int[request.Size];
                for (int j = 0; j < request.Size; j++)
                {
                    matrixA[i][j] = random.Next(request.MinValue, request.MaxValue + 1);
                    matrixB[i][j] = random.Next(request.MinValue, request.MaxValue + 1);
                }
            }

            return Ok(new { MatrixA = matrixA, MatrixB = matrixB });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Export results as JSON.
    /// POST api/matrix/export
    /// </summary>
    [HttpPost("export")]
    public IActionResult Export([FromBody] MatrixRequest request)
    {
        if (!MatrixMultiplier.ValidateDimensions(request.MatrixA, request.MatrixB, out string error))
        {
            return BadRequest(new { error });
        }

        try
        {
            int threads = request.Threads > 0 ? request.Threads : Environment.ProcessorCount;
            var results = MatrixMultiplier.CompareAllAlgorithms(
                request.MatrixA, request.MatrixB, threads, request.BlockSize);

            var exportData = new ExportData
            {
                Timestamp = DateTime.UtcNow,
                MatrixSize = request.MatrixA.Length,
                BlockSize = request.BlockSize,
                Threads = threads,
                Results = results
            };

            var json = JsonSerializer.Serialize(exportData, new JsonSerializerOptions { WriteIndented = true });
            var bytes = System.Text.Encoding.UTF8.GetBytes(json);

            return File(bytes, "application/json", $"matrix_benchmark_{DateTime.Now:yyyyMMdd_HHmmss}.json");
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Export results as CSV (for plotting in Python/Excel).
    /// POST api/matrix/export-csv
    /// </summary>
    [HttpPost("export-csv")]
    public IActionResult ExportCsv([FromBody] MatrixRequest request)
    {
        try
        {
            int threads = request.Threads > 0 ? request.Threads : Environment.ProcessorCount;
            int[] sizes = { 50, 100, 150, 200, 300, 400, 500 };
            
            var csv = new System.Text.StringBuilder();
            csv.AppendLine("MatrixSize,Algorithm,TimeMs,Speedup,Efficiency,Threads,BlockSize");

            foreach (var size in sizes)
            {
                var random = new Random(42);
                var matrixA = new int[size][];
                var matrixB = new int[size][];

                for (int i = 0; i < size; i++)
                {
                    matrixA[i] = new int[size];
                    matrixB[i] = new int[size];
                    for (int j = 0; j < size; j++)
                    {
                        matrixA[i][j] = random.Next(1, 10);
                        matrixB[i][j] = random.Next(1, 10);
                    }
                }

                var results = MatrixMultiplier.CompareAllAlgorithms(matrixA, matrixB, threads, request.BlockSize);
                
                foreach (var result in results)
                {
                    csv.AppendLine($"{size},{result.Algorithm},{result.TimeMs:F4},{result.Speedup:F4},{result.Efficiency:F4},{result.ThreadsUsed},{request.BlockSize}");
                }
            }

            var bytes = System.Text.Encoding.UTF8.GetBytes(csv.ToString());
            return File(bytes, "text/csv", $"matrix_benchmark_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Scalability test - vary thread count.
    /// POST api/matrix/scalability
    /// </summary>
    [HttpPost("scalability")]
    public IActionResult ScalabilityTest([FromBody] MatrixRequest request)
    {
        try
        {
            int maxThreads = Environment.ProcessorCount;
            int[] threadCounts = { 1, 2, 4, Math.Min(8, maxThreads), maxThreads };
            int size = request.MatrixA?.Length > 0 ? request.MatrixA.Length : 200;

            var random = new Random(42);
            var matrixA = new int[size][];
            var matrixB = new int[size][];

            for (int i = 0; i < size; i++)
            {
                matrixA[i] = new int[size];
                matrixB[i] = new int[size];
                for (int j = 0; j < size; j++)
                {
                    matrixA[i][j] = random.Next(1, 10);
                    matrixB[i][j] = random.Next(1, 10);
                }
            }

            var results = new List<object>();
            
            // Get sequential baseline
            var (_, seqTime) = MatrixMultiplier.ExecuteAlgorithm(
                matrixA, matrixB, MatrixMultiplier.Algorithm.Sequential, 1, request.BlockSize);

            foreach (var threadCount in threadCounts.Distinct())
            {
                var (_, parallelTime) = MatrixMultiplier.ExecuteAlgorithm(
                    matrixA, matrixB, MatrixMultiplier.Algorithm.ParallelRow, threadCount, request.BlockSize);
                
                double speedup = seqTime / parallelTime;
                double efficiency = speedup / threadCount;

                results.Add(new
                {
                    Threads = threadCount,
                    TimeMs = Math.Round(parallelTime, 4),
                    Speedup = Math.Round(speedup, 2),
                    Efficiency = Math.Round(efficiency, 4),
                    IdealSpeedup = threadCount
                });
            }

            return Ok(new
            {
                MatrixSize = size,
                SequentialTimeMs = Math.Round(seqTime, 4),
                Results = results
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Auto benchmark with increasing sizes.
    /// POST api/matrix/auto
    /// </summary>
    [HttpPost("auto")]
    public IActionResult AutoBenchmark([FromBody] MatrixRequest request)
    {
        try
        {
            int threads = request.Threads > 0 ? request.Threads : Environment.ProcessorCount;
            int[] sizes = { 50, 100, 150, 200, 300 };
            var allResults = new List<object>();

            foreach (var size in sizes)
            {
                // Generate matrices
                var random = new Random(42); // Fixed seed for reproducibility
                var matrixA = new int[size][];
                var matrixB = new int[size][];

                for (int i = 0; i < size; i++)
                {
                    matrixA[i] = new int[size];
                    matrixB[i] = new int[size];
                    for (int j = 0; j < size; j++)
                    {
                        matrixA[i][j] = random.Next(1, 10);
                        matrixB[i][j] = random.Next(1, 10);
                    }
                }

                var results = MatrixMultiplier.CompareAllAlgorithms(matrixA, matrixB, threads, request.BlockSize);
                allResults.Add(new
                {
                    Size = size,
                    Results = results
                });
            }

            return Ok(new { Benchmarks = allResults, Threads = threads, BlockSize = request.BlockSize });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Health check endpoint.
    /// GET api/matrix/health
    /// </summary>
    [HttpGet("health")]
    public IActionResult Health()
    {
        return Ok(new
        {
            status = "healthy",
            processors = Environment.ProcessorCount,
            timestamp = DateTime.UtcNow,
            algorithms = new[] { "Sequential", "ParallelRow", "ParallelBlock", "ParallelTiled" }
        });
    }
}
