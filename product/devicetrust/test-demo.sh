#!/usr/bin/env bash
# Offline regression test: synthetic JWT placeholders and mock curl only.
set -euo pipefail
here="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
sandbox="$(mktemp -d)"
trap 'rm -rf -- "$sandbox"' EXIT
mkdir "$sandbox/bin" "$sandbox/tmp"
export TMPDIR="$sandbox/tmp"
export HW='DEMO"\#?'
export MOCK_ENCODED="$(jq -rn --arg hw "$HW" '$hw|@uri')"
export MOCK_BAD_STATUS=0
export ADMIN_JWT=test-admin OWNER_JWT=test-owner OTHER_JWT=test-other
cat > "$sandbox/bin/curl" <<'MOCK'
#!/usr/bin/env bash
set -euo pipefail
out= token= data= url=
while (( $# )); do
  case "$1" in
    -o) out="$2"; shift 2;;
    -w) shift 2;;
    -H) [[ "$2" != "Authorization: Bearer "* ]] || token="${2#Authorization: Bearer }"; shift 2;;
    --data-binary) data="$2"; shift 2;;
    -*) shift;;
    *) url="$1"; shift;;
  esac
done
if [[ "$url" == */health/* ]]; then printf 'healthy'; exit 0; fi
[[ -n "$out" && "$out" == "$TMPDIR/"* && ! -L "$out" ]]
[[ "$(stat -c %a "$(dirname -- "$out")")" == 700 ]]
if [[ "$url" == */enroll || "$url" == */submit ]]; then
  jq -e --arg hw "$HW" '.hwIdentifier == $hw' <<<"$data" >/dev/null
  printf '{}' > "$out"
  printf '200'
else
  [[ "$url" == */devices/"$MOCK_ENCODED" ]]
  if [[ "$token" == "$OWNER_JWT" ]]; then
    jq -cn --arg hw "$HW" '{hwIdentifier:$hw}' > "$out"
    printf '200'
  elif [[ "$token" == "$OTHER_JWT" ]]; then
    printf '{}' > "$out"
    if [[ "$MOCK_BAD_STATUS" == 1 ]]; then printf '200'; else printf '404'; fi
  else
    exit 1
  fi
fi
MOCK
chmod +x "$sandbox/bin/curl"
export PATH="$sandbox/bin:$PATH"
bash "$here/demo.sh" > "$sandbox/pass.log"
grep -q 'Demo complete.' "$sandbox/pass.log"
[[ -z "$(find "$TMPDIR" -mindepth 1 -print -quit)" ]]
export MOCK_BAD_STATUS=1
if bash "$here/demo.sh" > "$sandbox/fail.log" 2>&1; then
  echo "Unexpected non-owner success was not rejected" >&2; exit 1
fi
grep -q 'Expected HTTP 404, received 200' "$sandbox/fail.log"
[[ -z "$(find "$TMPDIR" -mindepth 1 -print -quit)" ]]
echo "Demo regression checks passed."
