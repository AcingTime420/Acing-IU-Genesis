using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using AcingIU.HumanAuthority;
using Xunit;

namespace AcingIU.HumanAuthority.UnitTests;

public sealed class GoldenAuthorityFixtureTests
{
    private static JsonDocument LoadFixtures() =>
        JsonDocument.Parse(File.ReadAllBytes(Path.Combine(
            AppContext.BaseDirectory, "fixtures", "golden-authority-fixtures.json")));

    private static JsonDocument LoadPythonReport()
    {
        var reportPath = Environment.GetEnvironmentVariable("GENESIS_PYTHON_PARITY_REPORT");
        if (string.IsNullOrWhiteSpace(reportPath) || !File.Exists(reportPath))
        {
            throw new InvalidOperationException(
                "Run scripts/run-authority-golden-parity.ps1 to generate the Python parity report first.");
        }

        return JsonDocument.Parse(File.ReadAllBytes(reportPath));
    }

    private static JsonElement Fixture(JsonDocument document, string testId) =>
        document.RootElement.GetProperty("fixtures").EnumerateArray()
            .Single(item => item.GetProperty("testId").GetString() == testId);

    private static JsonObject ProposalFor(JsonDocument fixtures, JsonElement fixture, string testId)
    {
        var source = testId == "TC-DRF-02"
            ? fixture.GetProperty("mutatedProposal")
            : Fixture(fixtures, "TC-DRF-01").GetProperty("proposalA");

        var proposal = JsonNode.Parse(source.GetRawText())!.AsObject();
        if (testId != "TC-DRF-01" && testId != "TC-DRF-02")
        {
            proposal["correlationId"] = "corr-" + testId.ToLowerInvariant();
        }

        if (testId == "TC-DRF-01")
        {
            proposal["clientHints"] = new JsonObject
            {
                ["locale"] = "en-US",
                ["source"] = "test"
            };
        }

        return proposal;
    }

    private static JsonObject GrantFor(
        JsonElement rawGrant,
        JsonObject proposal,
        string baselineDigest)
    {
        var proposalAgentId = proposal["agentId"]!.GetValue<string>();
        if (rawGrant.GetProperty("agentId").GetString() != proposalAgentId)
        {
            throw new InvalidOperationException("Fixture grant agentId differs from proposal.");
        }

        var maxInvocations = rawGrant.GetProperty("maxInvocations").GetInt32();
        if (maxInvocations != proposal["scope"]!["maxInvocations"]!.GetValue<int>())
        {
            throw new InvalidOperationException("Fixture maxInvocations differs from proposal scope.");
        }

        if (rawGrant.GetProperty("invocationCount").GetInt32() != 0)
        {
            throw new InvalidOperationException("Golden fixture must begin with invocationCount zero.");
        }

        var revocationState = rawGrant.GetProperty("revocationState").GetString();
        if (revocationState == "REVOKED")
        {
            _ = DateTimeOffset.ParseExact(
                rawGrant.GetProperty("revokedAt").GetString()!,
                "yyyy-MM-dd'T'HH:mm:ss'Z'",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
            if (string.IsNullOrWhiteSpace(rawGrant.GetProperty("revokedBy").GetString()))
            {
                throw new InvalidOperationException("revokedBy must be present.");
            }
        }
        else if (rawGrant.TryGetProperty("revokedAt", out _) || rawGrant.TryGetProperty("revokedBy", out _))
        {
            throw new InvalidOperationException("Active fixture cannot carry revocation metadata.");
        }

        var payloadDigest = rawGrant.GetProperty("payloadDigest").GetString();
        if (payloadDigest != "expected_canonical_sha256_for_proposalA")
        {
            throw new InvalidOperationException("Unexpected fixture digest token.");
        }

        return new JsonObject
        {
            ["grantId"] = rawGrant.GetProperty("grantId").GetString(),
            ["correlationId"] = proposal["correlationId"]!.GetValue<string>(),
            ["approverId"] = rawGrant.GetProperty("approverId").GetString(),
            ["payloadDigest"] = baselineDigest,
            ["policyVersion"] = proposal["policyVersion"]!.GetValue<string>(),
            ["scope"] = JsonNode.Parse(proposal["scope"]!.ToJsonString()),
            ["decision"] = rawGrant.GetProperty("decision").GetString(),
            ["revocationState"] = revocationState,
            ["issuedAt"] = rawGrant.GetProperty("issuedAt").GetString(),
            ["expiresAt"] = rawGrant.GetProperty("expiresAt").GetString()
        };
    }

    private static DateTimeOffset ReferenceNow(JsonElement fixture) =>
        DateTimeOffset.ParseExact(
            fixture.GetProperty("referenceNow").GetString()!,
            "yyyy-MM-dd'T'HH:mm:ss'Z'",
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

    [Fact]
    public void CanonicalDigestMatchesPythonAndIgnoresNonAuthorizingMetadata()
    {
        using var fixtures = LoadFixtures();
        using var python = LoadPythonReport();
        var fixture = Fixture(fixtures, "TC-DRF-01");
        var proposalA = ProposalFor(fixtures, fixture, "TC-DRF-01");
        var proposalB = JsonNode.Parse(fixture.GetProperty("proposalBKeyReordered").GetRawText())!.AsObject();
        proposalB["clientHints"] = new JsonObject { ["locale"] = "fr-FR", ["source"] = "test" };

        var digestA = AuthorityCanonicalizer.ComputePayloadDigest(
            JsonSerializer.SerializeToUtf8Bytes(proposalA));
        var digestB = AuthorityCanonicalizer.ComputePayloadDigest(
            JsonSerializer.SerializeToUtf8Bytes(proposalB));
        var pythonDigest = python.RootElement.GetProperty("payloadDigest").GetString();

        Assert.Equal(pythonDigest, digestA);
        Assert.Equal(digestA, digestB);
        Assert.Matches("^[a-f0-9]{64}$", digestA);
    }

    [Theory]
    [InlineData("TC-DRF-02", "PAYLOAD_DIGEST_MISMATCH")]
    [InlineData("TC-AUTH-01", "SELF_APPROVAL_FORBIDDEN")]
    [InlineData("TC-EXP-01", "GRANT_EXPIRED")]
    [InlineData("TC-REV-01", "GRANT_REVOKED")]
    public void StatelessGrantDecisionsMatchPythonGatewayFixtures(string testId, string expectedReason)
    {
        using var fixtures = LoadFixtures();
        using var python = LoadPythonReport();
        var fixture = Fixture(fixtures, testId);
        var baselineDigest = python.RootElement.GetProperty("payloadDigest").GetString()!;
        var proposal = ProposalFor(fixtures, fixture, testId);
        var rawGrant = fixture.GetProperty("grant");
        var grant = GrantFor(rawGrant, proposal, baselineDigest);
        var verifier = new HumanAuthorityContractVerifier();

        var result = verifier.Evaluate(
            JsonSerializer.SerializeToUtf8Bytes(proposal),
            JsonSerializer.SerializeToUtf8Bytes(grant),
            ReferenceNow(fixture));

        var pythonResult = python.RootElement.GetProperty("results").GetProperty(testId);
        Assert.Equal("DENIED", result.Decision);
        Assert.Equal(expectedReason, result.ReasonCode);
        Assert.Equal(pythonResult.GetProperty("decision").GetString(), result.Decision);
        Assert.Equal(pythonResult.GetProperty("reasonCode").GetString(), result.ReasonCode);
        Assert.Equal(0, pythonResult.GetProperty("dispatchCount").GetInt32());
        Assert.True(pythonResult.GetProperty("failClosed").GetBoolean());
        Assert.True(pythonResult.GetProperty("audit").GetProperty("rawIdentifiersRedacted").GetBoolean());
        Assert.Equal(testId, pythonResult.GetProperty("audit").GetProperty("testId").GetString());
    }

    [Fact]
    public async Task SingleUseClaimIsDelegatedAndMatchesPythonGatewayOutcome()
    {
        using var fixtures = LoadFixtures();
        using var python = LoadPythonReport();
        var fixture = Fixture(fixtures, "TC-RPL-01");
        var baselineDigest = python.RootElement.GetProperty("payloadDigest").GetString()!;
        var proposal = ProposalFor(fixtures, fixture, "TC-RPL-01");
        var rawGrant = fixture.GetProperty("grantBeforeFirstClaim");
        var grant = GrantFor(rawGrant, proposal, baselineDigest);
        var proposalBytes = JsonSerializer.SerializeToUtf8Bytes(proposal);
        var grantBytes = JsonSerializer.SerializeToUtf8Bytes(grant);
        var lifecycle = new TestOnlySingleUsePythonGatewayFake();
        var service = new HumanAuthorityService(new HumanAuthorityContractVerifier(), lifecycle);

        var first = await service.EvaluateAndClaimAsync(
            proposalBytes, grantBytes, ReferenceNow(fixture), "golden-replay-key");
        var second = await service.EvaluateAndClaimAsync(
            proposalBytes, grantBytes, ReferenceNow(fixture), "golden-replay-key");

        var pythonResult = python.RootElement.GetProperty("results").GetProperty("TC-RPL-01");
        Assert.Equal(pythonResult.GetProperty("firstAttemptDecision").GetString(), first.Decision);
        Assert.Equal("OK", first.ReasonCode);
        Assert.Equal(pythonResult.GetProperty("secondAttemptDecision").GetString(), second.Decision);
        Assert.Equal(
            pythonResult.GetProperty("secondAttemptReasonCode").GetString(),
            second.ReasonCode);
        Assert.Equal(2, lifecycle.ClaimCalls);
        Assert.True(pythonResult.GetProperty("audit").GetProperty("rawIdentifiersRedacted").GetBoolean());
    }

    [Fact]
    public void CanonicalizerRejectsIdentifierWithTrailingNewline()
    {
        using var fixtures = LoadFixtures();
        var fixture = Fixture(fixtures, "TC-DRF-01");
        var proposal = ProposalFor(fixtures, fixture, "TC-DRF-01");
        proposal["agentId"] = "agent-ops-01\\n";

        Assert.Throws<AuthorityContractException>(() =>
            AuthorityCanonicalizer.ComputePayloadDigest(JsonSerializer.SerializeToUtf8Bytes(proposal)));
    }

    [Fact]
    public async Task InvalidIdempotencyKeyIsRejectedBeforeGatewayClaim()
    {
        using var fixtures = LoadFixtures();
        using var python = LoadPythonReport();
        var fixture = Fixture(fixtures, "TC-RPL-01");
        var baselineDigest = python.RootElement.GetProperty("payloadDigest").GetString()!;
        var proposal = ProposalFor(fixtures, fixture, "TC-RPL-01");
        var grant = GrantFor(fixture.GetProperty("grantBeforeFirstClaim"), proposal, baselineDigest);
        var lifecycle = new TestOnlySingleUsePythonGatewayFake();
        var service = new HumanAuthorityService(new HumanAuthorityContractVerifier(), lifecycle);

        var result = await service.EvaluateAndClaimAsync(
            JsonSerializer.SerializeToUtf8Bytes(proposal),
            JsonSerializer.SerializeToUtf8Bytes(grant),
            ReferenceNow(fixture),
            "invalid-key\\n");

        Assert.Equal("DENIED", result.Decision);
        Assert.Equal("INVALID_REQUEST", result.ReasonCode);
        Assert.Equal(0, lifecycle.ClaimCalls);
    }

    [Fact]
    public void InvalidPayloadIsDeniedWithoutThrowingAcrossVerifierBoundary()
    {
        var verifier = new HumanAuthorityContractVerifier();
        var result = verifier.Evaluate(
            "{\"subjectId\":\"x\",\"agentId\":\"a\"}"u8.ToArray(),
            "{}"u8.ToArray(),
            DateTimeOffset.Parse("2026-12-15T20:00:00Z", CultureInfo.InvariantCulture));

        Assert.Equal("DENIED", result.Decision);
        Assert.Equal("INVALID_REQUEST", result.ReasonCode);
    }

    private sealed class TestOnlySingleUsePythonGatewayFake : IPythonAuthorityGatewayClient
    {
        private readonly ConcurrentDictionary<string, byte> _claimed = new(StringComparer.Ordinal);

        public int ClaimCalls { get; private set; }

        public ValueTask<GrantClaimResult> ClaimAsync(
            GrantClaimRequest request,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ClaimCalls++;
            var firstClaim = _claimed.TryAdd(request.GrantId, 0);
            return ValueTask.FromResult(firstClaim
                ? new GrantClaimResult("APPROVED_FOR_EXECUTION", "OK", 1)
                : new GrantClaimResult("DENIED", "GRANT_ALREADY_CONSUMED", 1));
        }

        public ValueTask<GrantCheckpointResult> CheckpointAsync(
            GrantCheckpointRequest request,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return ValueTask.FromResult(new GrantCheckpointResult(true, "OK"));
        }
    }
}
