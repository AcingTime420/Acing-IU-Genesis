using System.Security.Claims;
using AcingIU.DeviceTrust.Api.Models;
using AcingIU.DeviceTrust.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcingIU.DeviceTrust.Api.Controllers;

[ApiController]
[Route("api/trust")]
[Produces("application/json")]
public sealed class TrustController : ControllerBase
{
    private readonly ITrustService _trust;

    public TrustController(ITrustService trust) => _trust = trust;

    [HttpPost("telemetry/submit")]
    [Authorize]
    [ProducesResponseType(typeof(TrustScoreResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemBody), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemBody), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SubmitTelemetry([FromBody] TelemetrySubmitRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return ProblemResult(400, "Validation failed", "Invalid telemetry payload.");

        if (!TryGetCallerUserId(out var callerId))
            return ProblemResult(401, "Unauthorized", "Invalid token subject.");

        var isPrivileged = User.IsInRole("Admin") || User.IsInRole("Operator");
        var result = await _trust.SubmitTelemetryAsync(
            request, callerId, isPrivileged, HttpContext.TraceIdentifier, ct);

        if (result.Outcome != DeviceAccessOutcome.Allowed || result.Device is null)
            return ProblemResult(404, "Not Found", "Device not registered.");

        return Ok(result.Device);
    }

    [HttpPost("devices/enroll")]
    [Authorize(Roles = "Admin,Operator")]
    [ProducesResponseType(typeof(TrustScoreResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemBody), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> EnrollDevice([FromBody] TelemetrySubmitRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return ProblemResult(400, "Validation failed", "Invalid enrollment payload.");

        if (!TryGetCallerUserId(out var callerId))
            return ProblemResult(401, "Unauthorized", "Invalid token subject.");

        var result = await _trust.EnrollDeviceAsync(
            request, callerId, isPrivileged: true, HttpContext.TraceIdentifier, ct);

        if (result.Outcome != DeviceAccessOutcome.Allowed || result.Device is null)
            return ProblemResult(404, "Not Found", "Device already registered or enrollment rejected.");

        return Ok(result.Device);
    }

    [HttpGet("devices/{hwId}")]
    [Authorize]
    [ProducesResponseType(typeof(TrustScoreResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemBody), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemBody), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDevice(string hwId, CancellationToken ct)
    {
        if (!TryGetCallerUserId(out var callerId))
            return ProblemResult(401, "Unauthorized", "Invalid token subject.");

        var isPrivileged = User.IsInRole("Admin") || User.IsInRole("Operator");

        var access = await _trust.GetDeviceForCallerAsync(
            hwId, callerId, isPrivileged, HttpContext.TraceIdentifier, ct);

        if (access.Outcome != DeviceAccessOutcome.Allowed || access.Device is null)
            return ProblemResult(404, "Not Found", "Device not registered.");

        return Ok(access.Device);
    }

    [HttpGet("devices")]
    [Authorize(Roles = "Admin,Operator")]
    [ProducesResponseType(typeof(IReadOnlyList<DeviceListItem>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListDevices(CancellationToken ct)
    {
        var list = await _trust.ListDevicesAsync(ct);
        return Ok(list);
    }

    private bool TryGetCallerUserId(out Guid userId)
    {
        userId = default;
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(sub, out userId);
    }

    private ObjectResult ProblemResult(int status, string title, string detail) =>
        StatusCode(status, new ProblemBody
        {
            Type = $"https://acing.iu/problems/{status}",
            Title = title,
            Status = status,
            Detail = detail,
            TraceId = HttpContext.TraceIdentifier
        });
}
