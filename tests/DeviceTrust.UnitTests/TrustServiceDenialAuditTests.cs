using System.Text.Json;
using AcingIU.DeviceTrust.Api.Data;
using AcingIU.DeviceTrust.Api.Models;
using AcingIU.DeviceTrust.Api.Services;
using Xunit;

namespace AcingIU.DeviceTrust.UnitTests;

public sealed class TrustServiceDenialAuditTests
{
    private static readonly Guid Caller = Guid.Parse("459ea62e-dad4-468e-8732-2fc590e63676");
    private const string TraceId = "validation-denial";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RejectedTelemetryLogsTheActualPrivilegeFlag(bool isPrivileged)
    {
        var repository = new RecordingRepository();
        var service = new TrustService(repository, new TrustScoreEngine());

        var request = Request();
        var (score, _) = new TrustScoreEngine().Compute(request);
        var result = await service.SubmitTelemetryAsync(request, Caller, isPrivileged, TraceId);

        Assert.Equal(new TelemetryScoreDecision(score, 80, score >= 80), repository.LastDecision);
        Assert.Equal(Caller, repository.LastCaller);
        Assert.Equal(isPrivileged, repository.LastPrivilege);
        Assert.Equal(TraceId, repository.LastTrace);
        Assert.Equal(DeviceAccessOutcome.NotFound, result.Outcome);
        Assert.Null(result.Device);
        AssertDenial(repository, "trust.telemetry.access_denied", "/api/trust/telemetry/submit",
            "ownership_or_unenrolled", isPrivileged);
    }

    [Fact]
    public async Task BelowThresholdTelemetryRecordsNonPrivilegedPolicyDenial()
    {
        var repository = new RecordingRepository
        {
            Mutation = TelemetryMutationResult.Updated(new TrustScoreResponse())
        };
        var request = Request();
        request.IsRooted = true;
        var service = new TrustService(repository, new TrustScoreEngine());

        var result = await service.SubmitTelemetryAsync(request, Caller, false, TraceId);

        Assert.Equal(DeviceAccessOutcome.NotFound, result.Outcome);
        Assert.Null(result.Device);
        Assert.Null(repository.LastDecision); // repository mutation was not invoked
        AssertDenial(repository, "trust.telemetry.policy_denied", "/api/trust/telemetry/submit",
            "below_min_trust_score", false);
    }

    [Fact]
    public async Task IncorrectOwnerRecordsNonPrivilegedDeviceDenial()
    {
        var repository = new RecordingRepository
        {
            Ownership = new DeviceOwnershipRecord { OwnerUserId = Guid.NewGuid() }
        };
        var service = new TrustService(repository, new TrustScoreEngine());

        var result = await service.GetDeviceForCallerAsync("test-device", Caller, false, TraceId);

        Assert.Equal(DeviceAccessOutcome.NotFound, result.Outcome);
        AssertDenial(repository, "trust.device.access_denied", "/api/trust/devices", "ownership_or_role", false);
    }

    [Fact]
    public async Task NonPrivilegedEnrollmentRecordsDenial()
    {
        var repository = new RecordingRepository();
        var service = new TrustService(repository, new TrustScoreEngine());

        var result = await service.EnrollDeviceAsync(Request(), Caller, false, TraceId);

        Assert.Equal(DeviceAccessOutcome.NotFound, result.Outcome);
        AssertDenial(repository, "trust.device.enroll_denied", "/api/trust/devices/enroll",
            "privileged_required", false);
    }

    [Fact]
    public async Task DenialStillReturnsNotFoundWhenAuditStorageFails()
    {
        var repository = new RecordingRepository { FailAuditWrite = true };
        var service = new TrustService(repository, new TrustScoreEngine());

        var result = await service.EnrollDeviceAsync(Request(), Caller, false, TraceId);

        Assert.Equal(DeviceAccessOutcome.NotFound, result.Outcome);
        AssertDenial(repository, "trust.device.enroll_denied", "/api/trust/devices/enroll",
            "privileged_required", false);
    }

    private static TelemetrySubmitRequest Request() => new()
    {
        HwIdentifier = "test-device",
        SocModel = "test-model"
    };

    private static void AssertDenial(RecordingRepository repository, string eventType, string resource,
        string reason, bool isPrivileged)
    {
        var audit = Assert.Single(repository.Audits);
        Assert.Equal(eventType, audit.Type);
        Assert.Equal("WARNING", audit.Severity);
        Assert.Equal(Caller.ToString("D"), audit.Actor);
        Assert.Equal(resource, audit.Resource);
        Assert.Equal(TraceId, audit.Trace);
        Assert.Equal(reason, audit.Payload.GetProperty("reason").GetString());
        Assert.Equal(isPrivileged, audit.Payload.GetProperty("isPrivileged").GetBoolean());
    }

    private sealed record Audit(string Type, string Severity, string Actor, string? Resource,
        JsonElement Payload, string? Trace);

    private sealed class RecordingRepository : IDeviceRepository
    {
        public List<Audit> Audits { get; } = new();
        public bool FailAuditWrite { get; init; }
        public TelemetryMutationResult Mutation { get; init; } = TelemetryMutationResult.Rejected();
        public DeviceOwnershipRecord? Ownership { get; init; }

        public TelemetryScoreDecision? LastDecision { get; private set; }
        public Guid LastCaller { get; private set; }
        public bool LastPrivilege { get; private set; }
        public string? LastTrace { get; private set; }

        public Task<TelemetryMutationResult> TryAuthorizedTelemetryUpdateWithAuditAsync(
            TelemetrySubmitRequest req, TelemetryScoreDecision decision, Guid callerUserId, bool isPrivileged,
            string? traceId, CancellationToken ct = default)
        {
            LastDecision = decision;
            LastCaller = callerUserId;
            LastPrivilege = isPrivileged;
            LastTrace = traceId;
            return Task.FromResult(Mutation);
        }

        public Task<DeviceOwnershipRecord?> GetByHwIdAsync(string hwId, CancellationToken ct = default) =>
            Task.FromResult(Ownership);

        public Task<int> GetTrustThresholdAsync(CancellationToken ct = default) => Task.FromResult(80);

        public Task WriteAuditAsync(string eventType, string severity, string actor, string? resource,
            object? payload, string? traceId, CancellationToken ct = default)
        {
            Audits.Add(new Audit(eventType, severity, actor, resource,
                JsonSerializer.SerializeToElement(payload), traceId));
            return FailAuditWrite ? Task.FromException(new InvalidOperationException("Synthetic audit failure"))
                : Task.CompletedTask;
        }

        public Task<TrustScoreResponse?> TryEnrollDeviceWithAuditAsync(TelemetrySubmitRequest req, int score,
            Guid enrolledBy, string? traceId, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<DeviceListItem>> ListAsync(int limit = 50, CancellationToken ct = default) =>
            throw new NotSupportedException();
    }
}
