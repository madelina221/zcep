-- ============================================================
-- Z-CEP Database Schema
-- Zorlu Continuous Exposure Platform
-- Version: 1.0
-- Database: PostgreSQL 15+
-- ============================================================

-- Enable required extensions
CREATE EXTENSION IF NOT EXISTS "uuid-ossp";
CREATE EXTENSION IF NOT EXISTS "pgcrypto";

-- ============================================================
-- ENUM TYPES
-- ============================================================

CREATE TYPE user_role AS ENUM (
    'platform_admin',
    'security_admin', 
    'system_owner',
    'viewer'
);

CREATE TYPE asset_type AS ENUM (
    'web',
    'server',
    'network',
    'database'
);

CREATE TYPE environment_type AS ENUM (
    'prod',
    'staging',
    'test',
    'dev'
);

CREATE TYPE criticality_level AS ENUM (
    'critical',
    'high',
    'medium',
    'low'
);

CREATE TYPE scanner_type AS ENUM (
    'zap',
    'openvas',
    'nmap'
);

CREATE TYPE scan_trigger_type AS ENUM (
    'scheduled',
    'manual',
    'ci_cd'
);

CREATE TYPE scan_status AS ENUM (
    'queued',
    'running',
    'completed',
    'failed',
    'cancelled'
);

CREATE TYPE finding_severity AS ENUM (
    'critical',
    'high',
    'medium',
    'low',
    'info'
);

CREATE TYPE finding_status AS ENUM (
    'new',
    'triaged',
    'assigned',
    'in_progress',
    'fixed',
    'verified',
    'false_positive'
);

CREATE TYPE assignment_status AS ENUM (
    'assigned',
    'in_progress',
    'fixed',
    'verified',
    'escalated'
);

CREATE TYPE assignment_priority AS ENUM (
    'immediate',
    'high',
    'normal',
    'low'
);

CREATE TYPE auth_type AS ENUM (
    'form',
    'json',
    'script',
    'api_key'
);

CREATE TYPE evidence_type AS ENUM (
    'request',
    'response',
    'screenshot',
    'payload'
);

CREATE TYPE notification_channel AS ENUM (
    'email',
    'teams',
    'webhook'
);

CREATE TYPE notification_status AS ENUM (
    'pending',
    'sent',
    'failed'
);

-- ============================================================
-- TABLES
-- ============================================================

-- ------------------------------------------------------------
-- users: Sistem kullanıcıları
-- ------------------------------------------------------------
CREATE TABLE users (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    username VARCHAR(100) NOT NULL UNIQUE,
    email VARCHAR(255) NOT NULL UNIQUE,
    display_name VARCHAR(200) NOT NULL,
    role user_role NOT NULL DEFAULT 'viewer',
    department VARCHAR(100),
    is_active BOOLEAN NOT NULL DEFAULT true,
    last_login TIMESTAMPTZ,
    sso_id VARCHAR(255) UNIQUE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_users_email ON users(email);
CREATE INDEX idx_users_sso_id ON users(sso_id);
CREATE INDEX idx_users_role ON users(role);
CREATE INDEX idx_users_active ON users(is_active) WHERE is_active = true;

COMMENT ON TABLE users IS 'Sistem kullanıcıları ve rolleri';

-- ------------------------------------------------------------
-- auth_configs: Authenticated tarama konfigürasyonları
-- ------------------------------------------------------------
CREATE TABLE auth_configs (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    name VARCHAR(100) NOT NULL,
    auth_type auth_type NOT NULL,
    login_url VARCHAR(500),
    login_indicator VARCHAR(255),
    logout_indicator VARCHAR(255),
    credentials_vault_path VARCHAR(255),
    csrf_token_name VARCHAR(100),
    session_management JSONB,
    is_active BOOLEAN NOT NULL DEFAULT true,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    created_by UUID REFERENCES users(id)
);

CREATE INDEX idx_auth_configs_type ON auth_configs(auth_type);
CREATE INDEX idx_auth_configs_active ON auth_configs(is_active) WHERE is_active = true;

COMMENT ON TABLE auth_configs IS 'ZAP authenticated tarama için auth konfigürasyonları. Credentials Vault''ta saklanır.';

-- ------------------------------------------------------------
-- scan_profiles: Tarama profilleri
-- ------------------------------------------------------------
CREATE TABLE scan_profiles (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    name VARCHAR(100) NOT NULL UNIQUE,
    description TEXT,
    scanner_type scanner_type NOT NULL,
    scan_policy JSONB NOT NULL,
    rate_limit INTEGER,
    max_duration_minutes INTEGER,
    allowed_time_windows JSONB,
    requires_auth BOOLEAN NOT NULL DEFAULT false,
    auth_config_id UUID REFERENCES auth_configs(id),
    is_active BOOLEAN NOT NULL DEFAULT true,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    created_by UUID REFERENCES users(id)
);

CREATE INDEX idx_scan_profiles_scanner ON scan_profiles(scanner_type);
CREATE INDEX idx_scan_profiles_active ON scan_profiles(is_active) WHERE is_active = true;

COMMENT ON TABLE scan_profiles IS 'Scanner-specific tarama konfigürasyon profilleri';

-- ------------------------------------------------------------
-- assets: Taranabilir varlıklar
-- ------------------------------------------------------------
CREATE TABLE assets (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    hostname VARCHAR(255) NOT NULL,
    ip_address INET,
    asset_type asset_type NOT NULL,
    environment environment_type NOT NULL,
    owner_unit VARCHAR(100) NOT NULL,
    owner_team VARCHAR(100),
    owner_email VARCHAR(255) NOT NULL,
    criticality criticality_level NOT NULL,
    internet_exposed BOOLEAN NOT NULL DEFAULT false,
    auth_required BOOLEAN NOT NULL DEFAULT false,
    technology_stack JSONB,
    scan_profile_id UUID REFERENCES scan_profiles(id),
    cmdb_sync_id VARCHAR(100),
    last_scan_date TIMESTAMPTZ,
    next_scheduled_scan TIMESTAMPTZ,
    is_active BOOLEAN NOT NULL DEFAULT true,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    created_by UUID REFERENCES users(id)
);

CREATE INDEX idx_assets_hostname ON assets(hostname);
CREATE INDEX idx_assets_ip ON assets(ip_address);
CREATE INDEX idx_assets_environment ON assets(environment);
CREATE INDEX idx_assets_criticality ON assets(criticality);
CREATE INDEX idx_assets_owner_email ON assets(owner_email);
CREATE INDEX idx_assets_scan_profile ON assets(scan_profile_id);
CREATE INDEX idx_assets_active ON assets(is_active) WHERE is_active = true;
CREATE INDEX idx_assets_tech_stack ON assets USING GIN(technology_stack);

COMMENT ON TABLE assets IS 'Taranabilir varlık envanteri';

-- ------------------------------------------------------------
-- scan_runs: Tarama çalıştırmaları
-- ------------------------------------------------------------
CREATE TABLE scan_runs (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    scan_name VARCHAR(200) NOT NULL,
    scanner_type scanner_type NOT NULL,
    scan_profile_id UUID REFERENCES scan_profiles(id),
    trigger_type scan_trigger_type NOT NULL,
    triggered_by UUID NOT NULL REFERENCES users(id),
    status scan_status NOT NULL DEFAULT 'queued',
    started_at TIMESTAMPTZ,
    completed_at TIMESTAMPTZ,
    target_count INTEGER DEFAULT 0,
    finding_count INTEGER DEFAULT 0,
    new_finding_count INTEGER DEFAULT 0,
    error_message TEXT,
    raw_output_path VARCHAR(500),
    runner_node VARCHAR(100),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_scan_runs_scanner ON scan_runs(scanner_type);
CREATE INDEX idx_scan_runs_status ON scan_runs(status);
CREATE INDEX idx_scan_runs_triggered_by ON scan_runs(triggered_by);
CREATE INDEX idx_scan_runs_started_at ON scan_runs(started_at DESC);
CREATE INDEX idx_scan_runs_profile ON scan_runs(scan_profile_id);

COMMENT ON TABLE scan_runs IS 'Tarama çalıştırma kayıtları';

-- ------------------------------------------------------------
-- scan_targets: Tarama hedefleri
-- ------------------------------------------------------------
CREATE TABLE scan_targets (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    scan_run_id UUID NOT NULL REFERENCES scan_runs(id) ON DELETE CASCADE,
    asset_id UUID NOT NULL REFERENCES assets(id),
    target_url VARCHAR(500),
    status scan_status NOT NULL DEFAULT 'queued',
    started_at TIMESTAMPTZ,
    completed_at TIMESTAMPTZ,
    finding_count INTEGER DEFAULT 0,
    UNIQUE(scan_run_id, asset_id)
);

CREATE INDEX idx_scan_targets_run ON scan_targets(scan_run_id);
CREATE INDEX idx_scan_targets_asset ON scan_targets(asset_id);
CREATE INDEX idx_scan_targets_status ON scan_targets(status);

COMMENT ON TABLE scan_targets IS 'Tarama hedef listesi (many-to-many)';

-- ------------------------------------------------------------
-- findings: Güvenlik bulguları
-- ------------------------------------------------------------
CREATE TABLE findings (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    finding_hash VARCHAR(64) NOT NULL UNIQUE,
    scan_run_id UUID NOT NULL REFERENCES scan_runs(id),
    asset_id UUID NOT NULL REFERENCES assets(id),
    scanner_type scanner_type NOT NULL,
    vulnerability_id VARCHAR(100),
    title VARCHAR(500) NOT NULL,
    description TEXT,
    endpoint VARCHAR(500),
    parameter VARCHAR(200),
    method VARCHAR(10),
    severity finding_severity NOT NULL,
    cvss_score DECIMAL(3,1),
    cvss_vector VARCHAR(100),
    risk_score DECIMAL(4,1),
    status finding_status NOT NULL DEFAULT 'new',
    first_seen_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    last_seen_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    occurrence_count INTEGER NOT NULL DEFAULT 1,
    remediation_hint TEXT,
    ai_analysis JSONB,
    is_active BOOLEAN NOT NULL DEFAULT true,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_findings_asset ON findings(asset_id);
CREATE INDEX idx_findings_scan_run ON findings(scan_run_id);
CREATE INDEX idx_findings_severity ON findings(severity);
CREATE INDEX idx_findings_status ON findings(status);
CREATE INDEX idx_findings_vulnerability ON findings(vulnerability_id);
CREATE INDEX idx_findings_first_seen ON findings(first_seen_at DESC);
CREATE INDEX idx_findings_risk_score ON findings(risk_score DESC);
CREATE INDEX idx_findings_active_critical ON findings(is_active, severity) 
    WHERE is_active = true AND severity IN ('critical', 'high');
CREATE INDEX idx_findings_ai ON findings USING GIN(ai_analysis);

COMMENT ON TABLE findings IS 'Tespit edilen güvenlik açıkları';

-- ------------------------------------------------------------
-- evidences: Bulgu kanıtları
-- ------------------------------------------------------------
CREATE TABLE evidences (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    finding_id UUID NOT NULL REFERENCES findings(id) ON DELETE CASCADE,
    evidence_type evidence_type NOT NULL,
    content TEXT,
    content_path VARCHAR(500),
    metadata JSONB,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_evidences_finding ON evidences(finding_id);
CREATE INDEX idx_evidences_type ON evidences(evidence_type);

COMMENT ON TABLE evidences IS 'Bulgu kanıtları: request, response, screenshot, payload';

-- ------------------------------------------------------------
-- assignments: Bulgu atamaları
-- ------------------------------------------------------------
CREATE TABLE assignments (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    finding_id UUID NOT NULL REFERENCES findings(id),
    assigned_to UUID NOT NULL REFERENCES users(id),
    assigned_by UUID NOT NULL REFERENCES users(id),
    sla_deadline TIMESTAMPTZ NOT NULL,
    priority assignment_priority NOT NULL DEFAULT 'normal',
    status assignment_status NOT NULL DEFAULT 'assigned',
    external_ticket_id VARCHAR(100),
    external_ticket_url VARCHAR(500),
    resolution_notes TEXT,
    resolved_at TIMESTAMPTZ,
    verified_at TIMESTAMPTZ,
    verified_by UUID REFERENCES users(id),
    is_sla_breached BOOLEAN NOT NULL DEFAULT false,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_assignments_finding ON assignments(finding_id);
CREATE INDEX idx_assignments_user ON assignments(assigned_to);
CREATE INDEX idx_assignments_status ON assignments(status);
CREATE INDEX idx_assignments_sla ON assignments(sla_deadline);
CREATE INDEX idx_assignments_sla_breach ON assignments(is_sla_breached) WHERE is_sla_breached = true;

COMMENT ON TABLE assignments IS 'Bulgu atamaları ve SLA takibi';

-- ------------------------------------------------------------
-- assignment_comments: Atama yorumları
-- ------------------------------------------------------------
CREATE TABLE assignment_comments (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    assignment_id UUID NOT NULL REFERENCES assignments(id) ON DELETE CASCADE,
    user_id UUID NOT NULL REFERENCES users(id),
    comment TEXT NOT NULL,
    is_internal BOOLEAN NOT NULL DEFAULT false,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_assignment_comments_assignment ON assignment_comments(assignment_id);

COMMENT ON TABLE assignment_comments IS 'Atama yorumları ve iletişim';

-- ------------------------------------------------------------
-- finding_history: Bulgu durum geçmişi
-- ------------------------------------------------------------
CREATE TABLE finding_history (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    finding_id UUID NOT NULL REFERENCES findings(id) ON DELETE CASCADE,
    user_id UUID REFERENCES users(id),
    old_status finding_status,
    new_status finding_status NOT NULL,
    change_reason TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_finding_history_finding ON finding_history(finding_id);
CREATE INDEX idx_finding_history_created ON finding_history(created_at DESC);

COMMENT ON TABLE finding_history IS 'Bulgu durum değişiklik geçmişi';

-- ------------------------------------------------------------
-- audit_logs: Denetim kayıtları
-- ------------------------------------------------------------
CREATE TABLE audit_logs (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    user_id UUID REFERENCES users(id),
    action VARCHAR(100) NOT NULL,
    entity_type VARCHAR(50) NOT NULL,
    entity_id UUID,
    old_values JSONB,
    new_values JSONB,
    ip_address INET,
    user_agent VARCHAR(500),
    request_id VARCHAR(100),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
) PARTITION BY RANGE (created_at);

-- Create initial partitions for 2026
CREATE TABLE audit_logs_2026_01 PARTITION OF audit_logs
    FOR VALUES FROM ('2026-01-01') TO ('2026-02-01');
CREATE TABLE audit_logs_2026_02 PARTITION OF audit_logs
    FOR VALUES FROM ('2026-02-01') TO ('2026-03-01');
CREATE TABLE audit_logs_2026_03 PARTITION OF audit_logs
    FOR VALUES FROM ('2026-03-01') TO ('2026-04-01');
CREATE TABLE audit_logs_2026_04 PARTITION OF audit_logs
    FOR VALUES FROM ('2026-04-01') TO ('2026-05-01');
CREATE TABLE audit_logs_2026_05 PARTITION OF audit_logs
    FOR VALUES FROM ('2026-05-01') TO ('2026-06-01');
CREATE TABLE audit_logs_2026_06 PARTITION OF audit_logs
    FOR VALUES FROM ('2026-06-01') TO ('2026-07-01');
CREATE TABLE audit_logs_2026_07 PARTITION OF audit_logs
    FOR VALUES FROM ('2026-07-01') TO ('2026-08-01');
CREATE TABLE audit_logs_2026_08 PARTITION OF audit_logs
    FOR VALUES FROM ('2026-08-01') TO ('2026-09-01');
CREATE TABLE audit_logs_2026_09 PARTITION OF audit_logs
    FOR VALUES FROM ('2026-09-01') TO ('2026-10-01');
CREATE TABLE audit_logs_2026_10 PARTITION OF audit_logs
    FOR VALUES FROM ('2026-10-01') TO ('2026-11-01');
CREATE TABLE audit_logs_2026_11 PARTITION OF audit_logs
    FOR VALUES FROM ('2026-11-01') TO ('2026-12-01');
CREATE TABLE audit_logs_2026_12 PARTITION OF audit_logs
    FOR VALUES FROM ('2026-12-01') TO ('2027-01-01');

CREATE INDEX idx_audit_logs_user ON audit_logs(user_id);
CREATE INDEX idx_audit_logs_action ON audit_logs(action);
CREATE INDEX idx_audit_logs_entity ON audit_logs(entity_type, entity_id);
CREATE INDEX idx_audit_logs_created ON audit_logs(created_at DESC);

COMMENT ON TABLE audit_logs IS 'Denetim kayıtları - aylık partition';

-- ------------------------------------------------------------
-- attack_surface_snapshots: Attack surface takibi
-- ------------------------------------------------------------
CREATE TABLE attack_surface_snapshots (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    asset_id UUID NOT NULL REFERENCES assets(id),
    scan_run_id UUID NOT NULL REFERENCES scan_runs(id),
    snapshot_data JSONB NOT NULL,
    endpoint_count INTEGER,
    open_port_count INTEGER,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_attack_surface_asset ON attack_surface_snapshots(asset_id);
CREATE INDEX idx_attack_surface_created ON attack_surface_snapshots(created_at DESC);
CREATE INDEX idx_attack_surface_data ON attack_surface_snapshots USING GIN(snapshot_data);

COMMENT ON TABLE attack_surface_snapshots IS 'Attack surface değişim takibi için snapshot';

-- ------------------------------------------------------------
-- notifications: Bildirim kuyruğu
-- ------------------------------------------------------------
CREATE TABLE notifications (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    notification_type VARCHAR(50) NOT NULL,
    channel notification_channel NOT NULL,
    recipient VARCHAR(255) NOT NULL,
    subject VARCHAR(500),
    body TEXT NOT NULL,
    metadata JSONB,
    status notification_status NOT NULL DEFAULT 'pending',
    retry_count INTEGER NOT NULL DEFAULT 0,
    last_error TEXT,
    sent_at TIMESTAMPTZ,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_notifications_status ON notifications(status) WHERE status = 'pending';
CREATE INDEX idx_notifications_created ON notifications(created_at DESC);

COMMENT ON TABLE notifications IS 'Email, Teams, webhook bildirim kuyruğu';

-- ============================================================
-- TRIGGERS: Auto-update updated_at
-- ============================================================

CREATE OR REPLACE FUNCTION update_updated_at_column()
RETURNS TRIGGER AS $$
BEGIN
    NEW.updated_at = NOW();
    RETURN NEW;
END;
$$ language 'plpgsql';

CREATE TRIGGER update_users_updated_at
    BEFORE UPDATE ON users
    FOR EACH ROW EXECUTE FUNCTION update_updated_at_column();

CREATE TRIGGER update_assets_updated_at
    BEFORE UPDATE ON assets
    FOR EACH ROW EXECUTE FUNCTION update_updated_at_column();

CREATE TRIGGER update_scan_profiles_updated_at
    BEFORE UPDATE ON scan_profiles
    FOR EACH ROW EXECUTE FUNCTION update_updated_at_column();

CREATE TRIGGER update_auth_configs_updated_at
    BEFORE UPDATE ON auth_configs
    FOR EACH ROW EXECUTE FUNCTION update_updated_at_column();

CREATE TRIGGER update_findings_updated_at
    BEFORE UPDATE ON findings
    FOR EACH ROW EXECUTE FUNCTION update_updated_at_column();

CREATE TRIGGER update_assignments_updated_at
    BEFORE UPDATE ON assignments
    FOR EACH ROW EXECUTE FUNCTION update_updated_at_column();

-- ============================================================
-- FUNCTIONS: Risk Score Calculation
-- ============================================================

CREATE OR REPLACE FUNCTION calculate_risk_score(
    p_cvss_score DECIMAL(3,1),
    p_criticality criticality_level,
    p_internet_exposed BOOLEAN
)
RETURNS DECIMAL(4,1) AS $$
DECLARE
    v_criticality_factor DECIMAL(3,2);
    v_exposure_factor DECIMAL(3,2);
    v_raw_score DECIMAL(6,2);
BEGIN
    -- Default CVSS if null
    IF p_cvss_score IS NULL THEN
        p_cvss_score := 5.0;
    END IF;
    
    -- Criticality factor
    v_criticality_factor := CASE p_criticality
        WHEN 'critical' THEN 2.0
        WHEN 'high' THEN 1.5
        WHEN 'medium' THEN 1.0
        WHEN 'low' THEN 0.7
        ELSE 1.0
    END;
    
    -- Exposure factor
    v_exposure_factor := CASE 
        WHEN p_internet_exposed THEN 1.5
        ELSE 1.0
    END;
    
    -- Calculate raw score
    v_raw_score := p_cvss_score * v_criticality_factor * v_exposure_factor;
    
    -- Normalize to 10 scale
    RETURN LEAST(v_raw_score / 3.0 * 10.0, 10.0);
END;
$$ LANGUAGE plpgsql IMMUTABLE;

COMMENT ON FUNCTION calculate_risk_score IS 'CVSS, kritiklik ve exposure ile risk skoru hesaplar (0-10)';

-- ============================================================
-- FUNCTIONS: Finding Hash Generation
-- ============================================================

CREATE OR REPLACE FUNCTION generate_finding_hash(
    p_asset_id UUID,
    p_endpoint VARCHAR(500),
    p_vulnerability_id VARCHAR(100),
    p_parameter VARCHAR(200)
)
RETURNS VARCHAR(64) AS $$
BEGIN
    RETURN encode(
        digest(
            COALESCE(p_asset_id::text, '') || '|' ||
            COALESCE(p_endpoint, '') || '|' ||
            COALESCE(p_vulnerability_id, '') || '|' ||
            COALESCE(p_parameter, ''),
            'sha256'
        ),
        'hex'
    );
END;
$$ LANGUAGE plpgsql IMMUTABLE;

COMMENT ON FUNCTION generate_finding_hash IS 'Bulgu tekilleştirme için hash üretir';

-- ============================================================
-- SEED DATA: Default scan profiles
-- ============================================================

INSERT INTO scan_profiles (id, name, description, scanner_type, scan_policy, rate_limit, max_duration_minutes, is_active)
VALUES
    (uuid_generate_v4(), 'ZAP Baseline', 'Quick spider + passive scan', 'zap', 
     '{"mode": "baseline", "spider_minutes": 5, "ajax_spider": false}', 
     50, 15, true),
    
    (uuid_generate_v4(), 'ZAP Full Scan', 'Full spider + active scan (safe)', 'zap',
     '{"mode": "full", "spider_minutes": 10, "ajax_spider": true, "active_scan": true, "policy": "safe"}',
     20, 60, true),
    
    (uuid_generate_v4(), 'ZAP API Scan', 'OpenAPI/GraphQL scanning', 'zap',
     '{"mode": "api", "api_type": "openapi", "active_scan": true}',
     30, 30, true),
    
    (uuid_generate_v4(), 'OpenVAS Discovery', 'Quick host discovery', 'openvas',
     '{"config": "discovery", "nvt_selection": "default"}',
     NULL, 30, true),
    
    (uuid_generate_v4(), 'OpenVAS Full and Fast', 'Standard vulnerability scan', 'openvas',
     '{"config": "full_and_fast", "nvt_selection": "all"}',
     NULL, 120, true),
    
    (uuid_generate_v4(), 'Nmap Quick', 'Top 1000 ports', 'nmap',
     '{"flags": ["-sS", "-sV", "-T4", "--top-ports", "1000"]}',
     NULL, 10, true),
    
    (uuid_generate_v4(), 'Nmap Full', 'All 65535 ports', 'nmap',
     '{"flags": ["-sS", "-sV", "-p-", "-T3"]}',
     NULL, 60, true);

-- ============================================================
-- VIEWS: Dashboard queries
-- ============================================================

CREATE OR REPLACE VIEW v_active_critical_findings AS
SELECT 
    f.id,
    f.title,
    f.severity,
    f.risk_score,
    f.status,
    f.first_seen_at,
    a.hostname,
    a.environment,
    a.criticality,
    a.owner_email
FROM findings f
JOIN assets a ON f.asset_id = a.id
WHERE f.is_active = true
  AND f.severity IN ('critical', 'high')
  AND f.status NOT IN ('fixed', 'verified', 'false_positive')
ORDER BY f.risk_score DESC;

COMMENT ON VIEW v_active_critical_findings IS 'Aktif kritik ve yüksek seviye bulgular';

CREATE OR REPLACE VIEW v_asset_risk_summary AS
SELECT 
    a.id,
    a.hostname,
    a.environment,
    a.criticality,
    a.owner_email,
    COUNT(f.id) FILTER (WHERE f.severity = 'critical') as critical_count,
    COUNT(f.id) FILTER (WHERE f.severity = 'high') as high_count,
    COUNT(f.id) FILTER (WHERE f.severity = 'medium') as medium_count,
    COUNT(f.id) FILTER (WHERE f.severity = 'low') as low_count,
    MAX(f.risk_score) as max_risk_score,
    a.last_scan_date
FROM assets a
LEFT JOIN findings f ON a.id = f.asset_id 
    AND f.is_active = true 
    AND f.status NOT IN ('fixed', 'verified', 'false_positive')
WHERE a.is_active = true
GROUP BY a.id
ORDER BY MAX(f.risk_score) DESC NULLS LAST;

COMMENT ON VIEW v_asset_risk_summary IS 'Asset bazlı risk özeti';

CREATE OR REPLACE VIEW v_sla_breaches AS
SELECT 
    asg.id,
    f.title,
    f.severity,
    a.hostname,
    u.display_name as assigned_to,
    asg.sla_deadline,
    asg.created_at as assigned_at,
    NOW() - asg.sla_deadline as breach_duration
FROM assignments asg
JOIN findings f ON asg.finding_id = f.id
JOIN assets a ON f.asset_id = a.id
JOIN users u ON asg.assigned_to = u.id
WHERE asg.is_sla_breached = true
  AND asg.status NOT IN ('fixed', 'verified')
ORDER BY asg.sla_deadline ASC;

COMMENT ON VIEW v_sla_breaches IS 'SLA ihlali olan açık atamalar';

-- ============================================================
-- GRANTS (adjust roles as needed)
-- ============================================================

-- Create application role
-- CREATE ROLE zcep_app WITH LOGIN PASSWORD 'CHANGE_ME';
-- GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO zcep_app;
-- GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO zcep_app;

-- Create readonly role for reporting
-- CREATE ROLE zcep_readonly WITH LOGIN PASSWORD 'CHANGE_ME';
-- GRANT SELECT ON ALL TABLES IN SCHEMA public TO zcep_readonly;
-- GRANT SELECT ON v_active_critical_findings, v_asset_risk_summary, v_sla_breaches TO zcep_readonly;

-- ============================================================
-- END OF SCHEMA
-- ============================================================
