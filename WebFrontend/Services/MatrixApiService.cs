using System.Net.Http.Json;
using System.Text.Json;
using WebFrontend.Models;

namespace WebFrontend.Services;

public class MatrixApiService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<MatrixApiService> _logger;
    private static readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

    public MatrixApiService(HttpClient httpClient, ILogger<MatrixApiService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<MatrixResponse?> MultiplyAsync(int[][] matrixA, int[][] matrixB, 
        string algorithm = "ParallelRow", int threads = 0, int blockSize = 32)
    {
        try
        {
            var request = new
            {
                MatrixA = matrixA,
                MatrixB = matrixB,
                Algorithm = algorithm,
                Threads = threads,
                BlockSize = blockSize
            };

            var response = await _httpClient.PostAsJsonAsync("api/matrix/multiply", request);
            
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<MatrixResponse>(_jsonOptions);
            }
            
            _logger.LogWarning("API returned {StatusCode}", response.StatusCode);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling Matrix API");
            return null;
        }
    }

    public async Task<CompareAllResponse?> CompareAllAsync(int[][] matrixA, int[][] matrixB, 
        int threads = 0, int blockSize = 32)
    {
        try
        {
            var request = new
            {
                MatrixA = matrixA,
                MatrixB = matrixB,
                Threads = threads,
                BlockSize = blockSize
            };

            var response = await _httpClient.PostAsJsonAsync("api/matrix/compare", request);
            
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<CompareAllResponse>(_jsonOptions);
            }
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error comparing algorithms");
            return null;
        }
    }

    public async Task<ValidationResponse?> ValidateAsync(int[][] matrixA, int[][] matrixB, 
        string algorithm = "ParallelRow", int threads = 0, int blockSize = 32)
    {
        try
        {
            var request = new
            {
                MatrixA = matrixA,
                MatrixB = matrixB,
                Algorithm = algorithm,
                Threads = threads,
                BlockSize = blockSize
            };

            var response = await _httpClient.PostAsJsonAsync("api/matrix/validate", request);
            
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<ValidationResponse>(_jsonOptions);
            }
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating");
            return null;
        }
    }

    public async Task<AutoBenchmarkResponse?> AutoBenchmarkAsync(int threads = 0, int blockSize = 32)
    {
        try
        {
            var request = new
            {
                MatrixA = new int[][] { new[] { 1 } },
                MatrixB = new int[][] { new[] { 1 } },
                Threads = threads,
                BlockSize = blockSize
            };

            var response = await _httpClient.PostAsJsonAsync("api/matrix/auto", request);
            
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<AutoBenchmarkResponse>(content, _jsonOptions);
            }
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error running auto benchmark");
            return null;
        }
    }

    public async Task<byte[]?> ExportAsync(int[][] matrixA, int[][] matrixB, int threads = 0, int blockSize = 32)
    {
        try
        {
            var request = new
            {
                MatrixA = matrixA,
                MatrixB = matrixB,
                Threads = threads,
                BlockSize = blockSize
            };

            var response = await _httpClient.PostAsJsonAsync("api/matrix/export", request);
            
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadAsByteArrayAsync();
            }
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting");
            return null;
        }
    }

    public async Task<byte[]?> ExportCsvAsync(int threads = 0, int blockSize = 32)
    {
        try
        {
            var request = new
            {
                MatrixA = new int[][] { new[] { 1 } },
                MatrixB = new int[][] { new[] { 1 } },
                Threads = threads,
                BlockSize = blockSize
            };

            var response = await _httpClient.PostAsJsonAsync("api/matrix/export-csv", request);
            
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadAsByteArrayAsync();
            }
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting CSV");
            return null;
        }
    }

    public async Task<bool> CheckHealthAsync()
    {
        try
        {
            var response = await _httpClient.GetAsync("api/matrix/health");
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public static int[][] GenerateRandomMatrix(int rows, int cols, int minVal = 1, int maxVal = 10)
    {
        var random = new Random();
        var matrix = new int[rows][];
        for (int i = 0; i < rows; i++)
        {
            matrix[i] = new int[cols];
            for (int j = 0; j < cols; j++)
                matrix[i][j] = random.Next(minVal, maxVal);
        }
        return matrix;
    }

    public static int[][] ParseMatrixFromString(string data, int rows, int cols)
    {
        var matrix = new int[rows][];
        var lines = data.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        
        for (int i = 0; i < rows; i++)
        {
            matrix[i] = new int[cols];
            if (i < lines.Length)
            {
                var values = lines[i].Split(new[] { ' ', ',', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                for (int j = 0; j < cols && j < values.Length; j++)
                {
                    if (int.TryParse(values[j], out int val))
                        matrix[i][j] = val;
                }
            }
        }
        return matrix;
    }
}
