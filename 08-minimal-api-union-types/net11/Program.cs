using System.Text;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.WebHost.UseUrls("http://127.0.0.1:0");
var app = builder.Build();

app.MapPost("/bookings", (BookingRequest request) => request switch
{
    SeatRequest seat => $"Reserved seat {seat.Seat}",
    ZoneRequest zone => $"Waitlisted for {zone.Zone}",
});

// Demo client: start the API on a free local port and call it in-process.
await app.StartAsync();
using var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
foreach (var body in new[] { """{"seat":12}""", """{"zone":"Front"}""", """{"room":"A"}""" })
{
    var response = await client.PostAsync("/bookings", new StringContent(body, Encoding.UTF8, "application/json"));
    Console.WriteLine($"POST {body} -> {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}".TrimEnd());
}
await app.StopAsync();

[JsonUnion(TypeClassifier = typeof(JsonUnionTypeStructuralClassifier))]
public union BookingRequest(SeatRequest, ZoneRequest);
public sealed record SeatRequest(int Seat);
public sealed record ZoneRequest(string Zone);
