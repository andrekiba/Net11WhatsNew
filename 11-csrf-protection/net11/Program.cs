using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.WebHost.UseUrls("http://127.0.0.1:0");
var app = builder.Build();

app.MapPost("/feedback", ([FromForm] string comment) => $"Thanks for: {comment}");

// Demo client: start the API on a free local port and call it in-process.
// The Sec-Fetch-Site and Origin headers stand in for what a browser sends.
await app.StartAsync();
var self = app.Urls.First();
using var client = new HttpClient { BaseAddress = new Uri(self) };
await PostAsync("Same-origin form", "same-origin", self);
await PostAsync("Cross-site form", "cross-site", "https://evil.example");
await PostAsync("Non-browser client", fetchSite: null, origin: null);
await app.StopAsync();

async Task PostAsync(string label, string? fetchSite, string? origin)
{
    var fields = new Dictionary<string, string> { ["comment"] = "Great talk" };
    using var request = new HttpRequestMessage(HttpMethod.Post, "/feedback") { Content = new FormUrlEncodedContent(fields) };
    if (fetchSite is not null)
    {
        request.Headers.Add("Sec-Fetch-Site", fetchSite);
    }

    if (origin is not null)
    {
        request.Headers.Add("Origin", origin);
    }

    var response = await client.SendAsync(request);
    Console.WriteLine($"{label} -> {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}".TrimEnd());
}
