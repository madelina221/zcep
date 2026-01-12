# Z-CEP: Deployment Topolojisi

> **Versiyon**: 1.0  
> **Tarih**: 2026-01-08  
> **Ortam**: On-Premise / Kapalı Ağ

---

## 1. Genel Topoloji

```
┌─────────────────────────────────────────────────────────────────────────────────────┐
│                              KURUMSAL NETWORK                                        │
├─────────────────────────────────────────────────────────────────────────────────────┤
│                                                                                      │
│  ┌──────────────────────────────────────────────────────────────────────────────┐   │
│  │                                 DMZ                                           │   │
│  │  ┌─────────────────┐                                                          │   │
│  │  │   DMZ Runner    │  External web apps,                                      │   │
│  │  │  (ZAP + Nmap)   │  Internet-facing systems                                 │   │
│  │  └────────┬────────┘                                                          │   │
│  └───────────┼──────────────────────────────────────────────────────────────────┘   │
│              │                                                                       │
│              │ FW: Only scan traffic                                                │
│              │                                                                       │
│  ┌───────────┼──────────────────────────────────────────────────────────────────┐   │
│  │           │              SECURITY ZONE                                        │   │
│  │           ▼                                                                   │   │
│  │  ┌─────────────────────────────────────────────────────────────────────┐     │   │
│  │  │                    Z-CEP PLATFORM                                    │     │   │
│  │  │  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐                  │     │   │
│  │  │  │   Web UI    │  │  REST API   │  │ Orchestrator│                  │     │   │
│  │  │  │  (Next.js)  │  │  (.NET 9)   │  │  (Worker)   │                  │     │   │
│  │  │  └─────────────┘  └─────────────┘  └─────────────┘                  │     │   │
│  │  │                                                                      │     │   │
│  │  │  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐                  │     │   │
│  │  │  │ PostgreSQL  │  │    Redis    │  │ AI Service  │                  │     │   │
│  │  │  └─────────────┘  └─────────────┘  └─────────────┘                  │     │   │
│  │  └─────────────────────────────────────────────────────────────────────┘     │   │
│  │                                                                               │   │
│  │              ▲                    ▲                    ▲                      │   │
│  │              │                    │                    │                      │   │
│  │  ┌───────────┴──────┐  ┌─────────┴─────────┐  ┌──────┴──────────┐            │   │
│  │  │ Internal Runner  │  │   Prod Runner     │  │   Log Collector │            │   │
│  │  │ (ZAP+OVAS+Nmap)  │  │  (ZAP+OVAS+Nmap)  │  │  (ELK / Seq)    │            │   │
│  │  └──────────────────┘  └───────────────────┘  └─────────────────┘            │   │
│  └───────────────────────────────────────────────────────────────────────────────┘   │
│                                                                                      │
│  ┌───────────────────────────────────────────────────────────────────────────────┐  │
│  │                        INTERNAL NETWORK                                        │  │
│  │  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────┐                       │  │
│  │  │ Internal │  │ Internal │  │ Internal │  │ Internal │  ◄─── Scan Targets   │  │
│  │  │  App 1   │  │  App 2   │  │ Server 1 │  │ Server 2 │                       │  │
│  │  └──────────┘  └──────────┘  └──────────┘  └──────────┘                       │  │
│  └───────────────────────────────────────────────────────────────────────────────┘  │
│                                                                                      │
│  ┌───────────────────────────────────────────────────────────────────────────────┐  │
│  │                       PRODUCTION NETWORK                                       │  │
│  │  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────┐                       │  │
│  │  │  Prod    │  │  Prod    │  │  Prod    │  │  Prod    │  ◄─── Scan Targets   │  │
│  │  │  App 1   │  │  App 2   │  │ Server 1 │  │ Server 2 │      (Rate Limited)  │  │
│  │  └──────────┘  └──────────┘  └──────────┘  └──────────┘                       │  │
│  └───────────────────────────────────────────────────────────────────────────────┘  │
│                                                                                      │
└─────────────────────────────────────────────────────────────────────────────────────┘
```

---

## 2. Runner Dağılımı

### 2.1 DMZ Runner

**Amaç**: Internet-facing sistemlerin taranması

| Özellik | Değer |
|---------|-------|
| **Konum** | DMZ segment |
| **Scanners** | ZAP, Nmap |
| **Hedefler** | External web apps, public APIs |
| **Rate Limit** | 20 req/sec |
| **Zaman** | 7/24 (düşük trafik saatleri tercih) |

**Network Rules:**

```
# Inbound
ALLOW TCP 22 FROM security-zone (SSH)
ALLOW TCP 443 FROM z-cep-platform (API)

# Outbound
ALLOW TCP 80,443 TO dmz-targets
ALLOW TCP 1-65535 TO dmz-targets (Nmap scan)
DENY ALL
```

### 2.2 Internal Runner

**Amaç**: İç ağ sistemlerinin taranması

| Özellik | Değer |
|---------|-------|
| **Konum** | Security zone |
| **Scanners** | ZAP, OpenVAS, Nmap |
| **Hedefler** | Internal apps, development servers |
| **Rate Limit** | 50 req/sec |
| **Zaman** | 7/24 |

**Network Rules:**

```
# Inbound
ALLOW TCP 22 FROM z-cep-platform (SSH)
ALLOW TCP 443 FROM z-cep-platform (API)

# Outbound
ALLOW TCP/UDP ALL TO internal-network
DENY TO production-network
DENY ALL
```

### 2.3 Production Runner

**Amaç**: Production sistemlerinin güvenli taranması

| Özellik | Değer |
|---------|-------|
| **Konum** | Security zone (prod access) |
| **Scanners** | ZAP, OpenVAS, Nmap |
| **Hedefler** | Production systems |
| **Rate Limit** | 10 req/sec |
| **Zaman** | 22:00-06:00 (maintenance window) |

**Network Rules:**

```
# Inbound
ALLOW TCP 22 FROM z-cep-platform (SSH)
ALLOW TCP 443 FROM z-cep-platform (API)

# Outbound
ALLOW TCP 80,443,8080,8443 TO production-network
ALLOW TCP 22,3389 TO production-network (limited)
DENY ALL (default)
```

> [!CAUTION]
> Production runner sadece belirlenen zaman pencerelerinde tarama yapabilir. Rate limit aşılamaz.

---

## 3. Platform Bileşenleri

### 3.1 Core Platform Server

```yaml
# Minimum Requirements
CPU: 8 cores
RAM: 32 GB
Storage: 500 GB SSD
OS: Ubuntu 22.04 LTS / RHEL 9

# Services
- Z-CEP API (.NET 9)
- Z-CEP Orchestrator (Worker)
- Z-CEP Web UI (Next.js)
- Redis
- AI Service (FastAPI)
```

### 3.2 Database Server

```yaml
# Minimum Requirements
CPU: 8 cores
RAM: 64 GB
Storage: 1 TB SSD (RAID-10)
OS: Ubuntu 22.04 LTS / RHEL 9

# Services
- PostgreSQL 15
- pg_cron (scheduling)
- pgBackRest (backup)

# Replication
- Primary + 1 Standby (async)
```

### 3.3 Runner Nodes

```yaml
# Per Runner
CPU: 4 cores
RAM: 16 GB (32 GB for OpenVAS)
Storage: 100 GB SSD
OS: Ubuntu 22.04 LTS

# Docker Services per Node
- ZAP container
- OpenVAS stack (if applicable)
- Nmap container
```

---

## 4. Container Architecture

### 4.1 Docker Compose - Platform

```yaml
# docker-compose.platform.yml
version: '3.8'

services:
  api:
    image: z-cep/api:latest
    container_name: z-cep-api
    ports:
      - "5000:5000"
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - ConnectionStrings__Default=${DB_CONNECTION}
      - Redis__Connection=${REDIS_CONNECTION}
    depends_on:
      - redis
    deploy:
      resources:
        limits:
          cpus: '4'
          memory: 8G

  orchestrator:
    image: z-cep/orchestrator:latest
    container_name: z-cep-orchestrator
    environment:
      - ConnectionStrings__Default=${DB_CONNECTION}
      - Redis__Connection=${REDIS_CONNECTION}
    depends_on:
      - redis
      - api
    deploy:
      resources:
        limits:
          cpus: '2'
          memory: 4G

  web:
    image: z-cep/web:latest
    container_name: z-cep-web
    ports:
      - "3000:3000"
    environment:
      - API_URL=http://api:5000
    depends_on:
      - api

  redis:
    image: redis:7-alpine
    container_name: z-cep-redis
    volumes:
      - redis-data:/data
    command: redis-server --appendonly yes

  ai-service:
    image: z-cep/ai-service:latest
    container_name: z-cep-ai
    ports:
      - "8000:8000"
    volumes:
      - ./models:/models:ro
    environment:
      - MODEL_PATH=/models
    deploy:
      resources:
        limits:
          cpus: '4'
          memory: 8G

volumes:
  redis-data:

networks:
  default:
    name: z-cep-network
```

### 4.2 Docker Compose - Runner

```yaml
# docker-compose.runner.yml
version: '3.8'

services:
  zap:
    image: zaproxy/zap-stable:latest
    container_name: z-cep-zap
    ports:
      - "8080:8080"
    volumes:
      - zap-data:/zap/wrk
      - ./zap-configs:/zap/configs:ro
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

  nmap:
    image: instrumentisto/nmap:latest
    container_name: z-cep-nmap
    volumes:
      - nmap-results:/results
    entrypoint: ["tail", "-f", "/dev/null"]
    deploy:
      resources:
        limits:
          cpus: '1'
          memory: 1G

volumes:
  zap-data:
  openvas-data:
  gvmd-data:
  nmap-results:

networks:
  scanner-network:
    driver: bridge
```

---

## 5. Log Architecture

### 5.1 Log Akışı

```
┌─────────────────────────────────────────────────────────────┐
│                     LOG ARCHITECTURE                         │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────┐    │
│  │   API    │  │Orchestr. │  │  Runner  │  │    AI    │    │
│  │   Logs   │  │   Logs   │  │   Logs   │  │   Logs   │    │
│  └────┬─────┘  └────┬─────┘  └────┬─────┘  └────┬─────┘    │
│       │             │             │             │           │
│       └─────────────┴─────────────┴─────────────┘           │
│                           │                                  │
│                           ▼                                  │
│                  ┌──────────────┐                           │
│                  │   Filebeat   │                           │
│                  └───────┬──────┘                           │
│                          │                                   │
│                          ▼                                   │
│                  ┌──────────────┐                           │
│                  │ Logstash /   │                           │
│                  │    Seq       │                           │
│                  └───────┬──────┘                           │
│                          │                                   │
│           ┌──────────────┴──────────────┐                   │
│           ▼                             ▼                   │
│  ┌──────────────┐              ┌──────────────┐            │
│  │Elasticsearch │              │   Kibana /   │            │
│  │              │              │   Seq UI     │            │
│  └──────────────┘              └──────────────┘            │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

### 5.2 Log Format (Serilog)

```csharp
// Program.cs
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .Enrich.WithProperty("Application", "Z-CEP")
    .WriteTo.Console(new JsonFormatter())
    .WriteTo.Seq("http://seq:5341")
    .CreateLogger();
```

**Log yapısı:**

```json
{
  "@t": "2026-01-08T03:00:00.000Z",
  "@l": "Information",
  "@m": "Scan started for asset app.example.com",
  "Application": "Z-CEP",
  "SourceContext": "Z-CEP.Orchestrator.ScanService",
  "ScanId": "uuid",
  "AssetId": "uuid",
  "ScannerType": "zap",
  "UserId": "uuid",
  "CorrelationId": "uuid"
}
```

---

## 6. Backup Strategy

### 6.1 Database Backup

```yaml
# Backup Schedule
Full Backup: Daily at 02:00
Incremental: Every 4 hours
Retention: 30 days

# pgBackRest Configuration
[global]
repo1-path=/backup/z-cep
repo1-retention-full=4
process-max=4
compress-type=zst

[z-cep]
pg1-path=/var/lib/postgresql/15/main
```

### 6.2 Configuration Backup

```bash
# Daily backup of configs
0 3 * * * tar -czf /backup/config-$(date +%Y%m%d).tar.gz \
    /opt/z-cep/configs \
    /opt/z-cep/docker-compose*.yml \
    /opt/z-cep/models
```

### 6.3 Recovery RTO/RPO

| Senaryo | RPO | RTO |
|---------|-----|-----|
| Database failure | 4 saat | 2 saat |
| Platform failure | 0 (config) | 1 saat |
| Complete disaster | 24 saat | 8 saat |

---

## 7. High Availability (Opsiyonel)

### 7.1 Active-Passive Setup

```
┌─────────────────────────────────────────────────────────────┐
│                    HA ARCHITECTURE                           │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│            ┌─────────────────────┐                          │
│            │    Load Balancer    │                          │
│            │      (HAProxy)      │                          │
│            └──────────┬──────────┘                          │
│                       │                                      │
│         ┌─────────────┴─────────────┐                       │
│         ▼                           ▼                       │
│  ┌─────────────┐            ┌─────────────┐                │
│  │  Platform   │            │  Platform   │                │
│  │   Node 1    │            │   Node 2    │                │
│  │  (Active)   │            │  (Standby)  │                │
│  └──────┬──────┘            └──────┬──────┘                │
│         │                          │                        │
│         └──────────────────────────┘                        │
│                       │                                      │
│         ┌─────────────┴─────────────┐                       │
│         ▼                           ▼                       │
│  ┌─────────────┐            ┌─────────────┐                │
│  │  PostgreSQL │◄──────────►│  PostgreSQL │                │
│  │  (Primary)  │  Streaming │   (Standby) │                │
│  └─────────────┘  Replicatn └─────────────┘                │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

---

## 8. Monitoring

### 8.1 Health Endpoints

| Service | Endpoint | Check Interval |
|---------|----------|----------------|
| API | `/health` | 30 sec |
| Orchestrator | `/health` | 30 sec |
| AI Service | `/health` | 30 sec |
| ZAP | `http://localhost:8080/` | 30 sec |
| OpenVAS | GMP Connection | 60 sec |
| PostgreSQL | `pg_isready` | 30 sec |
| Redis | `PING` | 10 sec |

### 8.2 Key Metrics

| Metric | Alert Threshold |
|--------|-----------------|
| CPU Usage | > 85% for 5 min |
| Memory Usage | > 90% |
| Disk Usage | > 80% |
| API Response Time | > 2 sec P95 |
| Scan Queue Length | > 100 |
| Failed Scans | > 10% |

### 8.3 Prometheus + Grafana

```yaml
# prometheus.yml
scrape_configs:
  - job_name: 'z-cep-api'
    static_configs:
      - targets: ['api:5000']
    metrics_path: /metrics

  - job_name: 'z-cep-ai'
    static_configs:
      - targets: ['ai-service:8000']

  - job_name: 'postgres'
    static_configs:
      - targets: ['postgres-exporter:9187']

  - job_name: 'redis'
    static_configs:
      - targets: ['redis-exporter:9121']
```

---

## 9. Checklists

### 9.1 Pre-Deployment Checklist

- [ ] Network segmentation configured
- [ ] Firewall rules applied
- [ ] SSL certificates installed
- [ ] SSO integration tested
- [ ] Database initialized
- [ ] Backup configured and tested
- [ ] Monitoring configured
- [ ] Log collection active

### 9.2 Post-Deployment Checklist

- [ ] Health checks passing
- [ ] Sample scan executed
- [ ] Findings visible in dashboard
- [ ] Notifications working
- [ ] Audit logs being recorded
- [ ] Backup recovery tested

---

*Bu doküman Z-CEP deployment topolojisinin referans dokümanıdır.*
