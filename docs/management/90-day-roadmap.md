# Z-CEP: 90 Günlük Yol Haritası

> **Versiyon**: 1.0  
> **Tarih**: 2026-01-08  
> **Süre**: 12 Hafta (6 Sprint)

---

## Genel Bakış

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                         90-DAY ROADMAP                                       │
├─────────────────────────────────────────────────────────────────────────────┤
│                                                                              │
│  SPRINT 1     SPRINT 2     SPRINT 3     SPRINT 4     SPRINT 5     SPRINT 6  │
│  (Week 1-2)   (Week 3-4)   (Week 5-6)   (Week 7-8)   (Week 9-10)  (Week 11-12)
│                                                                              │
│  ┌─────────┐  ┌─────────┐  ┌─────────┐  ┌─────────┐  ┌─────────┐  ┌─────────┐
│  │ ASSET + │  │ OPENVAS │  │  ZAP    │  │  ZAP    │  │   AI    │  │DASHBOARD│
│  │  NMAP   │  │ NETWORK │  │ UNAUTH  │  │  AUTH   │  │ TRIAGE  │  │ REPORTS │
│  │         │  │  SCAN   │  │  SCAN   │  │  SCAN   │  │         │  │         │
│  └─────────┘  └─────────┘  └─────────┘  └─────────┘  └─────────┘  └─────────┘
│                                                                              │
│  FOUNDATION   NETWORK      WEB BASIC   WEB FULL    INTELLIGENCE  GOVERNANCE │
│                                                                              │
└─────────────────────────────────────────────────────────────────────────────┘
```

---

## Sprint 1: Foundation 🏗️

**Tarih**: Hafta 1-2  
**Tema**: Asset Envanteri + Port Keşfi

### Hedefler

| ID | Hedef | Öncelik | Story Points |
|----|-------|---------|--------------|
| S1.1 | Asset modülü API | P0 | 8 |
| S1.2 | Asset yönetim UI | P0 | 5 |
| S1.3 | Nmap runner deployment | P0 | 5 |
| S1.4 | Nmap orchestration | P0 | 8 |
| S1.5 | Port değişim alerting | P1 | 5 |
| S1.6 | Temel audit logging | P0 | 5 |

### Deliverables

```
✅ PostgreSQL database deployed
✅ Asset CRUD API endpoints
✅ Basic web UI for asset management
✅ Nmap container running
✅ Daily port scan capability
✅ Audit log table populated
```

### Definition of Done

- [ ] Asset oluşturma/güncelleme/silme çalışıyor
- [ ] Nmap taraması manuel tetiklenebiliyor
- [ ] Tarama sonuçları DB'ye yazılıyor
- [ ] Yeni açık port bildirim gönderiyor

### Dependencies

- PostgreSQL instance
- Docker host
- Network access to targets

---

## Sprint 2: Network Vulnerability 🔌

**Tarih**: Hafta 3-4  
**Tema**: OpenVAS ile Network Taraması

### Hedefler

| ID | Hedef | Öncelik | Story Points |
|----|-------|---------|--------------|
| S2.1 | OpenVAS stack deployment | P0 | 8 |
| S2.2 | OpenVAS API entegrasyonu | P0 | 8 |
| S2.3 | Findings engine (dedup) | P0 | 8 |
| S2.4 | Severity hesaplama | P0 | 5 |
| S2.5 | Finding list UI | P1 | 5 |
| S2.6 | Email notification | P1 | 3 |

### Deliverables

```
✅ OpenVAS container stack running
✅ Scheduled weekly network scans
✅ Findings deduplicated and stored
✅ Risk score calculation working
✅ Critical finding email alerts
```

### Definition of Done

- [ ] OpenVAS taraması başarıyla tamamlanıyor
- [ ] Findings tekilleştiriliyor
- [ ] Risk skoru doğru hesaplanıyor
- [ ] Critical bulgular email ile bildiriliyor

### Dependencies

- Sprint 1 complete
- OpenVAS license/signatures updated
- Network rules for OpenVAS runner

---

## Sprint 3: Web Scanning Basic 🌐

**Tarih**: Hafta 5-6  
**Tema**: ZAP ile Unauthenticated Web Taraması

### Hedefler

| ID | Hedef | Öncelik | Story Points |
|----|-------|---------|--------------|
| S3.1 | ZAP runner deployment | P0 | 5 |
| S3.2 | Scan profile management | P0 | 8 |
| S3.3 | ZAP Automation Framework | P0 | 8 |
| S3.4 | Web finding parser | P0 | 5 |
| S3.5 | Rate limiting | P0 | 5 |
| S3.6 | Scan history UI | P1 | 5 |

### Deliverables

```
✅ ZAP container deployed
✅ Baseline + Full scan profiles
✅ Unauthenticated web scanning
✅ OWASP Top 10 detection
✅ Rate limiting for prod targets
```

### Definition of Done

- [ ] ZAP spider + passive scan çalışıyor
- [ ] ZAP active scan çalışıyor (safe mode)
- [ ] Web bulgular findings tablosunda
- [ ] Rate limit prod'da etkili

### Dependencies

- Sprint 2 complete
- ZAP licenses/policies
- Test web application for validation

---

## Sprint 4: Authenticated Scanning 🔐

**Tarih**: Hafta 7-8  
**Tema**: ZAP Authenticated Taramalar

### Hedefler

| ID | Hedef | Öncelik | Story Points |
|----|-------|---------|--------------|
| S4.1 | Vault entegrasyonu | P0 | 8 |
| S4.2 | Auth config management | P0 | 8 |
| S4.3 | Form/JSON auth support | P0 | 5 |
| S4.4 | CSRF token handling | P0 | 5 |
| S4.5 | Session verification | P0 | 5 |
| S4.6 | Auth config UI | P1 | 5 |

### Deliverables

```
✅ HashiCorp Vault integrated
✅ Auth configuration for ZAP
✅ Login-protected page scanning
✅ CSRF token extraction
✅ Session management working
```

### Definition of Done

- [ ] Vault'tan credential alınabiliyor
- [ ] Auth config oluşturulabiliyor
- [ ] Login gerektiren sayfa taranabiliyor
- [ ] Session timeout handle ediliyor

### Dependencies

- Sprint 3 complete
- Vault instance
- Test accounts for target apps

---

## Sprint 5: AI Intelligence 🤖

**Tarih**: Hafta 9-10  
**Tema**: AI-Powered Triage

### Hedefler

| ID | Hedef | Öncelik | Story Points |
|----|-------|---------|--------------|
| S5.1 | AI service deployment | P0 | 8 |
| S5.2 | False-positive scoring | P0 | 8 |
| S5.3 | Exploitability analysis | P0 | 8 |
| S5.4 | Remediation suggestions | P0 | 5 |
| S5.5 | Attack surface detection | P1 | 8 |
| S5.6 | AI results integration | P0 | 5 |

### Deliverables

```
✅ FastAPI AI service running
✅ LLM model loaded
✅ FP scoring on new findings
✅ Exploitability in finding detail
✅ Remediation in finding detail
✅ Attack surface change alerts
```

### Definition of Done

- [ ] AI /analyze/finding endpoint çalışıyor
- [ ] Her yeni finding için AI çağrılıyor
- [ ] FP score UI'da görünüyor
- [ ] Remediation önerileri görünüyor
- [ ] Attack surface değişimi alarm veriyor

### Dependencies

- Sprint 4 complete
- GPU server (optional) or Azure OpenAI
- Training data preparation

---

## Sprint 6: Dashboard & Governance 📊

**Tarih**: Hafta 11-12  
**Tema**: Yönetici Dashboard ve Raporlama

### Hedefler

| ID | Hedef | Öncelik | Story Points |
|----|-------|---------|--------------|
| S6.1 | Executive dashboard | P0 | 8 |
| S6.2 | Trend charts | P0 | 5 |
| S6.3 | Owner-based views | P0 | 5 |
| S6.4 | SLA tracking | P0 | 5 |
| S6.5 | PDF report generation | P1 | 8 |
| S6.6 | Jira integration | P1 | 5 |

### Deliverables

```
✅ Executive dashboard live
✅ 30-day trend visualization
✅ Top 10 risky systems
✅ SLA breach alerts
✅ Monthly PDF reports
✅ Jira ticket creation
```

### Definition of Done

- [ ] Dashboard 2 saniyede yükleniyor
- [ ] Tüm metrikler gerçek veriden
- [ ] PDF rapor indirilebiliyor
- [ ] Jira'da ticket oluşuyor

### Dependencies

- Sprint 5 complete
- Chart.js or similar
- Jira API credentials

---

## Milestone Summary

| Milestone | Date | Key Outcome |
|-----------|------|-------------|
| **M1** | Week 2 | Asset + Nmap operational |
| **M2** | Week 4 | Network vuln scanning |
| **M3** | Week 6 | Web scanning (unauth) |
| **M4** | Week 8 | Authenticated scanning |
| **M5** | Week 10 | AI-powered triage |
| **M6** | Week 12 | Production ready |

---

## Risk Register

| Risk | Impact | Mitigation |
|------|--------|------------|
| OpenVAS performance issues | Delay | Pre-size VMs, test early |
| Vault integration complexity | Delay | Involve security early |
| AI model accuracy | Quality | Start with simple rules |
| Network access issues | Delay | Firewall rules in Week 0 |

---

## Post-90 Day Roadmap

| Quarter | Focus |
|---------|-------|
| Q2 | Nuclei integration, API scanning |
| Q3 | Kubernetes scanning, container images |
| Q4 | Cloud asset discovery, multi-tenant |

---

*Bu doküman Z-CEP 90 günlük yol haritasıdır.*
