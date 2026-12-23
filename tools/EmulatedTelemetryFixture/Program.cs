using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

// Research-only fixture client for emulated Guardian signals.
// All scores produced by the Android/hardware side are software-emulated only.
// Does not perform device enrollment; unknown devices return 404 (fail-closed).
// Usage: dotnet run -- <baseUrl> <jwt> <hwId>

var baseUrl = args.Length > 0 ? args[0] : "http://localhost:5000";
var jwt = args.Length > 1 ? args[1] : throw new ArgumentException("JWT required");
var hwId = args.Length > 2 ? args[2] : "EMULATED-FIXTURE-001";

using var client = new HttpClient { BaseAddress = new Uri(baseUrl) };
client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwt);

var payload = new
{
    hwIdentifier = hwId,
    socModel = "Emulated-SoC",
    selinuxStatus = "Enforcing",
    bootloaderLocked = true,
    partitionsUnmodified = true,
    knoxWarrantyFuseIntact = true,
    isRooted = false
};

var json = JsonSerializer.Serialize(payload);
var content = new StringContent(json, Encoding.UTF8, "application/json");

Console.WriteLine($"Submitting emulated telemetry for {hwId}...");
var response = await client.PostAsync("/api/trust/telemetry/submit", content);

Console.WriteLine($"Status: {(int)response.StatusCode} {response.StatusCode}");
var body = await response.Content.ReadAsStringAsync();
Console.WriteLine(body);

if (response.IsSuccessStatusCode)
{
    Console.WriteLine("\nFetching device (ownership-checked)...");
    var get = await client.GetAsync($"/api/trust/devices/{hwId}");
    Console.WriteLine($"GET Status: {(int)get.StatusCode}");
    Console.WriteLine(await get.Content.ReadAsStringAsync());
}
else
{
    Console.WriteLine("Note: 404 is expected for unknown/unenrolled hardware (fail-closed).");
}
