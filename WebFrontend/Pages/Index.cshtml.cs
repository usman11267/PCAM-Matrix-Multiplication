using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebFrontend.Models;
using WebFrontend.Services;

namespace WebFrontend.Pages;

public class IndexModel : PageModel
{
    private readonly MatrixApiService _apiService;
    private readonly ILogger<IndexModel> _logger;

    public IndexModel(MatrixApiService apiService, ILogger<IndexModel> logger)
    {
        _apiService = apiService;
        _logger = logger;
    }

    // Input Parameters
    [BindProperty]
    public int MatrixSize { get; set; } = 10;

    [BindProperty]
    public int BlockSize { get; set; } = 32;

    [BindProperty]
    public int NumThreads { get; set; } = 8;

    [BindProperty]
    public string Algorithm { get; set; } = "Sequential";

    [BindProperty]
    public bool UseCustomMatrix { get; set; } = false;

    [BindProperty]
    public string MatrixAInput { get; set; } = "";

    [BindProperty]
    public string MatrixBInput { get; set; } = "";

    // Results
    public int[][]? MatrixA { get; set; }
    public int[][]? MatrixB { get; set; }
    public MatrixResponse? Result { get; set; }
    public CompareAllResponse? CompareResult { get; set; }
    public ValidationResponse? ValidationResult { get; set; }
    public AutoBenchmarkResponse? AutoResult { get; set; }
    
    public string? ErrorMessage { get; set; }
    public string? SuccessMessage { get; set; }
    public bool ServerOnline { get; set; }
    public bool ShowResult { get; set; }
    public bool ShowCompareResult { get; set; }
    public bool ShowValidationResult { get; set; }
    public bool ShowAutoResult { get; set; }
    public byte[]? ExportData { get; set; }

    public async Task OnGetAsync()
    {
        ServerOnline = await _apiService.CheckHealthAsync();
        NumThreads = Environment.ProcessorCount;
    }

    private (int[][] A, int[][] B) GetMatrices()
    {
        if (UseCustomMatrix && !string.IsNullOrWhiteSpace(MatrixAInput))
        {
            var a = MatrixApiService.ParseMatrixFromString(MatrixAInput, MatrixSize, MatrixSize);
            var b = MatrixApiService.ParseMatrixFromString(MatrixBInput, MatrixSize, MatrixSize);
            return (a, b);
        }
        else
        {
            var a = MatrixApiService.GenerateRandomMatrix(MatrixSize, MatrixSize);
            var b = MatrixApiService.GenerateRandomMatrix(MatrixSize, MatrixSize);
            return (a, b);
        }
    }

    public async Task<IActionResult> OnPostRunSelectedAsync()
    {
        ServerOnline = await _apiService.CheckHealthAsync();
        
        if (!ServerOnline)
        {
            ErrorMessage = "Cannot connect to the server. Make sure ServerAPI is running on port 5000.";
            return Page();
        }

        try
        {
            (MatrixA, MatrixB) = GetMatrices();
            
            Result = await _apiService.MultiplyAsync(MatrixA, MatrixB, Algorithm, NumThreads, BlockSize);

            if (Result == null)
            {
                ErrorMessage = "Failed to get response from server.";
            }
            else
            {
                ShowResult = true;
                SuccessMessage = $"Execution completed in {Result.ExecutionTimeMs:F2} ms";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during multiplication");
            ErrorMessage = $"Error: {ex.Message}";
        }

        return Page();
    }

    public async Task<IActionResult> OnPostCompareAllAsync()
    {
        ServerOnline = await _apiService.CheckHealthAsync();
        
        if (!ServerOnline)
        {
            ErrorMessage = "Cannot connect to the server.";
            return Page();
        }

        try
        {
            (MatrixA, MatrixB) = GetMatrices();
            
            CompareResult = await _apiService.CompareAllAsync(MatrixA, MatrixB, NumThreads, BlockSize);

            if (CompareResult == null)
            {
                ErrorMessage = "Failed to compare algorithms.";
            }
            else
            {
                ShowCompareResult = true;
                SuccessMessage = $"Best algorithm: {CompareResult.BestAlgorithm} with {CompareResult.BestSpeedup:F2}x speedup";
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error: {ex.Message}";
        }

        return Page();
    }

    public async Task<IActionResult> OnPostValidateAsync()
    {
        ServerOnline = await _apiService.CheckHealthAsync();
        
        if (!ServerOnline)
        {
            ErrorMessage = "Cannot connect to the server.";
            return Page();
        }

        try
        {
            (MatrixA, MatrixB) = GetMatrices();
            
            ValidationResult = await _apiService.ValidateAsync(MatrixA, MatrixB, Algorithm, NumThreads, BlockSize);

            if (ValidationResult == null)
            {
                ErrorMessage = "Failed to validate.";
            }
            else
            {
                ShowValidationResult = true;
                SuccessMessage = ValidationResult.Message;
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error: {ex.Message}";
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAutoAsync()
    {
        ServerOnline = await _apiService.CheckHealthAsync();
        
        if (!ServerOnline)
        {
            ErrorMessage = "Cannot connect to the server.";
            return Page();
        }

        try
        {
            AutoResult = await _apiService.AutoBenchmarkAsync(NumThreads, BlockSize);

            if (AutoResult == null)
            {
                ErrorMessage = "Failed to run auto benchmark.";
            }
            else
            {
                ShowAutoResult = true;
                SuccessMessage = "Auto benchmark completed successfully!";
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error: {ex.Message}";
        }

        return Page();
    }

    public async Task<IActionResult> OnPostExportAsync()
    {
        ServerOnline = await _apiService.CheckHealthAsync();
        
        if (!ServerOnline)
        {
            ErrorMessage = "Cannot connect to the server.";
            return Page();
        }

        try
        {
            (MatrixA, MatrixB) = GetMatrices();
            
            var exportData = await _apiService.ExportAsync(MatrixA, MatrixB, NumThreads, BlockSize);

            if (exportData != null)
            {
                return File(exportData, "application/json", $"matrix_benchmark_{DateTime.Now:yyyyMMdd_HHmmss}.json");
            }
            else
            {
                ErrorMessage = "Failed to export data.";
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error: {ex.Message}";
        }

        return Page();
    }

    public async Task<IActionResult> OnPostExportCsvAsync()
    {
        ServerOnline = await _apiService.CheckHealthAsync();
        
        if (!ServerOnline)
        {
            ErrorMessage = "Cannot connect to the server.";
            return Page();
        }

        try
        {
            var csvData = await _apiService.ExportCsvAsync(NumThreads, BlockSize);

            if (csvData != null)
            {
                return File(csvData, "text/csv", $"matrix_benchmark_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
            }
            else
            {
                ErrorMessage = "Failed to export CSV data.";
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error: {ex.Message}";
        }

        return Page();
    }
}
