using System.Globalization;
using System.Text.Json;

namespace AcingIU.HumanAuthority;

public sealed record AuthorityDecision(string Decision, string ReasonCode, string? PayloadDigest = null)
{
    public bool IsAllowed => StringComparer.Ordinal.Equals(Decision, "ALLOW_GRANT_EVALUATION");
}

/// <summary>
/// Performs stateless verification of the shared Genesis approval envelope.
/// It never creates grants, persists claims, or maintains a revocation ledger.
/// </summary>
public sealed class HumanAuthorityContractVerifier
{
    private static readonly HashSet<string> GrantFields = new(
    [
        "grantId", "correlationId", "approverId", "payloadDigest", "policyVersion",
        "scope", "decision", "revocationState", "issuedAt", "expiresAt"
    ],
    StringComparer.Ordinal);

    public AuthorityDecision Evaluate(
        ReadOnlyMemory<byte> proposalJson,
        ReadOnlyMemory<byte> grantJson,
        DateTimeOffset referenceNow)
    {
        try
        {
            using var proposalDocument = AuthorityCanonicalizer.ParseDocument(proposalJson);
            using var grantDocument = AuthorityCanonicalizer.ParseDocument(grantJson);
            var proposal = proposalDocument.RootElement;
            var grant = grantDocument.RootElement;

            AuthorityCanonicalizer.ValidateProposal(proposal);
            AuthorityCanonicalizer.EnsureObject(grant, GrantFields, new HashSet<string>(StringComparer.Ordinal));

            var grantId = ReadIdentifier(grant, "grantId");
            _ = grantId;
            var correlationId = ReadIdentifier(grant, "correlationId");
            var approverId = ReadIdentifier(grant, "approverId");
            var proposalAgentId = ReadIdentifier(proposal, "agentId");
            var proposalCorrelationId = ReadIdentifier(proposal, "correlationId");
            var proposalPolicyVersion = ReadIdentifier(proposal, "policyVersion");
            var grantPolicyVersion = ReadIdentifier(grant, "policyVersion");

            var payloadDigest = ReadDigest(grant);
            var proposalDigest = AuthorityCanonicalizer.ComputePayloadDigest(proposalJson);

            if (StringComparer.Ordinal.Equals(approverId, proposalAgentId))
            {
                return Denied("SELF_APPROVAL_FORBIDDEN", proposalDigest);
            }

            if (!StringComparer.Ordinal.Equals(correlationId, proposalCorrelationId))
            {
                return Denied("CORRELATION_MISMATCH", proposalDigest);
            }

            if (!StringComparer.Ordinal.Equals(payloadDigest, proposalDigest))
            {
                return Denied("PAYLOAD_DIGEST_MISMATCH", proposalDigest);
            }

            if (!StringComparer.Ordinal.Equals(grantPolicyVersion, proposalPolicyVersion))
            {
                return Denied("POLICY_VERSION_MISMATCH", proposalDigest);
            }

            var grantScope = AuthorityCanonicalizer.GetRequired(grant, "scope");
            var proposalScope = AuthorityCanonicalizer.GetRequired(proposal, "scope");
            AuthorityCanonicalizer.ValidateScope(grantScope);
            if (!StringComparer.Ordinal.Equals(
                AuthorityCanonicalizer.Canonicalize(grantScope),
                AuthorityCanonicalizer.Canonicalize(proposalScope)))
            {
                return Denied("OUTSIDE_SCOPE", proposalDigest);
            }

            var decision = ReadString(grant, "decision");
            if (decision != "APPROVED")
            {
                return Denied("APPROVAL_REQUIRED", proposalDigest);
            }

            var revocationState = ReadString(grant, "revocationState");
            if (revocationState == "REVOKED")
            {
                return Denied("GRANT_REVOKED", proposalDigest);
            }

            if (revocationState != "ACTIVE")
            {
                return Denied("INVALID_REQUEST", proposalDigest);
            }

            var issuedAt = ReadUtcTimestamp(grant, "issuedAt");
            var expiresAt = ReadUtcTimestamp(grant, "expiresAt");
            if (expiresAt <= issuedAt)
            {
                return Denied("INVALID_REQUEST", proposalDigest);
            }

            var now = referenceNow.ToUniversalTime();
            if (now < issuedAt)
            {
                return Denied("GRANT_NOT_YET_VALID", proposalDigest);
            }

            if (now >= expiresAt)
            {
                return Denied("GRANT_EXPIRED", proposalDigest);
            }

            return new AuthorityDecision("ALLOW_GRANT_EVALUATION", "OK", proposalDigest);
        }
        catch (AuthorityContractException)
        {
            return Denied("INVALID_REQUEST");
        }
        catch (JsonException)
        {
            return Denied("INVALID_REQUEST");
        }
        catch (FormatException)
        {
            return Denied("INVALID_REQUEST");
        }
        catch (ArgumentException)
        {
            return Denied("INVALID_REQUEST");
        }
    }

    private static AuthorityDecision Denied(string reason, string? digest = null) =>
        new("DENIED", reason, digest);

    private static string ReadIdentifier(JsonElement value, string name) =>
        AuthorityCanonicalizer.ValidateIdentifier(AuthorityCanonicalizer.GetRequired(value, name), name);

    private static string ReadString(JsonElement value, string name)
    {
        var element = AuthorityCanonicalizer.GetRequired(value, name);
        if (element.ValueKind != JsonValueKind.String)
        {
            throw new AuthorityContractException($"invalid string member: {name}");
        }

        return element.GetString() ?? throw new AuthorityContractException($"invalid string member: {name}");
    }

    private static string ReadDigest(JsonElement grant)
    {
        var digest = ReadString(grant, "payloadDigest");
        if (digest.Length != 64 ||
            digest.Any(character => !(character is >= '0' and <= '9' or >= 'a' and <= 'f')))
        {
            throw new AuthorityContractException("invalid payloadDigest");
        }

        return digest;
    }

    private static DateTimeOffset ReadUtcTimestamp(JsonElement value, string name)
    {
        var text = ReadString(value, name);
        if (!DateTimeOffset.TryParseExact(
            text,
            "yyyy-MM-dd'T'HH:mm:ss'Z'",
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var timestamp))
        {
            throw new AuthorityContractException($"invalid UTC timestamp: {name}");
        }

        return timestamp;
    }
}
