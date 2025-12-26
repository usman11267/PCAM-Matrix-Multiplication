var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() 
    { 
        Title = "Matrix Distributed System API", 
        Version = "v1",
        Description = "Parallel Matrix Multiplication using PCAM methodology"
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

Console.WriteLine("╔═══════════════════════════════════════════════════════════╗");
Console.WriteLine("║     Matrix Distributed System - Server                    ║");
Console.WriteLine("║     PCAM-based Parallel Matrix Multiplication             ║");
Console.WriteLine("╠═══════════════════════════════════════════════════════════╣");
Console.WriteLine($"║  Processors available: {Environment.ProcessorCount,-35} ║");
Console.WriteLine("║  Endpoints:                                               ║");
Console.WriteLine("║    POST /api/matrix/multiply      - With benchmarking     ║");
Console.WriteLine("║    POST /api/matrix/multiply-fast - Fast mode             ║");
Console.WriteLine("║    GET  /api/matrix/health        - Health check          ║");
Console.WriteLine("║                                                           ║");
Console.WriteLine("║  Swagger UI: http://localhost:5000/swagger                ║");
Console.WriteLine("╚═══════════════════════════════════════════════════════════╝");

app.Run();
