using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Services.AddControllers();
var app = builder.Build();

// Stands in for authentication, CORS or tenant middleware: it marks every response it sees.
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Pipeline"] = "middleware";
    await next();
});

app.MapGet("/sessions", () => "Runtime Async, Union types");
app.MapGet("/health", () => "Healthy").ShortCircuit();
app.MapControllers(); // No per-controller switch: RobotsController goes through the whole pipeline.

// Demo client: start the API on a free local port and call it in-process.
await app.StartAsync();
using var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
foreach (var path in new[] { "/sessions", "/health", "/robots.txt" })
{
    var response = await client.GetAsync(path);
    var body = (await response.Content.ReadAsStringAsync()).ReplaceLineEndings(" ");
    var pipeline = response.Headers.Contains("X-Pipeline") ? "middleware ran" : "middleware skipped";
    Console.WriteLine($"GET {path} -> {(int)response.StatusCode} {body} ({pipeline})");
}
await app.StopAsync();

[ApiController]
[Route("robots.txt")]
public class RobotsController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Content("User-agent: *\nDisallow:", "text/plain");
}
