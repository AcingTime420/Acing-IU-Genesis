# Genesis DeviceTrust — working product slice

Fail-closed device ownership and telemetry service.  
Android/Guardian signals are **software-emulated**. No live hardware attestation.

## What you get

- PostgreSQL + DeviceTrust API via Docker Compose
- Privileged enrollment (`POST /api/trust/devices/enroll`)
- Owner-only telemetry update and read (non-owners receive 404)
- Atomic mutation + success audit
- Health endpoints (`/health/live`, `/health/ready`)

## Run

```bash
cd product/devicetrust
docker compose up --build
```

API: http://127.0.0.1:5080  
Postgres: 127.0.0.1:5432 (devicetrust/devicetrust)

## Demo

Set three JWTs (HS256, issuer `acing-iu`, audience `acing-iu-api`, signing key `dev-only-signing-key-change-in-production-32b`):

- `ADMIN_JWT` — role Admin or Operator, any sub
- `OWNER_JWT` — sub = the enrolled owner
- `OTHER_JWT` — different sub, no privileged role

```bash
export ADMIN_JWT=...
export OWNER_JWT=...
export OTHER_JWT=...
bash demo.sh
```

Expected: enroll 200, owner submit 200, other get 404.

## Production notes

- Replace the dev signing key and database password.
- Reconcile any legacy `owner_user_id` values (see `docs/evidence/devicetrust-ownership-cutover.md`).
- Do not treat scores as hardware-attested.
