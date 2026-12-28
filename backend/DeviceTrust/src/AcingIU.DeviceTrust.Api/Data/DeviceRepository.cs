using AcingIU.DeviceTrust.Api.Models;
using Npgsql;

namespace AcingIU.DeviceTrust.Api.Data;

public interface IDbConnectionFactory
{
    Task<NpgsqlConnection> CreateOpenConnectionAsync(CancellationToken ct = default);
}

public sealed class DbConnectionFactory : IDbConnectionFactory
{
    private readonly string _cs;
    public DbConnectionFactory(IConfiguration config)
    {
        _cs = config.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default is required.");
    }

    public async Task<NpgsqlConnection> CreateOpenConnectionAsync(CancellationToken ct = default)
    {
        var conn = new NpgsqlConnection(_cs);
        await conn.OpenAsync(ct);
        return conn;
    }
}

public sealed record TelemetryScoreDecision(int Score, int Threshold, bool Allowed);

public interface IDeviceRepository
{
    /// <summary>
    /// Atomically update telemetry only when the caller is owner or privileged.
    /// Does not INSERT. Unknown or unauthorized devices return Rejected.
    /// Mutation and success audit are one transaction.
    /// </summary>
    Task<TelemetryMutationResult> TryAuthorizedTelemetryUpdateWithAuditAsync(
        TelemetrySubmitRequest req,
        TelemetryScoreDecision decision,
        Guid callerUserId,
        bool isPrivileged,
        string? traceId,
        CancellationToken ct = default);

    /// <summary>Enroll a new device and record its success audit in one transaction.</summary>
    Task<TrustScoreResponse?> TryEnrollDeviceWithAuditAsync(
        TelemetrySubmitRequest req,
        int score,
        Guid enrolledBy,
        string? traceId,
        CancellationToken ct = default);

    Task<DeviceOwnershipRecord?> GetByHwIdAsync(string hwId, CancellationToken ct = default);
    Task<IReadOnlyList<DeviceListItem>> ListAsync(int limit = 50, CancellationToken ct = default);
    Task WriteAuditAsync(string eventType, string severity, string actor, string? resource, object? payload, string? traceId, CancellationToken ct = default);
    Task<int> GetTrustThresholdAsync(CancellationToken ct = default);
}

public sealed class DeviceRepository : IDeviceRepository
{
    private readonly IDbConnectionFactory _db;
    public DeviceRepository(IDbConnectionFactory db) => _db = db;

    public async Task<TelemetryMutationResult> TryAuthorizedTelemetryUpdateWithAuditAsync(
        TelemetrySubmitRequest req,
        TelemetryScoreDecision decision,
        Guid callerUserId,
        bool isPrivileged,
        string? traceId,
        CancellationToken ct = default)
    {
        var (score, threshold, scoreAllowed) = decision;
        if (!isPrivileged && (!scoreAllowed || score < threshold))
            return TelemetryMutationResult.Rejected();
        await using var conn = await _db.CreateOpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        try
        {
            await using var cmd = new NpgsqlCommand(
                """
                UPDATE registered_devices SET
                    soc_model = @soc,
                    trust_score = @score,
                    selinux_status = @selinux,
                    knox_warranty_fuse_blown = @knox_blown,
                    last_seen_at = now(),
                    updated_at = now()
                WHERE hw_identifier = @hw
                  AND (
                        @privileged
                        OR (owner_user_id IS NOT NULL AND owner_user_id = @caller)
                      )
                RETURNING id, hw_identifier, soc_model, trust_score, updated_at
                """, conn, tx);

            cmd.Parameters.AddWithValue("hw", req.HwIdentifier);
            cmd.Parameters.AddWithValue("soc", req.SocModel);
            cmd.Parameters.AddWithValue("score", score);
            cmd.Parameters.AddWithValue("selinux", req.SelinuxStatus);
            cmd.Parameters.AddWithValue("knox_blown", !req.KnoxWarrantyFuseIntact);
            cmd.Parameters.AddWithValue("caller", callerUserId);
            cmd.Parameters.AddWithValue("privileged", isPrivileged);

            TrustScoreResponse? device = null;
            await using (var reader = await cmd.ExecuteReaderAsync(ct))
            {
                if (await reader.ReadAsync(ct))
                {
                    device = new TrustScoreResponse
                    {
                        DeviceId = reader.GetGuid(0),
                        HwIdentifier = reader.GetString(1),
                        SocModel = reader.GetString(2),
                        TrustScore = reader.GetInt32(3),
                        UpdatedAt = reader.GetFieldValue<DateTimeOffset>(4),
                        Threshold = threshold,
                        Allowed = scoreAllowed
                    };
                }
            }

            if (device is null)
            {
                await tx.RollbackAsync(ct);
                return TelemetryMutationResult.Rejected();
            }

            await using var auditCmd = new NpgsqlCommand(
                """
                INSERT INTO security_audit_logs (event_type, severity, actor, resource_accessed, payload, trace_id)
                VALUES (@type, @sev, @actor, @resource, @payload::jsonb, @trace)
                """, conn, tx);

            var payloadJson = System.Text.Json.JsonSerializer.Serialize(new
            {
                deviceId = device.DeviceId,
                score,
                threshold,
                allowed = scoreAllowed
            });

            auditCmd.Parameters.AddWithValue("type", "trust.telemetry.submit");
            auditCmd.Parameters.AddWithValue("sev", scoreAllowed ? "INFO" : "WARNING");
            auditCmd.Parameters.AddWithValue("actor", callerUserId.ToString("D"));
            auditCmd.Parameters.AddWithValue("resource", "/api/trust/telemetry/submit");
            auditCmd.Parameters.AddWithValue("payload", payloadJson);
            auditCmd.Parameters.AddWithValue("trace", (object?)traceId ?? DBNull.Value);
            await auditCmd.ExecuteNonQueryAsync(ct);

            await tx.CommitAsync(ct);
            return TelemetryMutationResult.Updated(device);
        }
        catch
        {
            try { await tx.RollbackAsync(ct); } catch { /* ignore */ }
            throw;
        }
    }

    public async Task<TrustScoreResponse?> TryEnrollDeviceWithAuditAsync(
        TelemetrySubmitRequest req,
        int score,
        Guid enrolledBy,
        string? traceId,
        CancellationToken ct = default)
    {
        await using var conn = await _db.CreateOpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        await using var cmd = new NpgsqlCommand(
            """
            INSERT INTO registered_devices
                (hw_identifier, soc_model, trust_score, selinux_status, knox_warranty_fuse_blown, owner_user_id, last_seen_at, updated_at)
            VALUES (@hw, @soc, @score, @selinux, @knox_blown, @owner, now(), now())
            ON CONFLICT (hw_identifier) DO NOTHING
            RETURNING id, hw_identifier, soc_model, trust_score, updated_at
            """, conn, tx);

        cmd.Parameters.AddWithValue("hw", req.HwIdentifier);
        cmd.Parameters.AddWithValue("soc", req.SocModel);
        cmd.Parameters.AddWithValue("score", score);
        cmd.Parameters.AddWithValue("selinux", req.SelinuxStatus);
        cmd.Parameters.AddWithValue("knox_blown", !req.KnoxWarrantyFuseIntact);
        cmd.Parameters.AddWithValue("owner", enrolledBy);

        TrustScoreResponse device;
        try
        {
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct)) return null;

            device = new TrustScoreResponse
            {
                DeviceId = reader.GetGuid(0),
                HwIdentifier = reader.GetString(1),
                SocModel = reader.GetString(2),
                TrustScore = reader.GetInt32(3),
                UpdatedAt = reader.GetFieldValue<DateTimeOffset>(4)
            };
        }
        catch (PostgresException ex) when (
            ex.SqlState == PostgresErrorCodes.ForeignKeyViolation &&
            ex.TableName == "registered_devices" &&
            ex.ConstraintName == "registered_devices_owner_user_id_fkey")
        {
            // A previously authenticated subject may have been deleted.
            await tx.RollbackAsync(ct);
            return null;
        }

        await InsertAuditAsync(conn, tx, new AuditEntry(
            "trust.device.enroll", "INFO", enrolledBy.ToString("D"),
            "/api/trust/devices/enroll", new { deviceId = device.DeviceId, score }, traceId), ct);
        await tx.CommitAsync(ct);
        return device;
    }

    public async Task<DeviceOwnershipRecord?> GetByHwIdAsync(string hwId, CancellationToken ct = default)
    {
        await using var conn = await _db.CreateOpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(
            """
            SELECT id, hw_identifier, soc_model, trust_score, updated_at, owner_user_id
            FROM registered_devices WHERE hw_identifier = @hw
            """, conn);
        cmd.Parameters.AddWithValue("hw", hwId);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) return null;

        return new DeviceOwnershipRecord
        {
            Response = new TrustScoreResponse
            {
                DeviceId = reader.GetGuid(0),
                HwIdentifier = reader.GetString(1),
                SocModel = reader.GetString(2),
                TrustScore = reader.GetInt32(3),
                UpdatedAt = reader.GetFieldValue<DateTimeOffset>(4)
            },
            OwnerUserId = reader.IsDBNull(5) ? null : reader.GetGuid(5)
        };
    }

    public async Task<IReadOnlyList<DeviceListItem>> ListAsync(int limit = 50, CancellationToken ct = default)
    {
        await using var conn = await _db.CreateOpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(
            """
            SELECT id, hw_identifier, soc_model, trust_score, selinux_status, knox_warranty_fuse_blown, last_seen_at
            FROM registered_devices
            ORDER BY last_seen_at DESC NULLS LAST
            LIMIT @limit
            """, conn);
        cmd.Parameters.AddWithValue("limit", limit);

        var list = new List<DeviceListItem>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(new DeviceListItem
            {
                Id = reader.GetGuid(0),
                HwIdentifier = reader.GetString(1),
                SocModel = reader.GetString(2),
                TrustScore = reader.GetInt32(3),
                SelinuxStatus = reader.GetString(4),
                KnoxWarrantyFuseBlown = reader.GetBoolean(5),
                LastSeenAt = reader.IsDBNull(6) ? null : reader.GetFieldValue<DateTimeOffset>(6)
            });
        }
        return list;
    }

    public async Task WriteAuditAsync(string eventType, string severity, string actor, string? resource, object? payload, string? traceId, CancellationToken ct = default)
    {
        await using var conn = await _db.CreateOpenConnectionAsync(ct);
        await InsertAuditAsync(conn, null, new AuditEntry(eventType, severity, actor, resource, payload, traceId), ct);
    }

    private sealed record AuditEntry(
        string EventType,
        string Severity,
        string Actor,
        string? Resource,
        object? Payload,
        string? TraceId);

    private static async Task InsertAuditAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction? tx,
        AuditEntry entry,
        CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand(
            """
            INSERT INTO security_audit_logs (event_type, severity, actor, resource_accessed, payload, trace_id)
            VALUES (@type, @sev, @actor, @resource, @payload::jsonb, @trace)
            """, conn, tx);
        cmd.Parameters.AddWithValue("type", entry.EventType);
        cmd.Parameters.AddWithValue("sev", entry.Severity);
        cmd.Parameters.AddWithValue("actor", entry.Actor);
        cmd.Parameters.AddWithValue("resource", (object?)entry.Resource ?? DBNull.Value);
        cmd.Parameters.AddWithValue("payload", entry.Payload is null ? DBNull.Value : System.Text.Json.JsonSerializer.Serialize(entry.Payload));
        cmd.Parameters.AddWithValue("trace", (object?)entry.TraceId ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<int> GetTrustThresholdAsync(CancellationToken ct = default)
    {
        await using var conn = await _db.CreateOpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(
            """
            SELECT policy_value->>'minimum'
            FROM policy_configurations
            WHERE policy_key = 'trust.score.threshold'
            """, conn);
        var result = await cmd.ExecuteScalarAsync(ct);
        if (result is string s && int.TryParse(s, out var v)) return v;
        return Services.TrustScoreEngine.DefaultThreshold;
    }
}
