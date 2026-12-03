using System.ComponentModel.DataAnnotations;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Services.AddValidation();
builder.Services.AddSingleton<SpeakerRegistry>();
var app = builder.Build();

app.MapPost("/talks", (TalkProposal proposal) => Results.Ok("Accepted"));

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

public record TalkProposal([Required] string Title, [RegisteredSpeaker] string Speaker);

public sealed class RegisteredSpeakerAttribute : AsyncValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext context)
        => throw new InvalidOperationException("This attribute only supports async validation.");

    protected override async Task<ValidationResult?> IsValidAsync(
        object? value, ValidationContext context, CancellationToken cancellationToken)
    {
        var speakers = context.GetRequiredService<SpeakerRegistry>();
        return await speakers.IsRegisteredAsync(value as string, cancellationToken)
            ? ValidationResult.Success
            : new ValidationResult($"Speaker '{value}' is not registered.");
    }
}

public sealed class SpeakerRegistry
{
    private readonly HashSet<string> registered = ["Ada", "Grace"];

    public async Task<bool> IsRegisteredAsync(string? name, CancellationToken cancellationToken)
    {
        await Task.Delay(20, cancellationToken); // Simulates a database lookup.
        return name is not null && registered.Contains(name);
    }
}
