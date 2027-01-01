using System.Security.Cryptography;
using AcingIU.Identity.Api.Data;
using AcingIU.Identity.Api.Models;
using AcingIU.Identity.Api.Options;
using AcingIU.Identity.Api.Services;
using Microsoft.Extensions.Options;
using Xunit;

namespace AcingIU.Identity.UnitTests;

public sealed class MfaLoginTests
{
    [Fact]
    public async Task EnabledLogin_IssuesOnlyChallenge()
    {
        var h = new Harness(true);
        var result = await h.Login();
        Assert.Equal(202, result.Status);
        Assert.NotNull(result.Challenge);
        Assert.Null(result.Response);
        Assert.Equal(0, h.Tokens.AccessCount);
        Assert.Equal(0, h.Users.RefreshCount);
    }

    [Fact]
    public async Task WrongCode_ConsumesChallenge_NoTokens()
    {
        var h = new Harness(true);
        var challenge = (await h.Login()).Challenge!.Challenge;
        Assert.Equal(401, (await h.Complete(challenge, "111111")).Status);
        Assert.Equal(401, (await h.Complete(challenge, "123456")).Status);
        Assert.Equal(0, h.Tokens.AccessCount);
        Assert.Equal(0, h.Users.RefreshCount);
    }

    [Fact]
    public async Task ExpiredChallenge_IsDenied()
    {
        var h = new Harness(true);
        var challenge = (await h.Login()).Challenge!.Challenge;
        h.State.ExpireAll();
        Assert.Equal(401, (await h.Complete(challenge, "123456")).Status);
        Assert.Equal(0, h.Tokens.AccessCount);
    }

    [Fact]
    public async Task MissingChallenge_IsDenied()
    {
        var h = new Harness(true);
        Assert.Equal(401, (await h.Complete("", "123456")).Status);
        Assert.Equal(0, h.Tokens.AccessCount);
        Assert.Equal(0, h.Users.RefreshCount);
    }

    [Fact]
    public async Task SuccessfulMfa_AllowsExactlyOneCompletion()
    {
        var h = new Harness(true);
        var challenge = (await h.Login()).Challenge!.Challenge;
        var results = await Task.WhenAll(h.Complete(challenge, "123456"), h.Complete(challenge, "123456"));
        Assert.Single(results.Where(x => x.Status == 200));
        Assert.Single(results.Where(x => x.Status == 401));
        Assert.Equal(1, h.Tokens.AccessCount);
        Assert.Equal(1, h.Users.RefreshCount);
    }

    [Fact]
    public async Task MfaDisabled_PreservesPasswordLogin()
    {
        var h = new Harness(false);
        var result = await h.Login();
        Assert.Equal(200, result.Status);
        Assert.Null(result.Challenge);
        Assert.NotNull(result.Response);
        Assert.Equal(1, h.Tokens.AccessCount);
        Assert.Equal(1, h.Users.RefreshCount);
    }

    [Fact]
    public async Task CredentialChange_InvalidatesPendingChallenge()
    {
        var h = new Harness(true);
        var challenge = (await h.Login()).Challenge!.Challenge;
        h.Users.User.PasswordHash = "changed";
        Assert.Equal(401, (await h.Complete(challenge, "123456")).Status);
        Assert.Equal(0, h.Tokens.AccessCount);
    }

    [Fact]
    public async Task LegacyRefreshForMfaUser_RequiresReauthentication()
    {
        var h = new Harness(true);
        h.Users.FoundRefresh = (h.Users.User.Id, Guid.NewGuid(), false);
        var result = await h.Service.RefreshAsync(new RefreshRequest { RefreshToken = "synthetic" }, null, null, null);
        Assert.Equal(401, result.Status);
        Assert.Null(result.Response);
        Assert.Equal(0, h.Tokens.AccessCount);
    }

    [Fact]
    public async Task MfaAssuredRefresh_RotatesWithinVerifiedFamily()
    {
        var h = new Harness(true);
        var challenge = (await h.Login()).Challenge!.Challenge;
        Assert.Equal(200, (await h.Complete(challenge, "123456")).Status);
        Assert.NotNull(h.Users.LastFamily);
        h.Users.FoundRefresh = (h.Users.User.Id, h.Users.LastFamily!.Value, false);
        var result = await h.Service.RefreshAsync(new RefreshRequest { RefreshToken = "synthetic" }, null, null, null);
        Assert.Equal(200, result.Status);
        Assert.Equal(2, h.Users.RefreshCount);
    }

    [Fact]
    public async Task ControllerChallengeResponse_DoesNotSetRefreshCookie()
    {
        var h = new Harness(true);
        var controller = new AcingIU.Identity.Api.Controllers.AuthController(h.Service,
            Microsoft.Extensions.Options.Options.Create(new JwtOptions { RefreshTokenDays = 7 }));
        controller.ControllerContext = new Microsoft.AspNetCore.Mvc.ControllerContext
        {
            HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext()
        };
        var action = await controller.Login(new LoginRequest { Email = h.Users.User.Email, Password = "synthetic" }, default);
        var response = Assert.IsType<Microsoft.AspNetCore.Mvc.ObjectResult>(action);
        Assert.Equal(202, response.StatusCode.GetValueOrDefault());
        Assert.IsType<MfaLoginChallenge>(response.Value);
        Assert.False(controller.Response.Headers.ContainsKey("Set-Cookie"));
        Assert.Equal(0, h.Tokens.AccessCount);
    }

    [Fact]
    public async Task ChallengeStorageFailure_NoTokens()
    {
        var h = new Harness(true);
        h.State.Fail = true;
        await Assert.ThrowsAsync<InvalidOperationException>(async () => { await h.Login(); });
        Assert.Equal(0, h.Tokens.AccessCount);
        Assert.Equal(0, h.Users.RefreshCount);
    }

    [Fact]
    public async Task SameCodeAcrossNewChallenges_IsDenied()
    {
        var h = new Harness(true);
        var first = (await h.Login()).Challenge!.Challenge;
        Assert.Equal(200, (await h.Complete(first, "123456")).Status);
        var second = (await h.Login()).Challenge!.Challenge;
        Assert.Equal(401, (await h.Complete(second, "123456")).Status);
        Assert.Equal(1, h.Tokens.AccessCount);
    }

    private sealed class Harness
    {
        public UsersFake Users { get; }
        public TokensFake Tokens { get; } = new();
        public StateFake State { get; } = new();
        public AuthService Service { get; }

        public Harness(bool enabled)
        {
            Users = new UsersFake(enabled);
            Service = new AuthService(Users, new PasswordFake(), Tokens, new RevocationFake(),
                new MfaFake(), new ProtectorFake(), Microsoft.Extensions.Options.Options.Create(new JwtOptions { RefreshTokenDays = 7 }), State);
        }

        public Task<(AuthResponse? Response, string? Error, int Status, MfaLoginChallenge? Challenge)> Login() =>
            Service.LoginAsync(new LoginRequest { Email = Users.User.Email, Password = "synthetic" }, null, null, null);
        public Task<(AuthResponse? Response, string? Error, int Status)> Complete(string challenge, string code) =>
            Service.CompleteMfaLoginAsync(new MfaLoginRequest { Challenge = challenge, Code = code }, null, null, null);
    }

    private sealed class StateFake : IMfaLoginState
    {
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, MfaLoginAttempt> _attempts = new();
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte> _codes = new();
        private readonly System.Collections.Concurrent.ConcurrentDictionary<(Guid, Guid), string> _families = new();
        public bool Fail { get; set; }
        public void ExpireAll() => _attempts.Clear();
        public Task<string?> CreateAsync(Guid userId, string credentialStamp, CancellationToken ct)
        {
            if (Fail) throw new InvalidOperationException("Synthetic storage failure");
            var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            _attempts[key] = new(userId, credentialStamp);
            return Task.FromResult<string?>(key);
        }
        public Task<MfaLoginAttempt?> ConsumeAsync(string challenge, CancellationToken ct) =>
            Task.FromResult(_attempts.TryRemove(challenge, out var attempt) ? attempt : null);
        public Task<bool> TryAcceptCodeAsync(Guid userId, string codeStamp, CancellationToken ct) =>
            Task.FromResult(_codes.TryAdd(userId + ":" + codeStamp, 0));
        public Task RememberFamilyAsync(Guid userId, Guid familyId, string credentialStamp, TimeSpan ttl, CancellationToken ct)
        {
            if (!_families.TryAdd((userId, familyId), credentialStamp)) throw new InvalidOperationException();
            return Task.CompletedTask;
        }
        public Task<bool> IsFamilyAssuredAsync(Guid userId, Guid familyId, string credentialStamp, CancellationToken ct) =>
            Task.FromResult(_families.TryGetValue((userId, familyId), out var stamp) && stamp == credentialStamp);
    }

    private sealed class UsersFake : IUserRepository
    {
        public UserRecord User { get; }
        public int RefreshCount;
        public Guid? LastFamily;
        public (Guid UserId, Guid FamilyId, bool Revoked)? FoundRefresh;
        public UsersFake(bool enabled) => User = new UserRecord { Id = Guid.NewGuid(), Email = "synthetic@example.invalid",
            PasswordHash = "test-hash", MfaEnabled = enabled, IsActive = true };
        public Task<UserRecord?> FindByEmailAsync(string email, CancellationToken ct = default) => Task.FromResult<UserRecord?>(User);
        public Task<UserRecord?> FindByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult<UserRecord?>(id == User.Id ? User : null);
        public Task<UserRecord> CreateAsync(string email, string passwordHash, CancellationToken ct = default) => throw new NotSupportedException();
        public Task InsertRefreshTokenAsync(Guid userId, string tokenHash, Guid familyId, DateTimeOffset expiresAt, string? userAgent, string? ip, CancellationToken ct = default)
        { LastFamily = familyId; Interlocked.Increment(ref RefreshCount); return Task.CompletedTask; }
        public Task<(Guid UserId, Guid FamilyId, bool Revoked)?> FindRefreshTokenAsync(string tokenHash, CancellationToken ct = default) => Task.FromResult(FoundRefresh);
        public Task RevokeRefreshFamilyAsync(Guid familyId, CancellationToken ct = default) => Task.CompletedTask;
        public Task RevokeRefreshTokenAsync(string tokenHash, long? replacedBy, CancellationToken ct = default) => Task.CompletedTask;
        public Task SetMfaSecretAsync(Guid userId, string secretBase32, CancellationToken ct = default) => throw new NotSupportedException();
        public Task EnableMfaAsync(Guid userId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<string?> GetMfaSecretAsync(Guid userId, CancellationToken ct = default) => Task.FromResult<string?>("synthetic-protected-value");
        public Task WriteAuditAsync(string eventType, string severity, string actor, string? resource, object? payload, string? traceId, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class TokensFake : ITokenService
    {
        public int AccessCount;
        public (string AccessToken, DateTimeOffset ExpiresAt, string Jti) CreateAccessToken(UserRecord user)
        { Interlocked.Increment(ref AccessCount); return ("synthetic-access", DateTimeOffset.UtcNow.AddMinutes(1), "synthetic-jti"); }
        public string CreateRefreshToken() => "synthetic-refresh";
        public string HashToken(string rawToken) => rawToken;
    }

    private sealed class PasswordFake : IPasswordHasher
    {
        public string Hash(string password) => "test-hash";
        public bool Verify(string password, string encodedHash) => password == "synthetic";
    }

    private sealed class MfaFake : IMfaService
    {
        public string GenerateSecret() => throw new NotSupportedException();
        public string BuildOtpAuthUri(string email, string secret, string issuer = "Acing IU") => throw new NotSupportedException();
        public bool VerifyCode(string secret, string code, int window = 1) => code == "123456";
    }

    private sealed class ProtectorFake : IMfaSecretProtector
    {
        public string Protect(string secret) => secret;
        public string Unprotect(string protectedSecret) => "synthetic-secret";
        public bool IsProtected(string value) => true;
    }

    private sealed class RevocationFake : ITokenRevocationStore
    {
        public Task RevokeAccessTokenAsync(string jti, TimeSpan ttl, CancellationToken ct = default) => Task.CompletedTask;
        public Task<bool> IsAccessTokenRevokedAsync(string jti, CancellationToken ct = default) => Task.FromResult(false);
        public Task RevokeFamilyAsync(Guid familyId, TimeSpan ttl, CancellationToken ct = default) => Task.CompletedTask;
        public Task<bool> IsFamilyRevokedAsync(Guid familyId, CancellationToken ct = default) => Task.FromResult(false);
    }
}
