"""Cross-check the shared authority fixtures against the Python Gateway."""

from tests.fixtures.authority.python_parity_runner import run_python_golden_suite


def test_golden_authority_fixtures_match_expected_decisions():
    report = run_python_golden_suite()
    assert report["payloadDigest"] == report["proposalBPayloadDigest"]
    assert report["results"]["TC-DRF-01"]["decision"] == "ALLOW_GRANT_EVALUATION"

    expected = {
        "TC-DRF-02": "PAYLOAD_DIGEST_MISMATCH",
        "TC-AUTH-01": "SELF_APPROVAL_FORBIDDEN",
        "TC-EXP-01": "GRANT_EXPIRED",
        "TC-REV-01": "GRANT_REVOKED",
    }
    for test_id, reason in expected.items():
        result = report["results"][test_id]
        assert result["decision"] == "DENIED"
        assert result["reasonCode"] == reason
        assert result["failClosed"] is True
        assert result["dispatchCount"] == 0
        assert result["audit"]["testId"] == test_id
        assert result["audit"]["rawIdentifiersRedacted"] is True

    replay = report["results"]["TC-RPL-01"]
    assert replay["firstAttemptDecision"] == "APPROVED_FOR_EXECUTION"
    assert replay["firstAttemptInvocationCount"] == 1
    assert replay["secondAttemptDecision"] == "DENIED"
    assert replay["secondAttemptReasonCode"] == "GRANT_ALREADY_CONSUMED"
    assert replay["audit"]["testId"] == "TC-RPL-01"
