using AcingIU.DeviceTrust.Api.Data;
using AcingIU.DeviceTrust.Api.Models;
using AcingIU.DeviceTrust.Api.Services;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace AcingIU.DeviceTrust.UnitTests;

/// <summary>
/// Real PostgreSQL concurrency tests for atomic ownership enforcement.
/// Requires Docker (Testcontainers). Skipped when Docker is unavailable.
/// </summary>
public sealed class DeviceTrustConcurrencyTests : IAsyncLifetime
{
    private PostgreSqlContainer? _postgres;
    private string? _connectionString;

    public async Task InitializeAsync()
    {
        try
        {
            _postgres = new PostgreSqlBuilder()
                .WithImage("postgres:16-alpine")
                .WithDatabase("devicetrust_test")
                .WithUsername("test")
                .WithPassword("test")
                .Build();

            await _postgres.StartAsync();
            _connectionString = _postgres.GetConnectionString();
            await CreateSchemaAsync();
        }
        catch (Exception ex)
        {
            var inCi = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CI"))
                       || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GITHUB_ACTIONS"));
            if (inCi)
                throw new InvalidOperationException(
                    "Docker is required for DeviceTrust concurrency tests in CI.", ex);

            // Local development: allow skip when Docker is unavailable.
            _postgres = null;
            _connectionString = null;
        }
    }

    public async Task DisposeAsync()
    {
        if (_postgres is not null)
            await _postgres.DisposeAsync();
    }

    private async Task CreateSchemaAsync()
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            """
            CREATE TABLE registered_devices (
                id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
                hw_identifier TEXT UNIQUE NOT NULL,
                soc_model TEXT,
                trust_score INT,
                selinux_status TEXT,
                knox_warranty_fuse_blown BOOLEAN,
                owner_user_id UUID,
                last_seen_at TIMESTAMPTZ,
                updated_at TIMESTAMPTZ
            );
            CREATE TABLE security_audit_logs (
                id BIGSERIAL PRIMARY KEY,
                event_type TEXT,
                severity TEXT,
                actor TEXT,
                resource_accessed TEXT,
                payload JSONB,
                trace_id TEXT,
                created_at TIMESTAMPTZ DEFAULT now()
            );
            CREATE TABLE policy_configurations (
                policy_key TEXT PRIMARY KEY,
                policy_value JSONB
            );
            INSERT INTO policy_configurations (policy_key, policy_value)
            VALUES ('trust.score.threshold', '{"minimum": 70}'::jsonb);
            """, conn);
        await cmd.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task EnrollmentAuditFailure_RollsBackDeviceAndAllowsRetry()
    {
        if (_connectionString is null) return;

        var repo = new DeviceRepository(new TestConnectionFactory(_connectionString));
        var service = new TrustService(repo, new TrustScoreEngine());
        var owner = Guid.NewGuid();
        var request = new TelemetrySubmitRequest
        {
            HwIdentifier = "ENROLL-AUDIT-" + Guid.NewGuid().ToString("N"),
            SocModel = "Emulated",
            SelinuxStatus = "Enforcing"
        };
        const string traceId = "enroll-audit-retry";

        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var rejectAudit = new NpgsqlCommand(
            """
            ALTER TABLE security_audit_logs ADD CONSTRAINT reject_enrollment_audit
            CHECK (event_type <> 'trust.device.enroll')
            """, conn);
        await rejectAudit.ExecuteNonQueryAsync();

        var failure = await Assert.ThrowsAsync<PostgresException>(
            () => service.EnrollDeviceAsync(request, owner, true, traceId));
        Assert.Equal(PostgresErrorCodes.CheckViolation, failure.SqlState);
        Assert.Null(await repo.GetByHwIdAsync(request.HwIdentifier));

        await using var restoreAudit = new NpgsqlCommand(
            "ALTER TABLE security_audit_logs DROP CONSTRAINT reject_enrollment_audit", conn);
        await restoreAudit.ExecuteNonQueryAsync();

        var retry = await service.EnrollDeviceAsync(request, owner, true, traceId);
        Assert.Equal(DeviceAccessOutcome.Allowed, retry.Outcome);
        var device = Assert.IsType<TrustScoreResponse>(retry.Device);
        Assert.Equal(owner, (await repo.GetByHwIdAsync(request.HwIdentifier))?.OwnerUserId);

        var duplicate = await service.EnrollDeviceAsync(request, owner, true, traceId);
        Assert.Equal(DeviceAccessOutcome.NotFound, duplicate.Outcome);

        await using var checkAudit = new NpgsqlCommand(
            """
            SELECT COUNT(*) FROM security_audit_logs
            WHERE event_type = 'trust.device.enroll' AND payload->>'deviceId' = @device
              AND actor = @actor AND trace_id = @trace
            """, conn);
        checkAudit.Parameters.AddWithValue("device", device.DeviceId.ToString("D"));
        checkAudit.Parameters.AddWithValue("actor", owner.ToString("D"));
        checkAudit.Parameters.AddWithValue("trace", traceId);
        Assert.Equal(1L, (long)(await checkAudit.ExecuteScalarAsync() ?? 0L));
    }

    [Fact]
    public async Task ConcurrentEnrollment_OnlyOneOwnerAndSuccessAuditPersist()
    {
        if (_connectionString is null) return;

        var repo = new DeviceRepository(new TestConnectionFactory(_connectionString));
        var service = new TrustService(repo, new TrustScoreEngine());
        var request = new TelemetrySubmitRequest
        {
            HwIdentifier = "ENROLL-RACE-" + Guid.NewGuid().ToString("N"),
            SocModel = "Emulated",
            SelinuxStatus = "Enforcing"
        };
        var firstOwner = Guid.NewGuid();
        var secondOwner = Guid.NewGuid();
        var first = service.EnrollDeviceAsync(request, firstOwner, true, "enroll-first");
        var second = service.EnrollDeviceAsync(request, secondOwner, true, "enroll-second");
        var results = await Task.WhenAll(first, second);

        var winner = Assert.Single(results, result => result.Outcome == DeviceAccessOutcome.Allowed);
        Assert.Single(results, result => result.Outcome == DeviceAccessOutcome.NotFound);
        var winningOwner = ReferenceEquals(winner, results[0]) ? firstOwner : secondOwner;
        var device = Assert.IsType<TrustScoreResponse>(winner.Device);
        Assert.Equal(winningOwner, (await repo.GetByHwIdAsync(request.HwIdentifier))?.OwnerUserId);

        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var audit = new NpgsqlCommand(
            """
            SELECT actor, payload->>'deviceId' FROM security_audit_logs
            WHERE event_type = 'trust.device.enroll'
            """, conn);
        await using var reader = await audit.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.Equal(winningOwner.ToString("D"), reader.GetString(0));
        Assert.Equal(device.DeviceId.ToString("D"), reader.GetString(1));
        Assert.False(await reader.ReadAsync());
    }

    [Fact]
    public async Task ConcurrentUnknownHwId_BothRejected_NoRowCreated()
    {
        if (_connectionString is null) return; // skip when no Docker

        var repo = new DeviceRepository(new TestConnectionFactory(_connectionString));
        var hw = "CONCURRENT-UNKNOWN-" + Guid.NewGuid().ToString("N")[..8];
        var callerA = Guid.NewGuid();
        var callerB = Guid.NewGuid();

        var req = new TelemetrySubmitRequest
        {
            HwIdentifier = hw,
            SocModel = "Emulated",
            SelinuxStatus = "Enforcing"
        };

        var t1 = repo.TryAuthorizedTelemetryUpdateWithAuditAsync(req, new TelemetryScoreDecision(80, 70, true), callerA, false, "t1");
        var t2 = repo.TryAuthorizedTelemetryUpdateWithAuditAsync(req, new TelemetryScoreDecision(80, 70, true), callerB, false, "t2");

        var results = await Task.WhenAll(t1, t2);

        Assert.All(results, r => Assert.Equal(TelemetryMutationOutcome.Rejected, r.Outcome));

        // Confirm no row was created
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var check = new NpgsqlCommand("SELECT COUNT(*) FROM registered_devices WHERE hw_identifier = @hw", conn);
        check.Parameters.AddWithValue("hw", hw);
        var count = (long)(await check.ExecuteScalarAsync() ?? 0L);
        Assert.Equal(0, count);
    }

    [Fact]
    public async Task ConcurrentCrossOwner_OnlyOwnerSucceeds()
    {
        if (_connectionString is null) return;

        var repo = new DeviceRepository(new TestConnectionFactory(_connectionString));
        var hw = "CONCURRENT-OWNED-" + Guid.NewGuid().ToString("N")[..8];
        var owner = Guid.NewGuid();
        var other = Guid.NewGuid();

        // Pre-enroll owned by owner
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var insert = new NpgsqlCommand(
            "INSERT INTO registered_devices (hw_identifier, owner_user_id, trust_score) VALUES (@hw, @owner, 50)", conn);
        insert.Parameters.AddWithValue("hw", hw);
        insert.Parameters.AddWithValue("owner", owner);
        await insert.ExecuteNonQueryAsync();

        var req = new TelemetrySubmitRequest { HwIdentifier = hw, SocModel = "Emulated", SelinuxStatus = "Enforcing" };

        var ownerTask = repo.TryAuthorizedTelemetryUpdateWithAuditAsync(req, new TelemetryScoreDecision(90, 70, true), owner, false, "owner");
        var otherTask = repo.TryAuthorizedTelemetryUpdateWithAuditAsync(req, new TelemetryScoreDecision(10, 70, false), other, false, "other");

        var results = await Task.WhenAll(ownerTask, otherTask);

        var updated = results.Count(r => r.Outcome == TelemetryMutationOutcome.Updated);
        var rejected = results.Count(r => r.Outcome == TelemetryMutationOutcome.Rejected);

        Assert.Equal(1, updated);
        Assert.Equal(1, rejected);

        // Confirm final score is the owner's
        await using var check = new NpgsqlCommand("SELECT trust_score FROM registered_devices WHERE hw_identifier = @hw", conn);
        check.Parameters.AddWithValue("hw", hw);
        var score = (int)(await check.ExecuteScalarAsync() ?? 0);
        Assert.Equal(90, score);
    }

    private sealed class TestConnectionFactory : IDbConnectionFactory
    {
        private readonly string _cs;
        public TestConnectionFactory(string cs) => _cs = cs;
        public async Task<NpgsqlConnection> CreateOpenConnectionAsync(CancellationToken ct = default)
        {
            var conn = new NpgsqlConnection(_cs);
            await conn.OpenAsync(ct);
            return conn;
        }
    }
}
