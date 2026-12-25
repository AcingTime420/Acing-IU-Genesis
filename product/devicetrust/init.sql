CREATE EXTENSION IF NOT EXISTS pgcrypto;

CREATE TABLE IF NOT EXISTS registered_devices (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    hw_identifier TEXT UNIQUE NOT NULL,
    soc_model TEXT,
    trust_score INT,
    selinux_status TEXT,
    knox_warranty_fuse_blown BOOLEAN,
    owner_user_id UUID,
    last_seen_at TIMESTAMPTZ,
    updated_at TIMESTAMPTZ
);

CREATE TABLE IF NOT EXISTS security_audit_logs (
    id BIGSERIAL PRIMARY KEY,
    event_type TEXT,
    severity TEXT,
    actor TEXT,
    resource_accessed TEXT,
    payload JSONB,
    trace_id TEXT,
    created_at TIMESTAMPTZ DEFAULT now()
);

CREATE TABLE IF NOT EXISTS policy_configurations (
    policy_key TEXT PRIMARY KEY,
    policy_value JSONB
);

INSERT INTO policy_configurations (policy_key, policy_value)
VALUES ('trust.score.threshold', '{"minimum": 70}'::jsonb)
ON CONFLICT (policy_key) DO NOTHING;
