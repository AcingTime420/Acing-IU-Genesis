using AcingIU.DeviceTrust.Api.Data;
using AcingIU.DeviceTrust.Api.Models;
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

        var t1 = repo.TryAuthorizedTelemetryUpdateWithAuditAsync(req, 80, callerA, false, 70, true, "t1");
        var t2 = repo.TryAuthorizedTelemetryUpdateWithAuditAsync(req, 80, callerB, false, 70, true, "t2");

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

        var ownerTask = repo.TryAuthorizedTelemetryUpdateWithAuditAsync(req, 90, owner, false, 70, true, "owner");
        var otherTask = repo.TryAuthorizedTelemetryUpdateWithAuditAsync(req, 10, other, false, 70, false, "other");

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
