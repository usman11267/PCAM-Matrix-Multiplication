namespace ServerAPI.Models;

/// <summary>
/// Request model containing two matrices for multiplication.
/// </summary>
public class MatrixRequest
{
    public int[][] MatrixA { get; set; } = Array.Empty<int[]>();
    public int[][] MatrixB { get; set; } = Array.Empty<int[]>();
    public string Algorithm { get; set; } = "ParallelRow"; // Sequential, ParallelRow, ParallelBlock, ParallelTiled
    public int Threads { get; set; } = 0; // 0 = use all available
    public int BlockSize { get; set; } = 32;
}

/// <summary>
/// Request for generating random matrices.
/// </summary>
public class GenerateMatrixRequest
{
    public int Size { get; set; } = 100;
    public int MinValue { get; set; } = 1;
    public int MaxValue { get; set; } = 10;
}
