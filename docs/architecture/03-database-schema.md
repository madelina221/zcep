# Z-CEP: Veritabanı Şeması

> **Versiyon**: 1.0  
> **Tarih**: 2026-01-08  
> **Veritabanı**: PostgreSQL 15+

---

## 1. ER Diyagramı

```mermaid
erDiagram
    USERS ||--o{ AUDIT_LOGS : creates
    USERS ||--o{ ASSIGNMENTS : assigned_to
    USERS ||--o{ SCAN_RUNS : triggered_by
    
    ASSETS ||--o{ SCAN_TARGETS : included_in
    ASSETS ||--|| SCAN_PROFILES : uses
    ASSETS ||--o{ FINDINGS : has
    
    SCAN_PROFILES ||--o{ ASSETS : applied_to
    SCAN_PROFILES ||--o{ SCAN_RUNS : uses
    
    SCAN_RUNS ||--o{ SCAN_TARGETS : contains
    SCAN_RUNS ||--o{ FINDINGS : produces
    
    FINDINGS ||--o{ EVIDENCES : has
    FINDINGS ||--o{ ASSIGNMENTS : tracked_by
    FINDINGS ||--o{ FINDING_HISTORY : logs
    
    ASSIGNMENTS ||--o{ ASSIGNMENT_COMMENTS : has
```

---

## 2. Tablo Detayları

### 2.1 users

Sistem kullanıcıları ve roller.

| Kolon | Tip | Constraint | Açıklama |
|-------|-----|------------|----------|
| `id` | UUID | PK | Unique identifier |
| `username` | VARCHAR(100) | UNIQUE, NOT NULL | Kullanıcı adı |
| `email` | VARCHAR(255) | UNIQUE, NOT NULL | Email adresi |
| `display_name` | VARCHAR(200) | NOT NULL | Görünen ad |
| `role` | VARCHAR(50) | NOT NULL | platform_admin, security_admin, system_owner, viewer |
| `department` | VARCHAR(100) | | Departman |
| `is_active` | BOOLEAN | DEFAULT true | Aktif durumu |
| `last_login` | TIMESTAMPTZ | | Son giriş |
| `sso_id` | VARCHAR(255) | UNIQUE | SSO identity |
| `created_at` | TIMESTAMPTZ | DEFAULT NOW() | Oluşturma tarihi |
| `updated_at` | TIMESTAMPTZ | DEFAULT NOW() | Güncelleme tarihi |

**İndeksler:**
- `idx_users_email` ON (email)
- `idx_users_sso_id` ON (sso_id)
- `idx_users_role` ON (role)

---

### 2.2 assets

Taranabilir varlık envanteri.

| Kolon | Tip | Constraint | Açıklama |
|-------|-----|------------|----------|
| `id` | UUID | PK | Unique identifier |
| `hostname` | VARCHAR(255) | NOT NULL | Domain veya hostname |
| `ip_address` | INET | | IP adresi |
| `asset_type` | VARCHAR(50) | NOT NULL | web, server, network, database |
| `environment` | VARCHAR(50) | NOT NULL | prod, staging, test, dev |
| `owner_unit` | VARCHAR(100) | NOT NULL | Sorumlu birim |
| `owner_team` | VARCHAR(100) | | Sorumlu ekip |
| `owner_email` | VARCHAR(255) | NOT NULL | Sorumlu email |
| `criticality` | VARCHAR(20) | NOT NULL | critical, high, medium, low |
| `internet_exposed` | BOOLEAN | DEFAULT false | İnternet erişimi |
| `auth_required` | BOOLEAN | DEFAULT false | Auth gerekli mi |
| `technology_stack` | JSONB | | Teknoloji bilgisi |
| `scan_profile_id` | UUID | FK → scan_profiles | Tarama profili |
| `cmdb_sync_id` | VARCHAR(100) | | CMDB referansı |
| `last_scan_date` | TIMESTAMPTZ | | Son tarama |
| `next_scheduled_scan` | TIMESTAMPTZ | | Sonraki planlı tarama |
| `is_active` | BOOLEAN | DEFAULT true | Aktif durumu |
| `created_at` | TIMESTAMPTZ | DEFAULT NOW() | |
| `updated_at` | TIMESTAMPTZ | DEFAULT NOW() | |
| `created_by` | UUID | FK → users | Oluşturan |

**İndeksler:**
- `idx_assets_hostname` ON (hostname)
- `idx_assets_ip` ON (ip_address)
- `idx_assets_environment` ON (environment)
- `idx_assets_criticality` ON (criticality)
- `idx_assets_owner_email` ON (owner_email)
- `idx_assets_scan_profile` ON (scan_profile_id)
- `idx_assets_active` ON (is_active) WHERE is_active = true

---

### 2.3 scan_profiles

Tarama konfigürasyon profilleri.

| Kolon | Tip | Constraint | Açıklama |
|-------|-----|------------|----------|
| `id` | UUID | PK | Unique identifier |
| `name` | VARCHAR(100) | UNIQUE, NOT NULL | Profil adı |
| `description` | TEXT | | Açıklama |
| `scanner_type` | VARCHAR(50) | NOT NULL | zap, openvas, nmap |
| `scan_policy` | JSONB | NOT NULL | Scanner-specific config |
| `rate_limit` | INTEGER | | Req/sec limit |
| `max_duration_minutes` | INTEGER | | Max tarama süresi |
| `allowed_time_windows` | JSONB | | İzin verilen zaman dilimleri |
| `requires_auth` | BOOLEAN | DEFAULT false | Auth config gerekli mi |
| `auth_config_id` | UUID | FK → auth_configs | Auth konfigürasyonu |
| `is_active` | BOOLEAN | DEFAULT true | |
| `created_at` | TIMESTAMPTZ | DEFAULT NOW() | |
| `updated_at` | TIMESTAMPTZ | DEFAULT NOW() | |
| `created_by` | UUID | FK → users | |

**İndeksler:**
- `idx_scan_profiles_scanner` ON (scanner_type)
- `idx_scan_profiles_active` ON (is_active)

---

### 2.4 auth_configs

Authenticated tarama konfigürasyonları (hassas).

| Kolon | Tip | Constraint | Açıklama |
|-------|-----|------------|----------|
| `id` | UUID | PK | Unique identifier |
| `name` | VARCHAR(100) | NOT NULL | Config adı |
| `auth_type` | VARCHAR(50) | NOT NULL | form, json, script, api_key |
| `login_url` | VARCHAR(500) | | Login endpoint |
| `login_indicator` | VARCHAR(255) | | Başarılı login göstergesi |
| `logout_indicator` | VARCHAR(255) | | Logout göstergesi |
| `credentials_vault_path` | VARCHAR(255) | | Vault secret path |
| `csrf_token_name` | VARCHAR(100) | | CSRF token field name |
| `session_management` | JSONB | | Session config |
| `is_active` | BOOLEAN | DEFAULT true | |
| `created_at` | TIMESTAMPTZ | DEFAULT NOW() | |
| `updated_at` | TIMESTAMPTZ | DEFAULT NOW() | |
| `created_by` | UUID | FK → users | |

**İndeksler:**
- `idx_auth_configs_type` ON (auth_type)

> [!WARNING]
> Credentials Vault'ta saklanır, DB'de sadece path tutulur.

---

### 2.5 scan_runs

Tarama çalıştırmaları.

| Kolon | Tip | Constraint | Açıklama |
|-------|-----|------------|----------|
| `id` | UUID | PK | Unique identifier |
| `scan_name` | VARCHAR(200) | NOT NULL | Tarama adı |
| `scanner_type` | VARCHAR(50) | NOT NULL | zap, openvas, nmap |
| `scan_profile_id` | UUID | FK → scan_profiles | Kullanılan profil |
| `trigger_type` | VARCHAR(50) | NOT NULL | scheduled, manual, ci_cd |
| `triggered_by` | UUID | FK → users | Tetikleyen kullanıcı |
| `status` | VARCHAR(50) | NOT NULL | queued, running, completed, failed, cancelled |
| `started_at` | TIMESTAMPTZ | | Başlangıç |
| `completed_at` | TIMESTAMPTZ | | Bitiş |
| `target_count` | INTEGER | | Hedef sayısı |
| `finding_count` | INTEGER | | Bulunan zafiyet |
| `new_finding_count` | INTEGER | | Yeni zafiyet |
| `error_message` | TEXT | | Hata mesajı |
| `raw_output_path` | VARCHAR(500) | | Ham çıktı dosya yolu |
| `runner_node` | VARCHAR(100) | | Çalıştıran runner |
| `created_at` | TIMESTAMPTZ | DEFAULT NOW() | |

**İndeksler:**
- `idx_scan_runs_scanner` ON (scanner_type)
- `idx_scan_runs_status` ON (status)
- `idx_scan_runs_triggered_by` ON (triggered_by)
- `idx_scan_runs_started_at` ON (started_at DESC)
- `idx_scan_runs_profile` ON (scan_profile_id)

---

### 2.6 scan_targets

Tarama hedefleri (many-to-many).

| Kolon | Tip | Constraint | Açıklama |
|-------|-----|------------|----------|
| `id` | UUID | PK | Unique identifier |
| `scan_run_id` | UUID | FK → scan_runs | Tarama referansı |
| `asset_id` | UUID | FK → assets | Asset referansı |
| `target_url` | VARCHAR(500) | | Spesifik URL (opsiyonel) |
| `status` | VARCHAR(50) | NOT NULL | pending, scanning, completed, failed |
| `started_at` | TIMESTAMPTZ | | |
| `completed_at` | TIMESTAMPTZ | | |
| `finding_count` | INTEGER | DEFAULT 0 | |

**İndeksler:**
- `idx_scan_targets_run` ON (scan_run_id)
- `idx_scan_targets_asset` ON (asset_id)
- `idx_scan_targets_status` ON (status)
- `uk_scan_targets` UNIQUE ON (scan_run_id, asset_id)

---

### 2.7 findings

Tespit edilen güvenlik açıkları.

| Kolon | Tip | Constraint | Açıklama |
|-------|-----|------------|----------|
| `id` | UUID | PK | Unique identifier |
| `finding_hash` | VARCHAR(64) | NOT NULL | Deduplication hash |
| `scan_run_id` | UUID | FK → scan_runs | Kaynak tarama |
| `asset_id` | UUID | FK → assets | İlgili asset |
| `scanner_type` | VARCHAR(50) | NOT NULL | zap, openvas, nmap |
| `vulnerability_id` | VARCHAR(100) | | CVE veya scanner ID |
| `title` | VARCHAR(500) | NOT NULL | Başlık |
| `description` | TEXT | | Açıklama |
| `endpoint` | VARCHAR(500) | | Etkilenen endpoint |
| `parameter` | VARCHAR(200) | | Etkilenen parametre |
| `method` | VARCHAR(10) | | HTTP method |
| `severity` | VARCHAR(20) | NOT NULL | critical, high, medium, low, info |
| `cvss_score` | DECIMAL(3,1) | | CVSS puanı |
| `cvss_vector` | VARCHAR(100) | | CVSS vector string |
| `risk_score` | DECIMAL(4,1) | | Hesaplanan risk skoru |
| `status` | VARCHAR(50) | NOT NULL | new, triaged, assigned, in_progress, fixed, verified, false_positive |
| `first_seen_at` | TIMESTAMPTZ | NOT NULL | İlk tespit |
| `last_seen_at` | TIMESTAMPTZ | NOT NULL | Son tespit |
| `occurrence_count` | INTEGER | DEFAULT 1 | Görülme sayısı |
| `remediation_hint` | TEXT | | Düzeltme önerisi |
| `ai_analysis` | JSONB | | AI analiz sonucu |
| `is_active` | BOOLEAN | DEFAULT true | |
| `created_at` | TIMESTAMPTZ | DEFAULT NOW() | |
| `updated_at` | TIMESTAMPTZ | DEFAULT NOW() | |

**İndeksler:**
- `idx_findings_hash` UNIQUE ON (finding_hash)
- `idx_findings_asset` ON (asset_id)
- `idx_findings_scan_run` ON (scan_run_id)
- `idx_findings_severity` ON (severity)
- `idx_findings_status` ON (status)
- `idx_findings_vulnerability` ON (vulnerability_id)
- `idx_findings_first_seen` ON (first_seen_at DESC)
- `idx_findings_risk_score` ON (risk_score DESC)
- `idx_findings_active_critical` ON (is_active, severity) WHERE is_active = true AND severity IN ('critical', 'high')

---

### 2.8 evidences

Bulgu kanıtları.

| Kolon | Tip | Constraint | Açıklama |
|-------|-----|------------|----------|
| `id` | UUID | PK | Unique identifier |
| `finding_id` | UUID | FK → findings | İlgili bulgu |
| `evidence_type` | VARCHAR(50) | NOT NULL | request, response, screenshot, payload |
| `content` | TEXT | | Metin içerik |
| `content_path` | VARCHAR(500) | | Dosya yolu (screenshot vb) |
| `metadata` | JSONB | | Ek bilgiler |
| `created_at` | TIMESTAMPTZ | DEFAULT NOW() | |

**İndeksler:**
- `idx_evidences_finding` ON (finding_id)
- `idx_evidences_type` ON (evidence_type)

---

### 2.9 assignments

Bulgu atamaları ve takip.

| Kolon | Tip | Constraint | Açıklama |
|-------|-----|------------|----------|
| `id` | UUID | PK | Unique identifier |
| `finding_id` | UUID | FK → findings | İlgili bulgu |
| `assigned_to` | UUID | FK → users | Atanan kişi |
| `assigned_by` | UUID | FK → users | Atayan kişi |
| `sla_deadline` | TIMESTAMPTZ | NOT NULL | SLA bitiş |
| `priority` | VARCHAR(20) | NOT NULL | immediate, high, normal, low |
| `status` | VARCHAR(50) | NOT NULL | assigned, in_progress, fixed, verified, escalated |
| `external_ticket_id` | VARCHAR(100) | | Jira/ServiceNow ticket |
| `external_ticket_url` | VARCHAR(500) | | Ticket URL |
| `resolution_notes` | TEXT | | Çözüm notları |
| `resolved_at` | TIMESTAMPTZ | | Çözüm tarihi |
| `verified_at` | TIMESTAMPTZ | | Doğrulama tarihi |
| `verified_by` | UUID | FK → users | Doğrulayan |
| `is_sla_breached` | BOOLEAN | DEFAULT false | SLA aşıldı mı |
| `created_at` | TIMESTAMPTZ | DEFAULT NOW() | |
| `updated_at` | TIMESTAMPTZ | DEFAULT NOW() | |

**İndeksler:**
- `idx_assignments_finding` ON (finding_id)
- `idx_assignments_user` ON (assigned_to)
- `idx_assignments_status` ON (status)
- `idx_assignments_sla` ON (sla_deadline)
- `idx_assignments_sla_breach` ON (is_sla_breached) WHERE is_sla_breached = true

---

### 2.10 assignment_comments

Atama yorumları ve iletişim.

| Kolon | Tip | Constraint | Açıklama |
|-------|-----|------------|----------|
| `id` | UUID | PK | Unique identifier |
| `assignment_id` | UUID | FK → assignments | İlgili atama |
| `user_id` | UUID | FK → users | Yazan kişi |
| `comment` | TEXT | NOT NULL | Yorum |
| `is_internal` | BOOLEAN | DEFAULT false | Sadece security team görür |
| `created_at` | TIMESTAMPTZ | DEFAULT NOW() | |

**İndeksler:**
- `idx_assignment_comments_assignment` ON (assignment_id)

---

### 2.11 finding_history

Bulgu durum geçmişi.

| Kolon | Tip | Constraint | Açıklama |
|-------|-----|------------|----------|
| `id` | UUID | PK | Unique identifier |
| `finding_id` | UUID | FK → findings | İlgili bulgu |
| `user_id` | UUID | FK → users | Değişikliği yapan |
| `old_status` | VARCHAR(50) | | Önceki durum |
| `new_status` | VARCHAR(50) | NOT NULL | Yeni durum |
| `change_reason` | TEXT | | Değişiklik sebebi |
| `created_at` | TIMESTAMPTZ | DEFAULT NOW() | |

**İndeksler:**
- `idx_finding_history_finding` ON (finding_id)
- `idx_finding_history_created` ON (created_at DESC)

---

### 2.12 audit_logs

Denetim kayıtları.

| Kolon | Tip | Constraint | Açıklama |
|-------|-----|------------|----------|
| `id` | UUID | PK | Unique identifier |
| `user_id` | UUID | FK → users | İşlemi yapan |
| `action` | VARCHAR(100) | NOT NULL | İşlem tipi |
| `entity_type` | VARCHAR(50) | NOT NULL | asset, scan, finding, etc. |
| `entity_id` | UUID | | İlgili kayıt |
| `old_values` | JSONB | | Önceki değerler |
| `new_values` | JSONB | | Yeni değerler |
| `ip_address` | INET | | Kullanıcı IP |
| `user_agent` | VARCHAR(500) | | Browser/Client |
| `request_id` | VARCHAR(100) | | Correlation ID |
| `created_at` | TIMESTAMPTZ | DEFAULT NOW() | |

**İndeksler:**
- `idx_audit_logs_user` ON (user_id)
- `idx_audit_logs_action` ON (action)
- `idx_audit_logs_entity` ON (entity_type, entity_id)
- `idx_audit_logs_created` ON (created_at DESC)

**Partitioning:**
```sql
-- Aylık partition önerisi
CREATE TABLE audit_logs (
    ...
) PARTITION BY RANGE (created_at);

CREATE TABLE audit_logs_2026_01 PARTITION OF audit_logs
    FOR VALUES FROM ('2026-01-01') TO ('2026-02-01');
```

---

### 2.13 attack_surface_snapshots

Attack surface değişim takibi.

| Kolon | Tip | Constraint | Açıklama |
|-------|-----|------------|----------|
| `id` | UUID | PK | Unique identifier |
| `asset_id` | UUID | FK → assets | İlgili asset |
| `scan_run_id` | UUID | FK → scan_runs | Kaynak tarama |
| `snapshot_data` | JSONB | NOT NULL | Endpoints, ports, technologies |
| `endpoint_count` | INTEGER | | Endpoint sayısı |
| `open_port_count` | INTEGER | | Açık port sayısı |
| `created_at` | TIMESTAMPTZ | DEFAULT NOW() | |

**İndeksler:**
- `idx_attack_surface_asset` ON (asset_id)
- `idx_attack_surface_created` ON (created_at DESC)

---

### 2.14 notifications

Bildirim kuyruğu.

| Kolon | Tip | Constraint | Açıklama |
|-------|-----|------------|----------|
| `id` | UUID | PK | Unique identifier |
| `notification_type` | VARCHAR(50) | NOT NULL | new_finding, sla_warning, etc. |
| `channel` | VARCHAR(50) | NOT NULL | email, teams, webhook |
| `recipient` | VARCHAR(255) | NOT NULL | Email veya channel |
| `subject` | VARCHAR(500) | | Konu |
| `body` | TEXT | NOT NULL | İçerik |
| `metadata` | JSONB | | Ek bilgiler |
| `status` | VARCHAR(50) | NOT NULL | pending, sent, failed |
| `retry_count` | INTEGER | DEFAULT 0 | |
| `last_error` | TEXT | | Son hata |
| `sent_at` | TIMESTAMPTZ | | Gönderim zamanı |
| `created_at` | TIMESTAMPTZ | DEFAULT NOW() | |

**İndeksler:**
- `idx_notifications_status` ON (status) WHERE status = 'pending'
- `idx_notifications_created` ON (created_at DESC)

---

## 3. İlişki Diyagramı

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                           RELATIONSHIP MAP                                   │
├─────────────────────────────────────────────────────────────────────────────┤
│                                                                              │
│  users ─────────────────────┬──────────────────────────────────────         │
│    │                        │                                                │
│    │ 1:N                    │ 1:N                                            │
│    ▼                        ▼                                                │
│  audit_logs              scan_runs ────────────────┐                        │
│                             │                       │                        │
│                             │ 1:N                   │ 1:1                    │
│  scan_profiles ◄────────────┤                       │                        │
│    │                        ▼                       ▼                        │
│    │ 1:N              scan_targets            findings                       │
│    ▼                        │                       │                        │
│  assets ◄───────────────────┘                       │                        │
│    │                                                │                        │
│    │ 1:N                                            │ 1:N                    │
│    ▼                        ┌────────────────────────                        │
│  attack_surface_snapshots   │                                                │
│                             ▼                                                │
│                         evidences                                            │
│                                                                              │
│  findings ─────────────────────────────────────────                          │
│    │                                                                         │
│    │ 1:N                    1:N                                              │
│    ▼                        ▼                                                │
│  finding_history        assignments                                          │
│                             │                                                │
│                             │ 1:N                                            │
│                             ▼                                                │
│                    assignment_comments                                       │
│                                                                              │
└─────────────────────────────────────────────────────────────────────────────┘
```

---

## 4. Performans Önerileri

### 4.1 Partitioning

| Tablo | Strateji | Retention |
|-------|----------|-----------|
| `audit_logs` | Aylık range partition | 2 yıl |
| `findings` | Yıllık range partition | 5 yıl |
| `scan_runs` | Yıllık range partition | 3 yıl |

### 4.2 Archival

```sql
-- Findings archival (5 yıl sonra)
CREATE TABLE findings_archive (LIKE findings INCLUDING ALL);

-- Move old findings
INSERT INTO findings_archive
SELECT * FROM findings 
WHERE created_at < NOW() - INTERVAL '5 years';

DELETE FROM findings 
WHERE created_at < NOW() - INTERVAL '5 years';
```

### 4.3 Vacuum Strategy

```sql
-- findings tablosu için autovacuum ayarları
ALTER TABLE findings SET (
    autovacuum_vacuum_scale_factor = 0.05,
    autovacuum_analyze_scale_factor = 0.02
);
```

---

## 5. Sonraki Adımlar

1. [z-cep-schema.sql](file:///c:/Project/Z-CEP/schemas/database/z-cep-schema.sql) - SQL oluşturma scripti
2. [04-api-contracts.md](file:///c:/Project/Z-CEP/docs/architecture/04-api-contracts.md) - API kontratları

---

*Bu doküman Z-CEP veritabanı şemasının referans dokümanıdır.*
