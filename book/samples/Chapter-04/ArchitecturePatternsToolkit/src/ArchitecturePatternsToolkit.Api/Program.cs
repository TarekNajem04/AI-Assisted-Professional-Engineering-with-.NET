// book/samples/Chapter-04/ArchitecturePatternsToolkit/src/ArchitecturePatternsToolkit.Api/Program.cs
using ArchitecturePatternsToolkit.Api.Errors;
using ArchitecturePatternsToolkit.Api.Features.Orders;
using ArchitecturePatternsToolkit.Infrastructure.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

// Fail at startup when the object graph or a lifetime is invalid — the exact
// failure mode Section 05 warns about when a container grows unchecked.
builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateOnBuild = true;
    options.ValidateScopes = true;
});

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddOrdersModule();
builder.Services.AddHealthChecks();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

app.UseExceptionHandler();

app.MapGet("/", () => Results.Ok(new
{
    name = "ArchitecturePatternsToolkit",
    chapter = "04",
    persistence = "InMemory (default)",
    endpoints = new[] { "GET /health", "GET /orders/{id}", "POST /orders" }
}));

app.MapOrdersModule();
app.MapHealthChecks("/health");

await app.Services.InitializeInfrastructureAsync(builder.Configuration);

app.Run();

// Exposed so the integration test project can host the real composition root.
public partial class Program;
