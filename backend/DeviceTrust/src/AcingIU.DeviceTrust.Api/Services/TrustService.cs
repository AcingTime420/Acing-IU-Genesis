using AcingIU.DeviceTrust.Api.Data;
using AcingIU.DeviceTrust.Api.Models;

namespace AcingIU.DeviceTrust.Api.Services;

public interface ITrustService
{
    Task<TelemetrySubmitResult> SubmitTelemetryAsync(
        TelemetrySubmitRequest req,
        Guid callerUserId,
        bool isPrivileged,
        string? traceId,
        CancellationToken ct = default);

    Task<DeviceAccessResult> GetDeviceForCallerAsync(
        string hwId,
        Guid callerUserId,
        bool isPrivileged,
        string? traceId,
        CancellationToken ct = default);

    Task<DeviceAccessResult> EnrollDeviceAsync(
        TelemetrySubmitRequest req,
        Guid callerUserId,
        bool isPrivileged,
        string? traceId,
        CancellationToken ct = default);

    Task<IReadOnlyList<DeviceListItem>> ListDevicesAsync(CancellationToken ct = default);
}

public sealed class TrustService : ITrustService
{
    private readonly IDeviceRepository _repo;
    private readonly ITrustScoreEngine _engine;

    public TrustService(IDeviceRepository repo, ITrustScoreEngine engine)
    {
        _repo = repo;
        _engine = engine;
    }

    public async Task<TelemetrySubmitResult> SubmitTelemetryAsync(
        TelemetrySubmitRequest req,
        Guid callerUserId,
        bool isPrivileged,
        string? traceId,
        CancellationToken ct = default)
    {
        var (score, breakdown) = _engine.Compute(req);
        var threshold = await _repo.GetTrustThresholdAsync(ct);
        var scoreAllowed = score >= threshold;

        var mutation = await _repo.TryAuthorizedTelemetryUpdateWithAuditAsync(
            req, score, callerUserId, isPrivileged, threshold, scoreAllowed, traceId, ct);

        if (mutation.Outcome != TelemetryMutationOutcome.Updated || mutation.Device is null)
        {
            await TryWriteDenialAuditAsync(
                "trust.telemetry.access_denied",
                "/api/trust/telemetry/submit",
                callerUserId,
                "ownership_or_unenrolled",
                isPrivileged,
                traceId,
                ct);
            return TelemetrySubmitResult.NotFound();
        }

        // Lightweight policy gate: reject if score is below configured threshold
        // (full ABAC engine remains target for additional MFA/time rules)
        if (!scoreAllowed && !isPrivileged)
        {
            await TryWriteDenialAuditAsync(
                "trust.telemetry.policy_denied",
                "/api/trust/telemetry/submit",
                callerUserId,
                "below_min_trust_score",
                isPrivileged,
                traceId,
                ct);
            return TelemetrySubmitResult.NotFound();
        }

        mutation.Device.Breakdown = breakdown;
        return TelemetrySubmitResult.Ok(mutation.Device);
    }

    public async Task<DeviceAccessResult> GetDeviceForCallerAsync(
        string hwId,
        Guid callerUserId,
        bool isPrivileged,
        string? traceId,
        CancellationToken ct = default)
    {
        var record = await _repo.GetByHwIdAsync(hwId, ct);
        if (record is null)
            return DeviceAccessResult.NotFound();

        var isOwner = record.OwnerUserId.HasValue && record.OwnerUserId.Value == callerUserId;
        if (!isPrivileged && !isOwner)
        {
            await TryWriteDenialAuditAsync(
                "trust.device.access_denied",
                "/api/trust/devices",
                callerUserId,
                "ownership_or_role",
                isPrivileged,
                traceId,
                ct);
            return DeviceAccessResult.NotFound();
        }

        var threshold = await _repo.GetTrustThresholdAsync(ct);
        record.Response.Threshold = threshold;
        record.Response.Allowed = record.Response.TrustScore >= threshold;
        return DeviceAccessResult.Ok(record.Response);
    }

    public async Task<DeviceAccessResult> EnrollDeviceAsync(
        TelemetrySubmitRequest req,
        Guid callerUserId,
        bool isPrivileged,
        string? traceId,
        CancellationToken ct = default)
    {
        if (!isPrivileged)
        {
            await TryWriteDenialAuditAsync(
                "trust.device.enroll_denied",
                "/api/trust/devices/enroll",
                callerUserId,
                "privileged_required",
                isPrivileged,
                traceId,
                ct);
            return DeviceAccessResult.NotFound();
        }

        var (score, breakdown) = _engine.Compute(req);
        var threshold = await _repo.GetTrustThresholdAsync(ct);
        var enrolled = await _repo.TryEnrollDeviceAsync(req, score, callerUserId, ct);

        if (enrolled is null)
            return DeviceAccessResult.NotFound(); // already exists

        enrolled.Threshold = threshold;
        enrolled.Allowed = score >= threshold;
        enrolled.Breakdown = breakdown;

        await _repo.WriteAuditAsync(
            "trust.device.enroll",
            "INFO",
            callerUserId.ToString("D"),
            "/api/trust/devices/enroll",
            new { deviceId = enrolled.DeviceId, score },
            traceId,
            ct);

        return DeviceAccessResult.Ok(enrolled);
    }

    public Task<IReadOnlyList<DeviceListItem>> ListDevicesAsync(CancellationToken ct = default) =>
        _repo.ListAsync(50, ct);

    private async Task TryWriteDenialAuditAsync(
        string eventType,
        string resource,
        Guid callerUserId,
        string reason,
        bool isPrivileged,
        string? traceId,
        CancellationToken ct)
    {
        try
        {
            await _repo.WriteAuditAsync(
                eventType,
                "WARNING",
                callerUserId.ToString("D"),
                resource,
                new { reason, isPrivileged },
                traceId,
                ct);
        }
        catch
        {
            // Denial-path only: preserve indistinguishable 404 if audit storage is down.
        }
    }
}
