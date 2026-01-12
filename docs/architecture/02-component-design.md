# Z-CEP: Bileşen Tasarımı

> **Versiyon**: 1.0  
> **Tarih**: 2026-01-08  
> **Durum**: Onaylı

---

## 1. Bileşen Haritası

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                              Z-CEP COMPONENTS                                │
├─────────────────────────────────────────────────────────────────────────────┤
│                                                                              │
│  ┌─────────────────────────────────────────────────────────────────────┐    │
│  │                         PRESENTATION LAYER                           │    │
│  │  ┌───────────────┐  ┌───────────────┐  ┌───────────────┐            │    │
│  │  │   Web UI      │  │   REST API    │  │   Reports     │            │    │
│  │  │   (Next.js)   │  │   (.NET 9)    │  │   (PDF/Excel) │            │    │
│  │  └───────────────┘  └───────────────┘  └───────────────┘            │    │
│  └─────────────────────────────────────────────────────────────────────┘    │
│                                     │                                        │
│  ┌─────────────────────────────────────────────────────────────────────┐    │
│  │                         APPLICATION LAYER                            │    │
│  │  ┌───────────────┐  ┌───────────────┐  ┌───────────────┐            │    │
│  │  │ Asset Module  │  │ Scan Module   │  │ Finding Module│            │    │
│  │  └───────────────┘  └───────────────┘  └───────────────┘            │    │
│  └─────────────────────────────────────────────────────────────────────┘    │
│                                     │                                        │
│  ┌─────────────────────────────────────────────────────────────────────┐    │
│  │                         ORCHESTRATION LAYER                          │    │
│  │  ┌───────────────┐  ┌───────────────┐  ┌───────────────┐            │    │
│  │  │ Scan Planner  │  │Queue Manager  │  │ Rate Limiter  │            │    │
│  │  └───────────────┘  └───────────────┘  └───────────────┘            │    │
│  └─────────────────────────────────────────────────────────────────────┘    │
│                                     │                                        │
│  ┌─────────────────────────────────────────────────────────────────────┐    │
│  │                          SCANNER LAYER                               │    │
│  │  ┌───────────────┐  ┌───────────────┐  ┌───────────────┐            │    │
│  │  │  ZAP Runner   │  │OpenVAS Runner │  │  Nmap Runner  │            │    │
│  │  └───────────────┘  └───────────────┘  └───────────────┘            │    │
│  └─────────────────────────────────────────────────────────────────────┘    │
│                                     │                                        │
│  ┌─────────────────────────────────────────────────────────────────────┐    │
│  │                         DATA & AI LAYER                              │    │
│  │  ┌───────────────┐  ┌───────────────┐  ┌───────────────┐            │    │
│  │  │  PostgreSQL   │  │     Redis     │  │  AI Service   │            │    │
│  │  └───────────────┘  └───────────────┘  └───────────────┘            │    │
│  └─────────────────────────────────────────────────────────────────────┘    │
│                                                                              │
└─────────────────────────────────────────────────────────────────────────────┘
```

---

## 2. Asset / CMDB Modülü

### 2.1 Sorumluluklar

- Tüm taranabilir varlıkların envanterini tutar
- Owner ve kritiklik bilgilerini yönetir
- Tarama izin profillerini tanımlar
- CMDB entegrasyonu sağlar

### 2.2 Veri Modeli

```
┌─────────────────────────────────────────────────────────────┐
│                        ASSET MODEL                           │
├─────────────────────────────────────────────────────────────┤
│  asset_id          : UUID (PK)                               │
│  hostname          : VARCHAR(255)                            │
│  ip_address        : INET                                    │
│  asset_type        : ENUM [web, server, network, database]   │
│  environment       : ENUM [prod, staging, test, dev]         │
│  owner_unit        : VARCHAR(100)                            │
│  owner_team        : VARCHAR(100)                            │
│  owner_email       : VARCHAR(255)                            │
│  criticality       : ENUM [critical, high, medium, low]      │
│  internet_exposed  : BOOLEAN                                 │
│  auth_required     : BOOLEAN                                 │
│  technology_stack  : JSONB                                   │
│  scan_profile_id   : UUID (FK -> scan_profiles)              │
│  cmdb_sync_id      : VARCHAR(100)                            │
│  last_scan_date    : TIMESTAMP                               │
│  created_at        : TIMESTAMP                               │
│  updated_at        : TIMESTAMP                               │
│  is_active         : BOOLEAN                                 │
└─────────────────────────────────────────────────────────────┘
```

### 2.3 API Endpoints

| Method | Endpoint | Açıklama |
|--------|----------|----------|
| GET | `/api/assets` | Tüm asset'leri listele |
| GET | `/api/assets/{id}` | Tek asset detayı |
| POST | `/api/assets` | Yeni asset ekle |
| PUT | `/api/assets/{id}` | Asset güncelle |
| DELETE | `/api/assets/{id}` | Asset pasifleştir |
| POST | `/api/assets/sync` | CMDB senkronizasyonu |
| GET | `/api/assets/{id}/history` | Asset değişiklik geçmişi |

### 2.4 İş Kuralları

> [!IMPORTANT]
> Owner bilgisi olmayan asset tarama kuyruğuna alınamaz.

| Kural | Açıklama |
|-------|----------|
| **Owner Zorunlu** | Her asset'in bir owner_email'i olmalı |
| **Kritiklik Zorunlu** | Kritiklik seviyesi boş bırakılamaz |
| **Prod Onayı** | Prod environment için ek onay gerekli |
| **Pasif Alt Sınır** | Pasif asset 90 gün sonra arşivlenir |

---

## 3. Scan Orchestrator

### 3.1 Sorumluluklar

- Tarama planlarını oluşturur
- Concurrency yönetimi yapar
- Motor bazlı queue yönetir
- Rate limit uygular
- Prod/test ayrımı yapar

### 3.2 Mimari

```
┌─────────────────────────────────────────────────────────────┐
│                    SCAN ORCHESTRATOR                         │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  ┌─────────────────────────────────────────────────────┐    │
│  │                   SCAN PLANNER                       │    │
│  │  • Cron-based scheduling (daily/weekly/monthly)      │    │
│  │  • Manual trigger support                            │    │
│  │  • Maintenance window awareness                      │    │
│  └────────────────────────┬────────────────────────────┘    │
│                           │                                  │
│  ┌────────────────────────▼────────────────────────────┐    │
│  │                   QUEUE MANAGER                      │    │
│  │  • Priority queue (Redis-backed)                     │    │
│  │  • Motor-specific queues                             │    │
│  │  • Dead letter queue for failures                    │    │
│  └────────────────────────┬────────────────────────────┘    │
│                           │                                  │
│  ┌────────────────────────▼────────────────────────────┐    │
│  │                   RATE LIMITER                       │    │
│  │  • Token bucket algorithm                            │    │
│  │  • Environment-specific limits                       │    │
│  │  • Circuit breaker for failures                      │    │
│  └────────────────────────┬────────────────────────────┘    │
│                           │                                  │
│         ┌─────────────────┼─────────────────┐               │
│         ▼                 ▼                 ▼               │
│  ┌────────────┐   ┌────────────┐   ┌────────────┐          │
│  │ ZAP Queue  │   │OVAS Queue  │   │ Nmap Queue │          │
│  └────────────┘   └────────────┘   └────────────┘          │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

### 3.3 Scheduling Stratejisi

| Tarama Tipi | Sıklık | Zaman | Hedef |
|-------------|--------|-------|-------|
| **Port Scan** | Günlük | 02:00 | Tüm aktif asset'ler |
| **Network Vuln** | Haftalık | Pazar 00:00 | Server + Network |
| **Web Scan (Unauth)** | Haftalık | Cumartesi 22:00 | Web uygulamaları |
| **Web Scan (Auth)** | Aylık | Ayın 1'i 22:00 | Kritik web apps |

### 3.4 Concurrency Limitleri

| Motor | Max Concurrent | Prod Limit | Test/Dev Limit |
|-------|----------------|------------|----------------|
| ZAP | 5 | 2 | 5 |
| OpenVAS | 3 | 1 | 3 |
| Nmap | 10 | 5 | 10 |

### 3.5 Queue Yapısı

```csharp
public class ScanJob
{
    public Guid JobId { get; set; }
    public Guid AssetId { get; set; }
    public ScannerType Scanner { get; set; }  // ZAP, OpenVAS, Nmap
    public ScanProfile Profile { get; set; }
    public Priority Priority { get; set; }     // Critical, High, Normal, Low
    public DateTime ScheduledAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public JobStatus Status { get; set; }       // Queued, Running, Completed, Failed
    public int RetryCount { get; set; }
    public string? ErrorMessage { get; set; }
}
```

---

## 4. Scanner Runners

### 4.1 Ortak Özellikler

Tüm runner'lar için geçerli:

- Docker container olarak çalışır
- Health check endpoint'i var
- Structured logging (JSON)
- Graceful shutdown desteği
- Resource limits tanımlı

### 4.2 ZAP Runner

```yaml
# docker-compose.zap.yml
services:
  zap-runner:
    image: zaproxy/zap-stable:latest
    container_name: z-cep-zap
    ports:
      - "8080:8080"
    volumes:
      - ./zap-data:/zap/wrk
      - ./zap-scripts:/zap/scripts
    environment:
      - ZAP_PORT=8080
    deploy:
      resources:
        limits:
          cpus: '2'
          memory: 4G
    healthcheck:
      test: ["CMD", "curl", "-f", "http://localhost:8080/"]
      interval: 30s
      timeout: 10s
      retries: 3
```

#### ZAP Tarama Modları

| Mod | Kullanım | Süre | Risk |
|-----|----------|------|------|
| **Baseline** | Quick spider + passive | 5-10 dk | Düşük |
| **Full Scan** | Spider + active (safe) | 30-60 dk | Orta |
| **API Scan** | OpenAPI/GraphQL | 15-30 dk | Düşük |
| **Auth Scan** | Authenticated full | 60-120 dk | Orta |

#### ZAP Automation Framework

```yaml
# zap-automation.yaml
env:
  contexts:
    - name: "target-context"
      urls:
        - "https://target.example.com"
      includePaths:
        - "https://target.example.com/.*"
      excludePaths:
        - ".*logout.*"
        - ".*signout.*"

jobs:
  - type: spider
    parameters:
      maxDuration: 10
      maxDepth: 5
      
  - type: spiderAjax
    parameters:
      maxDuration: 5
      
  - type: passiveScan-wait
    parameters:
      maxDuration: 10
      
  - type: activeScan
    parameters:
      maxRuleDurationInMins: 5
      maxScanDurationInMins: 30
      policy: "z-cep-policy"
```

### 4.3 OpenVAS Runner

```yaml
# docker-compose.openvas.yml
services:
  openvas:
    image: greenbone/openvas-scanner:latest
    container_name: z-cep-openvas
    volumes:
      - openvas-data:/var/lib/openvas
    deploy:
      resources:
        limits:
          cpus: '4'
          memory: 8G
    networks:
      - scanner-network

  gvmd:
    image: greenbone/gvmd:latest
    container_name: z-cep-gvmd
    depends_on:
      - openvas
    volumes:
      - gvmd-data:/var/lib/gvm
    networks:
      - scanner-network

volumes:
  openvas-data:
  gvmd-data:

networks:
  scanner-network:
    driver: bridge
```

#### OpenVAS Scan Configs

| Config | Target | Duration | Use Case |
|--------|--------|----------|----------|
| **Discovery** | All | 5-15 dk/host | İlk keşif |
| **Full and Fast** | Servers | 30-60 dk/host | Haftalık |
| **Full and Deep** | Critical | 60-120 dk/host | Aylık |

### 4.4 Nmap Runner

```yaml
# docker-compose.nmap.yml
services:
  nmap-runner:
    image: instrumentisto/nmap:latest
    container_name: z-cep-nmap
    volumes:
      - ./nmap-results:/results
    entrypoint: ["tail", "-f", "/dev/null"]
    deploy:
      resources:
        limits:
          cpus: '1'
          memory: 1G
```

#### Nmap Profilleri

```bash
# Quick Discovery
nmap -sn -T4 --min-rate=100 -oX /results/discovery.xml $TARGET

# Port Scan (Top 1000)
nmap -sS -sV -T4 --top-ports 1000 -oX /results/portscan.xml $TARGET

# Full Port Scan
nmap -sS -sV -p- -T3 -oX /results/fullscan.xml $TARGET

# Service Version Detection
nmap -sV -sC --version-intensity 5 -oX /results/version.xml $TARGET
```

---

## 5. Findings & Risk Engine

### 5.1 Sorumluluklar

- Ham tarama çıktılarını normalize eder
- Bulguları tekilleştirir (deduplication)
- Risk skoru hesaplar
- Bulgu lifecycle yönetir
- Assignment ve SLA takibi yapar

### 5.2 Deduplication Algoritması

```python
def generate_finding_hash(finding: Finding) -> str:
    """
    Unique hash for deduplication
    Same vulnerability on same endpoint = same hash
    """
    components = [
        finding.asset_id,
        finding.endpoint or finding.ip_address,
        finding.vulnerability_id or finding.title,
        finding.parameter or "",
    ]
    return hashlib.sha256("|".join(str(c) for c in components).encode()).hexdigest()
```

### 5.3 Risk Score Hesaplama

```
┌─────────────────────────────────────────────────────────────┐
│                    RISK SCORE FORMULA                        │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  Final Risk = CVSS × Criticality × Exposure × Freshness     │
│                                                              │
│  ┌─────────────┐                                            │
│  │    CVSS     │  Base score from CVE or scanner            │
│  │   (0-10)    │  Default: 5.0 if unknown                   │
│  └─────────────┘                                            │
│                                                              │
│  ┌─────────────┐                                            │
│  │ Criticality │  Asset criticality multiplier              │
│  │   (1-2)     │  Critical=2.0, High=1.5, Med=1.0, Low=0.7  │
│  └─────────────┘                                            │
│                                                              │
│  ┌─────────────┐                                            │
│  │  Exposure   │  Internet exposure factor                  │
│  │   (1-1.5)   │  External=1.5, Internal=1.0                │
│  └─────────────┘                                            │
│                                                              │
│  ┌─────────────┐                                            │
│  │  Freshness  │  Age-based factor                          │
│  │  (0.8-1.2)  │  New=1.2, >30d=1.0, >90d=0.8               │
│  └─────────────┘                                            │
│                                                              │
│  Example: CVSS 8.0 × Critical(2.0) × External(1.5) = 24     │
│           Normalized to 10 scale = 10.0 (Critical)          │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

### 5.4 Finding Lifecycle

```
┌─────────────────────────────────────────────────────────────┐
│                    FINDING LIFECYCLE                         │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│      ┌─────────┐                                            │
│      │   NEW   │  Auto-created by scan                      │
│      └────┬────┘                                            │
│           │                                                  │
│           ▼                                                  │
│      ┌─────────┐                                            │
│      │ TRIAGED │  Reviewed by security team                 │
│      └────┬────┘                                            │
│           │                                                  │
│     ┌─────┴─────┐                                           │
│     ▼           ▼                                           │
│ ┌────────┐ ┌──────────────┐                                 │
│ │ASSIGNED│ │FALSE_POSITIVE│                                 │
│ └────┬───┘ └──────────────┘                                 │
│      │                                                       │
│      ▼                                                       │
│ ┌─────────┐                                                 │
│ │IN_PROGRESS│                                               │
│ └────┬────┘                                                 │
│      │                                                       │
│      ▼                                                       │
│ ┌─────────┐                                                 │
│ │  FIXED  │  Owner marks as fixed                           │
│ └────┬────┘                                                 │
│      │                                                       │
│      ▼                                                       │
│ ┌─────────┐                                                 │
│ │VERIFIED │  Re-scan confirms fix                           │
│ └─────────┘                                                 │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

### 5.5 SLA Tanımları

| Severity | SLA (iş günü) | Escalation |
|----------|---------------|------------|
| **Critical** | 3 gün | Günlük hatırlatma, 2. gün manager'a CC |
| **High** | 7 gün | 5. gün hatırlatma, 7. gün manager'a CC |
| **Medium** | 30 gün | 20. gün hatırlatma |
| **Low** | 90 gün | 60. gün hatırlatma |

---

## 6. AI Support Service

### 6.1 Sorumluluklar

> [!IMPORTANT]
> AI karar verici değil, karar destekçisidir. Son söz her zaman insan + politika.

- False-positive skorlama
- Exploitability / Business Impact analizi
- Remediation önerisi
- Attack surface değişim tespiti

### 6.2 Servis Mimarisi

```
┌─────────────────────────────────────────────────────────────┐
│                     AI SERVICE (FastAPI)                     │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  ┌─────────────────────────────────────────────────────┐    │
│  │                    API LAYER                         │    │
│  │  POST /analyze/finding                               │    │
│  │  POST /analyze/batch                                 │    │
│  │  POST /analyze/attack-surface                        │    │
│  │  GET  /health                                        │    │
│  └────────────────────────┬────────────────────────────┘    │
│                           │                                  │
│  ┌────────────────────────▼────────────────────────────┐    │
│  │                  ANALYSIS ENGINE                     │    │
│  │  ┌────────────┐  ┌────────────┐  ┌────────────┐     │    │
│  │  │    FP      │  │Exploitabil │  │ Remediation│     │    │
│  │  │  Scorer    │  │   Analyzer │  │  Generator │     │    │
│  │  └────────────┘  └────────────┘  └────────────┘     │    │
│  │                                                      │    │
│  │  ┌────────────────────────────────────────────┐     │    │
│  │  │         Attack Surface Detector            │     │    │
│  │  └────────────────────────────────────────────┘     │    │
│  └────────────────────────┬────────────────────────────┘    │
│                           │                                  │
│  ┌────────────────────────▼────────────────────────────┐    │
│  │                   MODEL LAYER                        │    │
│  │  • Local LLM (Llama, Mistral)                        │    │
│  │  • Azure OpenAI (optional)                           │    │
│  │  • Custom ML Models (historical data)                │    │
│  └─────────────────────────────────────────────────────┘    │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

### 6.3 API Kontratları

#### 6.3.1 Finding Analysis

```json
// POST /analyze/finding
// Request
{
  "finding_id": "uuid",
  "scanner_type": "zap|openvas|nmap",
  "raw_output": "string",
  "asset_context": {
    "technology_stack": ["nginx", "java", "postgresql"],
    "environment": "production",
    "criticality": "high",
    "internet_exposed": true
  },
  "historical_data": {
    "previous_occurrences": 3,
    "last_seen": "2026-01-01T00:00:00Z",
    "was_previously_fp": false
  }
}

// Response
{
  "finding_id": "uuid",
  "analysis": {
    "false_positive_score": 0.15,
    "false_positive_reasoning": "Valid SQL injection pattern in login form",
    "exploitability_score": 0.85,
    "exploitability_reasoning": "Internet-facing, no WAF detected, auth bypass possible",
    "business_impact": "high",
    "business_impact_reasoning": "Customer data exposure risk",
    "remediation": {
      "summary": "Parameterized queries required",
      "steps": [
        "Replace string concatenation with prepared statements",
        "Add input validation layer",
        "Enable WAF SQL injection rules"
      ],
      "code_example": "PreparedStatement ps = conn.prepareStatement(\"SELECT * FROM users WHERE id = ?\");\nps.setString(1, userId);",
      "estimated_effort": "4 hours"
    },
    "priority_recommendation": "immediate",
    "confidence": 0.92
  },
  "processed_at": "2026-01-08T03:00:00Z"
}
```

#### 6.3.2 Attack Surface Analysis

```json
// POST /analyze/attack-surface
// Request
{
  "asset_id": "uuid",
  "current_scan": {
    "scan_id": "uuid",
    "endpoints": ["https://app.example.com/api/v1/users", "..."],
    "open_ports": [80, 443, 8080],
    "technologies": ["nginx/1.18", "java/17", "postgresql/14"]
  },
  "baseline_scan": {
    "scan_id": "uuid",
    "endpoints": ["https://app.example.com/api/v1/users"],
    "open_ports": [80, 443],
    "technologies": ["nginx/1.18", "java/11", "postgresql/13"]
  }
}

// Response
{
  "asset_id": "uuid",
  "changes_detected": true,
  "risk_delta": "+15%",
  "changes": [
    {
      "type": "new_endpoint",
      "detail": "https://app.example.com/api/v1/admin",
      "risk": "high",
      "reasoning": "New admin panel exposed, requires auth verification"
    },
    {
      "type": "new_port",
      "detail": "8080 (HTTP-alt)",
      "risk": "medium",
      "reasoning": "Development port exposed, may lack production hardening"
    },
    {
      "type": "version_change",
      "detail": "Java 11 → 17",
      "risk": "low",
      "reasoning": "Major version upgrade, verify security config migration"
    }
  ],
  "recommendations": [
    "Verify admin panel authentication requirements",
    "Close port 8080 or firewall to internal only",
    "Review Java 17 security configuration changes"
  ],
  "processed_at": "2026-01-08T03:00:00Z"
}
```

---

## 7. Notification & Integration Module

### 7.1 Bildirim Kanalları

| Kanal | Kullanım | Tetikleyici |
|-------|----------|-------------|
| **Email** | Standart bildirimler | Finding assignment, SLA warning |
| **Teams** | Kritik bulgular | Critical/High severity new findings |
| **Jira** | İş takibi | Manuel veya otomatik ticket oluşturma |
| **Webhook** | Custom entegrasyon | Tüm olaylar (filtreli) |

### 7.2 Notification Template

```json
{
  "notification_type": "new_critical_finding",
  "channel": "teams",
  "recipient": "@security-team",
  "payload": {
    "title": "🚨 Kritik Güvenlik Açığı Tespit Edildi",
    "asset": "app.example.com",
    "vulnerability": "SQL Injection - Login Form",
    "severity": "Critical",
    "cvss": 9.8,
    "risk_score": 10.0,
    "owner": "John Doe",
    "sla_deadline": "2026-01-11",
    "action_url": "https://z-cep.internal/findings/uuid"
  }
}
```

### 7.3 Jira Entegrasyonu

```json
{
  "project": "SEC",
  "issue_type": "Bug",
  "priority_mapping": {
    "Critical": "Blocker",
    "High": "Critical",
    "Medium": "Major",
    "Low": "Minor"
  },
  "fields": {
    "summary": "[Z-CEP] ${finding.title} on ${asset.hostname}",
    "description": "...",
    "labels": ["security", "vulnerability", "z-cep"],
    "custom_fields": {
      "cvss_score": "${finding.cvss}",
      "asset_criticality": "${asset.criticality}"
    }
  }
}
```

---

## 8. Reporting Module

### 8.1 Rapor Tipleri

| Rapor | Hedef Kitle | Sıklık | Format |
|-------|-------------|--------|--------|
| **Executive Summary** | Yönetim | Haftalık/Aylık | PDF |
| **Technical Report** | Security Team | Her tarama | PDF/HTML |
| **Trend Analysis** | CISO | Aylık | PDF/Excel |
| **Compliance Report** | Denetim | İstek üzerine | PDF |
| **SLA Report** | İş Birimleri | Haftalık | Excel |

### 8.2 Executive Dashboard Metrikleri

```
┌─────────────────────────────────────────────────────────────┐
│                  EXECUTIVE DASHBOARD                         │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  ┌────────────┐  ┌────────────┐  ┌────────────┐             │
│  │ BUGÜN KRİT │  │  TOPLAM    │  │  ORTALAMA  │             │
│  │    AÇIK    │  │   AÇIK     │  │ ÇÖZÜM SÜRE │             │
│  │    12      │  │    847     │  │   4.2 gün  │             │
│  └────────────┘  └────────────┘  └────────────┘             │
│                                                              │
│  ┌─────────────────────────────────────────────────────┐    │
│  │              SON 30 GÜN TREND                        │    │
│  │                                                      │    │
│  │  100 ┤                        ╭───╮                  │    │
│  │   80 ┤       ╭────────────────╯   │                  │    │
│  │   60 ┤  ╭────╯                    ╰────╮             │    │
│  │   40 ┤──╯                              ╰─────        │    │
│  │   20 ┤                                               │    │
│  │    0 └──────────────────────────────────────────    │    │
│  │        W1    W2    W3    W4                          │    │
│  └─────────────────────────────────────────────────────┘    │
│                                                              │
│  ┌─────────────────────────────────────────────────────┐    │
│  │           EN RİSKLİ SİSTEMLER                        │    │
│  │  1. app.prod.example.com       ████████████░░ 85%   │    │
│  │  2. db.prod.example.com        ██████████░░░░ 72%   │    │
│  │  3. api.prod.example.com       ████████░░░░░░ 58%   │    │
│  └─────────────────────────────────────────────────────┘    │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

---

## 9. Sonraki Adımlar

Bu bileşen tasarımı sonrasında:

1. [03-database-schema.md](file:///c:/Project/Z-CEP/docs/architecture/03-database-schema.md) - Veritabanı şeması
2. [04-api-contracts.md](file:///c:/Project/Z-CEP/docs/architecture/04-api-contracts.md) - Detaylı API dökümü
3. [05-ai-service-spec.md](file:///c:/Project/Z-CEP/docs/architecture/05-ai-service-spec.md) - AI servis detayları

---

*Bu doküman Z-CEP bileşen tasarımının referans dokümanıdır.*
