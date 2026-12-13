"""Regression tests for disabled legacy firmware metadata validators."""
from __future__ import annotations

import subprocess
import sys
import tempfile
import unittest
from pathlib import Path


REPO_ROOT = Path(__file__).resolve().parents[2]
PYTHON_VALIDATOR = REPO_ROOT / "acing-iu" / "scripts" / "validate_firmware_ctia.py"
SHELL_VALIDATOR = REPO_ROOT / "scripts" / "validate-firmware-metadata.sh"


class LegacyFirmwareValidatorTests(unittest.TestCase):
    def assert_not_a_positive_verification(self, output: str) -> None:
        self.assertIn("STATUS: NOT_VERIFIED", output)
        forbidden = (
            "VERIFICATION STATUS: PASSED",
            "COMPLIANCE VERIFICATION: PASSED",
            "FIRMWARE INTEGRITY: VERIFIED",
            "CTIA COMPLIANT",
            "KNOX CERTIFIED",
        )
        for phrase in forbidden:
            self.assertNotIn(phrase, output.upper())

    def test_python_validator_fails_closed_without_manifest(self) -> None:
        result = subprocess.run(
            [sys.executable, str(PYTHON_VALIDATOR)],
            cwd=REPO_ROOT,
            text=True,
            capture_output=True,
            check=False,
        )
        self.assertEqual(result.returncode, 2, result.stdout + result.stderr)
        self.assert_not_a_positive_verification(result.stdout)

    def test_python_validator_does_not_read_or_create_supplied_manifest(self) -> None:
        with tempfile.TemporaryDirectory() as directory:
            manifest = Path(directory) / "synthetic-manifest.json"
            result = subprocess.run(
                [sys.executable, str(PYTHON_VALIDATOR), str(manifest)],
                cwd=REPO_ROOT,
                text=True,
                capture_output=True,
                check=False,
            )
            self.assertEqual(result.returncode, 2, result.stdout + result.stderr)
            self.assert_not_a_positive_verification(result.stdout)
            self.assertIn("was not read or modified", result.stdout)
            self.assertFalse(manifest.exists())

    def test_python_validator_does_not_trust_forged_metadata(self) -> None:
        with tempfile.TemporaryDirectory() as directory:
            manifest = Path(directory) / "forged.json"
            manifest.write_text(
                '{"device_model":"SM-S938U","knox_warranty_void":0,'
                '"bootloader_status":"Locked","tima_rkp_active":true,'
                '"partition_hashes":{"AP":"' + ("a" * 64) + '"}}',
                encoding="utf-8",
            )
            result = subprocess.run(
                [sys.executable, str(PYTHON_VALIDATOR), str(manifest)],
                cwd=REPO_ROOT,
                text=True,
                capture_output=True,
                check=False,
            )
            self.assertEqual(result.returncode, 2, result.stdout + result.stderr)
            self.assert_not_a_positive_verification(result.stdout)
            self.assertIn("was not read or modified", result.stdout)

    def test_shell_validator_fails_closed_and_does_not_create_manifest(self) -> None:
        with tempfile.TemporaryDirectory() as directory:
            manifest = Path(directory) / "missing-manifest.json"
            result = subprocess.run(
                ["bash", str(SHELL_VALIDATOR), str(manifest)],
                cwd=REPO_ROOT,
                text=True,
                capture_output=True,
                check=False,
            )
            self.assertEqual(result.returncode, 2, result.stdout + result.stderr)
            self.assert_not_a_positive_verification(result.stdout)
            self.assertIn("was supplied, but it was not read or modified", result.stdout)
            self.assertFalse(manifest.exists())

    def test_shell_validator_never_creates_default_manifest(self) -> None:
        with tempfile.TemporaryDirectory() as directory:
            result = subprocess.run(
                ["bash", str(SHELL_VALIDATOR)],
                cwd=directory,
                text=True,
                capture_output=True,
                check=False,
            )
            self.assertEqual(result.returncode, 2, result.stdout + result.stderr)
            self.assert_not_a_positive_verification(result.stdout)
            self.assertFalse((Path(directory) / "s938u_verizon_manifest.json").exists())


if __name__ == "__main__":
    unittest.main()
