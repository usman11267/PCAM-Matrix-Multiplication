using System.Net.Http.Json;
using System.Text.Json;

namespace ClientApp;

class Program
{
    private static readonly HttpClient _client = new();
    private static readonly string _baseUrl = "http://localhost:5000";
    private static readonly JsonSerializerOptions _jsonOptions = new() 
    { 
        PropertyNameCaseInsensitive = true,
        WriteIndented = true 
    };

    static async Task Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        
        PrintHeader();

        while (true)
        {
            PrintMenu();
            var choice = Console.ReadLine()?.Trim();

            switch (choice)
            {
                case "1":
                    await RunSampleMultiplication();
                    break;
                case "2":
                    await RunCustomMultiplication();
                    break;
                case "3":
                    await RunBenchmarkTest();
                    break;
                case "4":
                    await CheckServerHealth();
                    break;
                case "5":
                    Console.WriteLine("\nGoodbye!");
                    return;
                default:
                    Console.WriteLine("\nInvalid option. Please try again.");
                    break;
            }
        }
    }

    static void PrintHeader()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("╔═══════════════════════════════════════════════════════════╗");
        Console.WriteLine("║       Matrix Distributed System - Client                  ║");
        Console.WriteLine("║       PCAM-based Parallel Matrix Multiplication           ║");
        Console.WriteLine("╚═══════════════════════════════════════════════════════════╝");
        Console.ResetColor();
        Console.WriteLine();
    }

    static void PrintMenu()
    {
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("┌─────────────────────────────────────┐");
        Console.WriteLine("│            Main Menu                │");
        Console.WriteLine("├─────────────────────────────────────┤");
        Console.WriteLine("│  1. Run Sample Multiplication       │");
        Console.WriteLine("│  2. Enter Custom Matrices           │");
        Console.WriteLine("│  3. Run Benchmark Test              │");
        Console.WriteLine("│  4. Check Server Health             │");
        Console.WriteLine("│  5. Exit                            │");
        Console.WriteLine("└─────────────────────────────────────┘");
        Console.ResetColor();
        Console.Write("Select option: ");
    }

    static async Task RunSampleMultiplication()
    {
        Console.WriteLine("\n--- Sample Matrix Multiplication ---\n");

        // Sample 3x3 matrices
        var matrixA = new int[][]
        {
            new[] { 1, 2, 3 },
            new[] { 4, 5, 6 },
            new[] { 7, 8, 9 }
        };

        var matrixB = new int[][]
        {
            new[] { 9, 8, 7 },
            new[] { 6, 5, 4 },
            new[] { 3, 2, 1 }
        };

        Console.WriteLine("Matrix A (3x3):");
        PrintMatrix(matrixA);

        Console.WriteLine("\nMatrix B (3x3):");
        PrintMatrix(matrixB);

        await SendMultiplicationRequest(matrixA, matrixB);
    }

    static async Task RunCustomMultiplication()
    {
        Console.WriteLine("\n--- Custom Matrix Multiplication ---\n");

        try
        {
            Console.Write("Enter rows for Matrix A: ");
            int rowsA = int.Parse(Console.ReadLine() ?? "2");

            Console.Write("Enter columns for Matrix A (= rows for Matrix B): ");
            int colsA = int.Parse(Console.ReadLine() ?? "2");

            Console.Write("Enter columns for Matrix B: ");
            int colsB = int.Parse(Console.ReadLine() ?? "2");

            Console.WriteLine($"\nMatrix A will be {rowsA}x{colsA}");
            Console.WriteLine($"Matrix B will be {colsA}x{colsB}");
            Console.WriteLine($"Result will be {rowsA}x{colsB}");

            Console.Write("\nGenerate random values? (y/n): ");
            bool random = Console.ReadLine()?.Trim().ToLower() == "y";

            int[][] matrixA, matrixB;

            if (random)
            {
                matrixA = GenerateRandomMatrix(rowsA, colsA);
                matrixB = GenerateRandomMatrix(colsA, colsB);
            }
            else
            {
                Console.WriteLine("\n--- Enter Matrix A values ---");
                matrixA = ReadMatrixFromConsole(rowsA, colsA);

                Console.WriteLine("\n--- Enter Matrix B values ---");
                matrixB = ReadMatrixFromConsole(colsA, colsB);
            }

            if (rowsA <= 10 && colsA <= 10 && colsB <= 10)
            {
                Console.WriteLine("\nMatrix A:");
                PrintMatrix(matrixA);
                Console.WriteLine("\nMatrix B:");
                PrintMatrix(matrixB);
            }
            else
            {
                Console.WriteLine($"\n(Matrices too large to display: A={rowsA}x{colsA}, B={colsA}x{colsB})");
            }

            await SendMultiplicationRequest(matrixA, matrixB);
        }
        catch (FormatException)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Invalid input. Please enter valid numbers.");
            Console.ResetColor();
        }
    }

    static async Task RunBenchmarkTest()
    {
        Console.WriteLine("\n--- Benchmark Test ---\n");
        Console.WriteLine("This will test different matrix sizes to show parallel speedup.\n");

        int[] sizes = { 50, 100, 200, 300, 500 };

        Console.WriteLine("┌────────┬──────────────┬────────────┬─────────┐");
        Console.WriteLine("│  Size  │ Sequential   │  Parallel  │ Speedup │");
        Console.WriteLine("├────────┼──────────────┼────────────┼─────────┤");

        foreach (var size in sizes)
        {
            var matrixA = GenerateRandomMatrix(size, size);
            var matrixB = GenerateRandomMatrix(size, size);

            var response = await SendMultiplicationRequestSilent(matrixA, matrixB);
            if (response != null)
            {
                Console.WriteLine($"│ {size,4}x{size,-3}│ {response.SequentialTimeMs,9:F2} ms │ {response.ParallelTimeMs,7:F2} ms │ {response.SpeedupFactor,6:F2}x │");
            }
            else
            {
                Console.WriteLine($"│ {size,4}x{size,-3}│     ERROR    │    ERROR   │   N/A   │");
            }
        }

        Console.WriteLine("└────────┴──────────────┴────────────┴─────────┘");
    }

    static async Task CheckServerHealth()
    {
        Console.WriteLine("\n--- Server Health Check ---\n");

        try
        {
            var response = await _client.GetAsync($"{_baseUrl}/api/matrix/health");
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var health = JsonSerializer.Deserialize<JsonElement>(content, _jsonOptions);

                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("✓ Server is healthy!");
                Console.ResetColor();
                Console.WriteLine($"  Status: {health.GetProperty("status").GetString()}");
                Console.WriteLine($"  Processors: {health.GetProperty("processors").GetInt32()}");
                Console.WriteLine($"  Timestamp: {health.GetProperty("timestamp").GetDateTime():yyyy-MM-dd HH:mm:ss}");
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"✗ Server returned: {response.StatusCode}");
                Console.ResetColor();
            }
        }
        catch (HttpRequestException)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("✗ Cannot connect to server!");
            Console.WriteLine($"  Make sure the server is running at {_baseUrl}");
            Console.ResetColor();
        }
    }

    static async Task SendMultiplicationRequest(int[][] matrixA, int[][] matrixB)
    {
        Console.WriteLine("\nSending matrices to server...");

        try
        {
            var request = new { MatrixA = matrixA, MatrixB = matrixB };
            var response = await _client.PostAsJsonAsync($"{_baseUrl}/api/matrix/multiply", request);

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<MatrixResponse>(content, _jsonOptions);

                if (result != null)
                {
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine("\n✓ Multiplication successful!");
                    Console.ResetColor();

                    if (result.Result.Length <= 10 && result.Result[0].Length <= 10)
                    {
                        Console.WriteLine("\nResult Matrix:");
                        PrintMatrix(result.Result);
                    }
                    else
                    {
                        Console.WriteLine($"\n(Result matrix too large to display: {result.Result.Length}x{result.Result[0].Length})");
                    }

                    Console.WriteLine();
                    Console.ForegroundColor = ConsoleColor.Cyan;
                    Console.WriteLine("┌─────────────────────────────────────────┐");
                    Console.WriteLine("│         Performance Metrics             │");
                    Console.WriteLine("├─────────────────────────────────────────┤");
                    Console.WriteLine($"│  Sequential Time: {result.SequentialTimeMs,15:F4} ms  │");
                    Console.WriteLine($"│  Parallel Time:   {result.ParallelTimeMs,15:F4} ms  │");
                    Console.WriteLine($"│  Speedup Factor:  {result.SpeedupFactor,15:F2}x   │");
                    Console.WriteLine($"│  Processors Used: {result.ProcessorsUsed,15}    │");
                    Console.WriteLine("└─────────────────────────────────────────┘");
                    Console.ResetColor();
                }
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n✗ Error: {error}");
                Console.ResetColor();
            }
        }
        catch (HttpRequestException)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"\n✗ Cannot connect to server at {_baseUrl}");
            Console.WriteLine("  Please ensure the server is running.");
            Console.ResetColor();
        }
    }

    static async Task<MatrixResponse?> SendMultiplicationRequestSilent(int[][] matrixA, int[][] matrixB)
    {
        try
        {
            var request = new { MatrixA = matrixA, MatrixB = matrixB };
            var response = await _client.PostAsJsonAsync($"{_baseUrl}/api/matrix/multiply", request);

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<MatrixResponse>(content, _jsonOptions);
            }
        }
        catch { }
        return null;
    }

    static void PrintMatrix(int[][] matrix)
    {
        int maxWidth = 0;
        foreach (var row in matrix)
            foreach (var val in row)
                maxWidth = Math.Max(maxWidth, val.ToString().Length);

        foreach (var row in matrix)
        {
            Console.Write("  [ ");
            Console.Write(string.Join(", ", row.Select(v => v.ToString().PadLeft(maxWidth))));
            Console.WriteLine(" ]");
        }
    }

    static int[][] GenerateRandomMatrix(int rows, int cols)
    {
        var random = new Random();
        var matrix = new int[rows][];
        for (int i = 0; i < rows; i++)
        {
            matrix[i] = new int[cols];
            for (int j = 0; j < cols; j++)
                matrix[i][j] = random.Next(1, 10);
        }
        return matrix;
    }

    static int[][] ReadMatrixFromConsole(int rows, int cols)
    {
        var matrix = new int[rows][];
        for (int i = 0; i < rows; i++)
        {
            matrix[i] = new int[cols];
            Console.Write($"Row {i + 1} ({cols} values, space-separated): ");
            var values = Console.ReadLine()?.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                         ?? Array.Empty<string>();

            for (int j = 0; j < cols; j++)
            {
                if (j < values.Length && int.TryParse(values[j], out int val))
                    matrix[i][j] = val;
                else
                    matrix[i][j] = 0;
            }
        }
        return matrix;
    }
}

// Response model matching server's MatrixResponse
public class MatrixResponse
{
    public int[][] Result { get; set; } = Array.Empty<int[]>();
    public double SequentialTimeMs { get; set; }
    public double ParallelTimeMs { get; set; }
    public double SpeedupFactor { get; set; }
    public int ProcessorsUsed { get; set; }
    public string Message { get; set; } = string.Empty;
}
