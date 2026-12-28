#!/usr/bin/env bash
# Demo the fail-closed DeviceTrust product slice (requires Docker Compose, curl and jq).
set -euo pipefail
umask 077

BASE="${BASE:-http://127.0.0.1:5080}"
: "${OWNER_JWT:?Set OWNER_JWT}" "${OTHER_JWT:?Set OTHER_JWT}" "${ADMIN_JWT:?Set ADMIN_JWT}"
HW="${HW:-DEMO-DEVICE-001}"

command -v jq >/dev/null || { echo "jq is required" >&2; exit 1; }
workdir="$(mktemp -d)"
trap 'rm -rf -- "$workdir"' EXIT

payload="$(jq -cn --arg hw "$HW" '{hwIdentifier:$hw,socModel:"Emulated",selinuxStatus:"Enforcing",bootloaderLocked:true,partitionsUnmodified:true,knoxWarrantyFuseIntact:true,isRooted:false}')"
hw_path="$(jq -rn --arg hw "$HW" '$hw|@uri')"

post_and_expect() {
  local route="$1" token="$2" response="$3" status
  status="$(curl -sS -o "$response" -w '%{http_code}' \
    -H "Authorization: Bearer $token" \
    -H "Content-Type: application/json" \
    --data-binary "$payload" "$BASE$route")"
  if [[ "$status" != 200 ]]; then
    printf 'Expected HTTP 200, received %s for %s\n' "$status" "$route" >&2
    return 1
  fi
  cat "$response"; echo
}

echo "== Health =="
curl -fsS "$BASE/health/live"; echo
curl -fsS "$BASE/health/ready"; echo

echo "== Enroll (admin, expect 200) =="
post_and_expect /api/trust/devices/enroll "$ADMIN_JWT" "$workdir/enroll.json"

echo "== Owner telemetry (expect 200) =="
post_and_expect /api/trust/telemetry/submit "$OWNER_JWT" "$workdir/owner.json"

echo "== Owner lookup (expect 200 and exact hardware identifier) =="
status="$(curl -sS -o "$workdir/lookup.json" -w '%{http_code}' \
  -H "Authorization: Bearer $OWNER_JWT" \
  "$BASE/api/trust/devices/$hw_path")"
if [[ "$status" != 200 ]] || ! jq -e --arg hw "$HW" '.hwIdentifier == $hw' "$workdir/lookup.json" >/dev/null; then
  echo "Owner lookup did not verify the requested device; cannot demonstrate ownership rejection." >&2
  exit 1
fi

echo "== Non-owner get (expect 404) =="
status="$(curl -sS -o "$workdir/other.json" -w '%{http_code}' \
  -H "Authorization: Bearer $OTHER_JWT" \
  "$BASE/api/trust/devices/$hw_path")"
if [[ "$status" != 404 ]]; then
  printf 'Expected HTTP 404, received %s for non-owner lookup\n' "$status" >&2
  exit 1
fi
cat "$workdir/other.json"; echo

echo "Demo complete."
