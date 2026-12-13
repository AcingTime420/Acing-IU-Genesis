#!/usr/bin/env bash
# Deprecated legacy firmware metadata validator.
#
# A self-declared JSON manifest cannot establish firmware authenticity, device
# state, Samsung Knox status, hardware attestation, or CTIA certification.
# This wrapper is intentionally fail-closed and performs no file, device,
# USB, network, flashing, or privileged operations.
#
# Exit code 2 means verification was not performed.

set -euo pipefail

echo "======================================================================"
echo " ACING IU — LEGACY FIRMWARE METADATA VALIDATOR (DISABLED)"
echo "======================================================================"
echo "STATUS: NOT_VERIFIED"
echo "Self-declared metadata cannot prove firmware integrity or CTIA compliance."
if [[ $# -gt 0 ]]; then
  echo "A manifest path was supplied, but it was not read or modified."
fi
echo "No device, USB, network, firmware-flashing, or privileged operation was performed."
echo "Use an authorized read-only measurement workflow and authenticated reference data."
echo "======================================================================"
exit 2
