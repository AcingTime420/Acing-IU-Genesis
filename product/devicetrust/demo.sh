#!/usr/bin/env bash
# Demo the fail-closed DeviceTrust product slice.
# Requires: docker compose up, and a JWT with sub + role claims.
# Generate tokens with the included generate-token helper or any HS256 issuer.
set -euo pipefail

BASE="${BASE:-http://127.0.0.1:5080}"
OWNER_JWT="${OWNER_JWT:?Set OWNER_JWT}"
OTHER_JWT="${OTHER_JWT:?Set OTHER_JWT}"
ADMIN_JWT="${ADMIN_JWT:?Set ADMIN_JWT}"
HW="${HW:-DEMO-DEVICE-001}"

echo "== Health =="
curl -fsS "$BASE/health/live" && echo
curl -fsS "$BASE/health/ready" && echo

echo "== Enroll (admin) =="
curl -sS -o /tmp/enroll.json -w "%{http_code}\n" \
  -H "Authorization: Bearer $ADMIN_JWT" \
  -H "Content-Type: application/json" \
  -d "{\"hwIdentifier\":\"$HW\",\"socModel\":\"Emulated\",\"selinuxStatus\":\"Enforcing\",\"bootloaderLocked\":true,\"partitionsUnmodified\":true,\"knoxWarrantyFuseIntact\":true,\"isRooted\":false}" \
  "$BASE/api/trust/devices/enroll"
cat /tmp/enroll.json; echo

echo "== Owner telemetry (expect 200) =="
curl -sS -o /tmp/owner.json -w "%{http_code}\n" \
  -H "Authorization: Bearer $OWNER_JWT" \
  -H "Content-Type: application/json" \
  -d "{\"hwIdentifier\":\"$HW\",\"socModel\":\"Emulated\",\"selinuxStatus\":\"Enforcing\",\"bootloaderLocked\":true,\"partitionsUnmodified\":true,\"knoxWarrantyFuseIntact\":true,\"isRooted\":false}" \
  "$BASE/api/trust/telemetry/submit"
cat /tmp/owner.json; echo

echo "== Non-owner get (expect 404) =="
curl -sS -o /tmp/other.json -w "%{http_code}\n" \
  -H "Authorization: Bearer $OTHER_JWT" \
  "$BASE/api/trust/devices/$HW"
cat /tmp/other.json; echo

echo "Demo complete."
