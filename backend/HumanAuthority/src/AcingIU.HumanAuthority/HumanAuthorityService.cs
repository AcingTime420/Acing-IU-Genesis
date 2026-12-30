namespace AcingIU.HumanAuthority;

/// <summary>
/// Request to claim a grant through the Python Gateway, which remains the sole
/// owner of atomic grant lifecycle state and revocation transitions.
/// </summary>
public sealed record GrantClaimRequest(
    string GrantId,
    string CorrelationId,
    string PayloadDigest,
    string AgentId,
    string IdempotencyKey,
    DateTimeOffset ReferenceNow);

public sealed record GrantClaimResult(string Decision, string ReasonCode, int InvocationCount);

public sealed record GrantCheckpointRequest(
    string GrantId,
    string CorrelationId,
    string ExecutionToken,
    DateTimeOffset ReferenceNow);

public sealed record GrantCheckpointResult(bool Allowed, string ReasonCode);

/// <summary>
/// Transport boundary for the authoritative Python Gateway. A production HTTP
/// adapter is intentionally not included until the Python API contract exists.
/// Test fakes must never be treated as production authority.
/// </summary>
public interface IPythonAuthorityGatewayClient
{
    ValueTask<GrantClaimResult> ClaimAsync(
        GrantClaimRequest request,
        CancellationToken cancellationToken = default);

    ValueTask<GrantCheckpointResult> CheckpointAsync(
        GrantCheckpointRequest request,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// .NET-side contract verifier and downstream adapter. It has no local grant
/// ledger and cannot issue approvals. Every stateful claim/checkpoint is
/// delegated to the Python Gateway through IPythonAuthorityGatewayClient.
/// </summary>
public sealed class HumanAuthorityService
{
    private readonly HumanAuthorityContractVerifier _verifier;
    private readonly IPythonAuthorityGatewayClient _pythonGateway;

    public HumanAuthorityService(
        HumanAuthorityContractVerifier verifier,
        IPythonAuthorityGatewayClient pythonGateway)
    {
        _verifier = verifier ?? throw new ArgumentNullException(nameof(verifier));
        _pythonGateway = pythonGateway ?? throw new ArgumentNullException(nameof(pythonGateway));
    }

    public async ValueTask<AuthorityDecision> EvaluateAndClaimAsync(
        ReadOnlyMemory<byte> proposalJson,
        ReadOnlyMemory<byte> grantJson,
        DateTimeOffset referenceNow,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        var evaluation = _verifier.Evaluate(proposalJson, grantJson, referenceNow);
        if (!evaluation.IsAllowed || evaluation.PayloadDigest is null)
        {
            return evaluation;
        }

        string validatedIdempotencyKey;
        try
        {
            validatedIdempotencyKey = ValidateIdempotencyKey(idempotencyKey);
        }
        catch (ArgumentException)
        {
            return new AuthorityDecision("DENIED", "INVALID_REQUEST", evaluation.PayloadDigest);
        }

        try
        {
            using var proposal = System.Text.Json.JsonDocument.Parse(proposalJson);
            using var grant = System.Text.Json.JsonDocument.Parse(grantJson);
            var request = new GrantClaimRequest(
                grant.RootElement.GetProperty("grantId").GetString()!,
                proposal.RootElement.GetProperty("correlationId").GetString()!,
                evaluation.PayloadDigest,
                proposal.RootElement.GetProperty("agentId").GetString()!,
                validatedIdempotencyKey,
                referenceNow.ToUniversalTime());

            var result = await _pythonGateway.ClaimAsync(request, cancellationToken).ConfigureAwait(false);
            if (result.Decision == "APPROVED_FOR_EXECUTION" && result.InvocationCount == 1 &&
                result.ReasonCode == "OK")
            {
                return new AuthorityDecision("APPROVED_FOR_EXECUTION", "OK", evaluation.PayloadDigest);
            }

            if (result.Decision == "DENIED" && IsSafeDenialReason(result.ReasonCode) &&
                result.InvocationCount is >= 0 and <= 1)
            {
                return new AuthorityDecision("DENIED", result.ReasonCode, evaluation.PayloadDigest);
            }

            return new AuthorityDecision("DENIED", "AUTHORITY_UNAVAILABLE", evaluation.PayloadDigest);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return new AuthorityDecision("DENIED", "AUTHORITY_UNAVAILABLE", evaluation.PayloadDigest);
        }
    }

    public async ValueTask<AuthorityDecision> CheckpointAsync(
        GrantCheckpointRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _pythonGateway.CheckpointAsync(request, cancellationToken).ConfigureAwait(false);
            if (result.Allowed && result.ReasonCode == "OK")
            {
                return new AuthorityDecision("ALLOW_EXECUTION_CONTINUE", "OK");
            }

            var denialReason = IsSafeDenialReason(result.ReasonCode)
                ? result.ReasonCode
                : "AUTHORITY_UNAVAILABLE";
            return new AuthorityDecision("DENIED", denialReason);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return new AuthorityDecision("DENIED", "AUTHORITY_UNAVAILABLE");
        }
    }

    private static string ValidateIdempotencyKey(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 128 ||
            !System.Text.RegularExpressions.Regex.IsMatch(
                value,
                "^[A-Za-z0-9][A-Za-z0-9._:@/\\-]{0,127}\\z",
                System.Text.RegularExpressions.RegexOptions.CultureInvariant,
                TimeSpan.FromMilliseconds(100)))
        {
            throw new ArgumentException("invalid idempotency key", nameof(value));
        }

        return value;
    }

    private static bool IsSafeDenialReason(string reason) =>
        reason is "GRANT_ALREADY_CONSUMED" or "GRANT_REVOKED" or "GRANT_EXPIRED" or
            "GRANT_NOT_YET_VALID" or "PAYLOAD_DIGEST_MISMATCH" or "SELF_APPROVAL_FORBIDDEN" or
            "CORRELATION_MISMATCH" or "POLICY_VERSION_MISMATCH" or "OUTSIDE_SCOPE" or
            "APPROVAL_REQUIRED" or "GRANT_NOT_REGISTERED" or "IDEMPOTENCY_CONFLICT";
}
