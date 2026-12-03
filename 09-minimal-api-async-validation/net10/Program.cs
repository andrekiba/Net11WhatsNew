using System.ComponentModel.DataAnnotations;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Services.AddValidation();
builder.Services.AddSingleton<SpeakerRegistry>();
var app = builder.Build();

app.MapPost("/talks", async (TalkProposal proposal, SpeakerRegistry speakers, CancellationToken cancellationToken) =>
{
    if (!await speakers.IsRegisteredAsync(proposal.Speaker, cancellationToken))
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            [nameof(TalkProposal.Speaker)] = [$"Speaker '{proposal.Speaker}' is not registered."]
        });
    }

    return Results.Ok("Accepted");
});

// Demo client: start the API on a free local port and call it in-process.
await app.StartAsync();
using var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
await SubmitAsync(new("Runtime Async", "Ada"));
await SubmitAsync(new("Union types", "Nobody"));
await SubmitAsync(new("", "Nobody"));
await app.StopAsync();

async Task SubmitAsync(TalkProposal proposal)
{
    var response = await client.PostAsJsonAsync("/talks", proposal);
    var outcome = response.IsSuccessStatusCode
        ? await response.Content.ReadFromJsonAsync<string>()
        : string.Join(" | ", (await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>())!.Errors
            .Select(error => $"{error.Key}: {string.Join(", ", error.Value)}"));
    Console.WriteLine($"\"{proposal.Title}\" by {proposal.Speaker} -> {(int)response.StatusCode} {outcome}");
}

public record TalkProposal([Required] string Title, string Speaker);

public sealed class SpeakerRegistry
{
    private readonly HashSet<string> registered = ["Ada", "Grace"];

    public async Task<bool> IsRegisteredAsync(string? name, CancellationToken cancellationToken)
    {
        await Task.Delay(20, cancellationToken); // Simulates a database lookup.
        return name is not null && registered.Contains(name);
    }
}
