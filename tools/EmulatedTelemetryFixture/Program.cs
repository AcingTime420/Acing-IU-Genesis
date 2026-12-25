using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

// Research-only fixture client for emulated Guardian signals.
// All scores produced by the Android/hardware side are software-emulated only.
// Does not perform device enrollment; unknown devices return 404 (fail-closed).
//
// Token is read from the DEVICE_TRUST_JWT environment variable (never pass on the command line).
// Prefer loopback. Non-loopback HTTP is rejected.
// Usage:
//   export DEVICE_TRUST_JWT=...
//   dotnet run -- http://127.0.0.1:5000 EMULATED-FIXTURE-001

var baseUrl = args.Length > 0 ? args[0] : "http://127.0.0.1:5000";
var hwId = args.Length > 1 ? args[1] : "EMULATED-FIXTURE-001";

var jwt = Environment.GetEnvironmentVariable("DEVICE_TRUST_JWT")
    ?? throw new InvalidOperationException("Set DEVICE_TRUST_JWT environment variable (do not pass the token on the command line).");

var uri = new Uri(baseUrl);
if (uri.Scheme != "https" && !IsLoopback(uri))
    throw new InvalidOperationException("Non-loopback endpoints must use HTTPS.");

using var client = new HttpClient { BaseAddress = uri };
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

Console.WriteLine($"Submitting emulated telemetry for {hwId} to {uri}...");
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

static bool IsLoopback(Uri uri) =>
    uri.Host is "127.0.0.1" or "localhost" or "::1";
