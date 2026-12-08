#!/usr/bin/env bash
# Disposable image checks: liveness/readiness and missing/invalid-token rejection.
# This does not establish authenticated business-flow or database-schema correctness.
set -euo pipefail
task_prefix="genesis-smoke-${GITHUB_RUN_ID:-local}-${GITHUB_RUN_ATTEMPT:-1}-$$"
task_network="${task_prefix}-network"
task_env="$(mktemp)"
chmod 600 "$task_env"
cleanup() {
  local result=$?
  trap - EXIT
  for service in identity trust redis postgres; do
    if (( result != 0 )); then docker logs "${task_prefix}-${service}" 2>&1 || true; fi
    docker rm -f "${task_prefix}-${service}" >/dev/null 2>&1 || true
  done
  docker network rm "$task_network" >/dev/null 2>&1 || true
  rm -f "$task_env"
  exit "$result"
}
trap cleanup EXIT
task_password="$(openssl rand -hex 24)"
{
  printf 'Jwt__SigningKey=%s\n' "$(openssl rand -hex 32)"
  printf 'Jwt__Issuer=acing-iu\nJwt__Audience=acing-iu-api\n'
  printf 'ConnectionStrings__Default=Host=postgres;Database=smoke;Username=smoke;Password=%s;Timeout=5\n' "$task_password"
  printf 'Redis__Connection=redis:6379,abortConnect=false\n'
  printf 'Mfa__SecretProtection__ActiveKeyId=smoke\n'
  printf 'Mfa__SecretProtection__Keys__smoke=%s\n' "$(openssl rand -base64 32)"
} > "$task_env"
docker network create "$task_network" >/dev/null
docker run -d --name "${task_prefix}-postgres" --network "$task_network" --network-alias postgres \
  -e POSTGRES_USER=smoke -e POSTGRES_DB=smoke -e POSTGRES_PASSWORD="$task_password" postgres:17-alpine >/dev/null
docker run -d --name "${task_prefix}-redis" --network "$task_network" --network-alias redis redis:7-alpine >/dev/null
for attempt in {1..30}; do
  if docker exec "${task_prefix}-postgres" pg_isready -U smoke -d smoke >/dev/null 2>&1 && \
     docker exec "${task_prefix}-redis" redis-cli ping | grep -qx PONG; then break; fi
  if (( attempt == 30 )); then echo 'Infrastructure readiness timed out' >&2; exit 1; fi
  sleep 2
done
docker run -d --name "${task_prefix}-identity" --network "$task_network" --env-file "$task_env" \
  -p 127.0.0.1::8080 acing-identity:ci >/dev/null
docker run -d --name "${task_prefix}-trust" --network "$task_network" --env-file "$task_env" \
  -p 127.0.0.1::8081 acing-device-trust:ci >/dev/null
for service in identity trust; do
  if [[ "$service" == identity ]]; then task_container_port=8080; else task_container_port=8081; fi
  task_port="$(docker inspect --format "{{(index (index .NetworkSettings.Ports \"${task_container_port}/tcp\") 0).HostPort}}" "${task_prefix}-${service}")"
  task_url="http://127.0.0.1:${task_port}"
  curl --fail --silent --show-error --retry 20 --retry-delay 2 --retry-all-errors --retry-max-time 60 \
    --max-time 10 "${task_url}/health/live" >/dev/null
  curl --fail --silent --show-error --max-time 15 "${task_url}/health/ready" >/dev/null
  if [[ "$service" == identity ]]; then task_path='/api/auth/me'; else task_path='/api/trust/devices'; fi
  for token in absent invalid; do
    task_args=()
    if [[ "$token" == invalid ]]; then task_args=(-H 'Authorization: Bearer invalid-smoke-token'); fi
    task_status="$(curl --silent --show-error --max-time 10 -o /dev/null -w '%{http_code}' \
      "${task_args[@]}" "${task_url}${task_path}")"
    if [[ "$task_status" != 401 ]]; then
      printf '%s %s token: expected 401, observed %s\n' "$service" "$token" "$task_status" >&2
      exit 1
    fi
  done
  printf '%s: liveness, readiness and both authentication denials passed\n' "$service"
done
