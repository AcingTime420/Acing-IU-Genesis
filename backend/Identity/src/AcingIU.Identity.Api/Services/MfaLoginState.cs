using System.Security.Cryptography;
using System.Text;
using StackExchange.Redis;

namespace AcingIU.Identity.Api.Services;

public sealed record MfaLoginAttempt(Guid UserId, string CredentialStamp);

public interface IMfaLoginState
{
    Task<string?> CreateAsync(Guid userId, string credentialStamp, CancellationToken ct);
    Task<MfaLoginAttempt?> ConsumeAsync(string challenge, CancellationToken ct);
    Task<bool> TryAcceptCodeAsync(Guid userId, string codeStamp, CancellationToken ct);
    Task RememberFamilyAsync(Guid userId, Guid familyId, string credentialStamp, TimeSpan ttl, CancellationToken ct);
    Task<bool> IsFamilyAssuredAsync(Guid userId, Guid familyId, string credentialStamp, CancellationToken ct);
}

/// <summary>Distributed short-lived state. Redis errors propagate; no fallback permits token issuance.</summary>
public sealed class RedisMfaLoginState(IConnectionMultiplexer redis) : IMfaLoginState
{
    private const string Prefix = "identity:mfa:";
    private IDatabase Db => redis.GetDatabase();
    private static string Digest(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    public async Task<string?> CreateAsync(Guid userId, string credentialStamp, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        // Account-bound issuance throttle, independent of IP. One challenge every 30 seconds.
        if (!await Db.StringSetAsync(Prefix + "throttle:" + userId.ToString("N"), "1",
                TimeSpan.FromSeconds(30), when: When.NotExists))
            return null;
        var challenge = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var created = await Db.StringSetAsync(Prefix + "challenge:" + Digest(challenge),
            userId.ToString("N") + ":" + credentialStamp, TimeSpan.FromSeconds(120), when: When.NotExists);
        return created ? challenge : null;
    }

    public async Task<MfaLoginAttempt?> ConsumeAsync(string challenge, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (challenge is null || challenge.Length != 64 || !challenge.All(Uri.IsHexDigit))
            return null;
        // Atomic GETDEL; no read-then-delete race. Missing/expired keys deny.
        var raw = await Db.StringGetDeleteAsync(Prefix + "challenge:" + Digest(challenge.ToUpperInvariant()));
        if (raw.IsNull) return null;
        var parts = raw.ToString().Split(':');
        if (parts.Length != 2 || !Guid.TryParseExact(parts[0], "N", out var userId) || parts[1].Length != 64)
            return null;
        return new(userId, parts[1]);
    }

    public async Task<bool> TryAcceptCodeAsync(Guid userId, string codeStamp, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        // Prevent replay of a successfully verified code across additional login challenges.
        return await Db.StringSetAsync(Prefix + "code:" + userId.ToString("N") + ":" + codeStamp,
            "1", TimeSpan.FromSeconds(120), when: When.NotExists);
    }

    public async Task RememberFamilyAsync(Guid userId, Guid familyId, string credentialStamp, TimeSpan ttl, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!await Db.StringSetAsync(FamilyKey(userId, familyId), credentialStamp, ttl, when: When.NotExists))
            throw new InvalidOperationException("MFA session assurance could not be recorded.");
    }

    public async Task<bool> IsFamilyAssuredAsync(Guid userId, Guid familyId, string credentialStamp, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var value = await Db.StringGetAsync(FamilyKey(userId, familyId));
        return !value.IsNull && value.ToString() == credentialStamp;
    }

    private static string FamilyKey(Guid userId, Guid familyId) =>
        Prefix + "family:" + userId.ToString("N") + ":" + familyId.ToString("N");
}
