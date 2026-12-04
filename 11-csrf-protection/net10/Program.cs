using System.Net;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Services.AddAntiforgery();
var app = builder.Build();
app.UseAntiforgery();

// The page that renders the form must also issue a token for its hidden field.
app.MapGet("/feedback/form", (IAntiforgery antiforgery, HttpContext context)
    => antiforgery.GetAndStoreTokens(context).RequestToken!);
app.MapPost("/feedback", ([FromForm] string comment) => $"Thanks for: {comment}");

// Demo client: start the API on a free local port and call it in-process.
// The Sec-Fetch-Site and Origin headers stand in for what a browser sends.
await app.StartAsync();
var self = app.Urls.First();
using var client = new HttpClient(new HttpClientHandler { CookieContainer = new CookieContainer() })
{
    BaseAddress = new Uri(self)
};
var token = await client.GetStringAsync("/feedback/form");
await PostAsync("Same-origin form", "same-origin", self, token);
await PostAsync("Cross-site form", "cross-site", "https://evil.example", token: null);
await PostAsync("Non-browser client", fetchSite: null, origin: null, token: null);
await app.StopAsync();

async Task PostAsync(string label, string? fetchSite, string? origin, string? token)
{
    var fields = new Dictionary<string, string> { ["comment"] = "Great talk" };
    if (token is not null)
    {
        fields["__RequestVerificationToken"] = token;
    }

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
