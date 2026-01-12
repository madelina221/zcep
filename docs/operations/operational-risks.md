# Z-CEP: Operasyonel Riskler ve Önlemler

> **Versiyon**: 1.0  
> **Tarih**: 2026-01-08

---

## 1. Risk Kategorileri

```
┌─────────────────────────────────────────────────────────────┐
│                    RISK CATEGORIES                           │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│   ┌───────────────┐  ┌───────────────┐  ┌───────────────┐   │
│   │  OPERATIONAL  │  │   SECURITY    │  │   COMPLIANCE  │   │
│   │    RISKS      │  │    RISKS      │  │     RISKS     │   │
│   └───────────────┘  └───────────────┘  └───────────────┘   │
│                                                              │
│   • System outage    • Credential leak  • Audit failure    │
│   • Performance      • Unauthorized     • Data retention   │
│   • Resource exhaust • Attack surface   • Privacy          │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

---

## 2. Operasyonel Riskler

### 2.1 Production Sistemleri Etkileme

| Risk | Olasılık | Etki | Genel Risk |
|------|----------|------|------------|
| Tarama kaynaklı performans düşüşü | Yüksek | Orta | **YÜKSEK** |
| Servis çökmesi | Düşük | Kritik | **ORTA** |
| Database lock | Düşük | Yüksek | **ORTA** |

**Önlemler:**

```yaml
# Rate limiting configuration
production:
  max_requests_per_second: 10
  max_concurrent_connections: 5
  scan_window: "22:00-06:00"
  auto_pause_on_error: true
  error_threshold: 10  # 10 hata sonrası duraklat

# Circuit breaker
circuit_breaker:
  enabled: true
  failure_threshold: 5
  recovery_timeout: 300  # 5 dakika
```

**İzleme:**

- [ ] Target sistem CPU/memory monitoring
- [ ] Response time tracking during scan
- [ ] Auto-pause on degradation

### 2.2 Network Congestion

| Risk | Olasılık | Etki | Genel Risk |
|------|----------|------|------------|
| Bandwidth tüketimi | Orta | Orta | **ORTA** |
| Firewall overload | Düşük | Yüksek | **ORTA** |

**Önlemler:**

```yaml
network:
  bandwidth_limit: 10Mbps
  parallel_hosts: 5
  delay_between_requests: 100ms
```

### 2.3 Scanner Kaynak Tüketimi

| Risk | Olasılık | Etki | Genel Risk |
|------|----------|------|------------|
| Memory exhaustion | Orta | Orta | **ORTA** |
| CPU spike | Yüksek | Düşük | **DÜŞÜK** |
| Disk full | Düşük | Yüksek | **ORTA** |

**Önlemler:**

```yaml
# Docker resource limits
services:
  zap:
    deploy:
      resources:
        limits:
          cpus: '2'
          memory: 4G
        reservations:
          cpus: '1'
          memory: 2G
  
  openvas:
    deploy:
      resources:
        limits:
          cpus: '4'
          memory: 8G
```

**Disk yönetimi:**

```bash
# Cleanup script - daily cron
find /var/z-cep/scans -type f -mtime +30 -delete
find /var/z-cep/logs -type f -mtime +90 -delete
```

---

## 3. Güvenlik Riskleri

### 3.1 Credential Exposure

| Risk | Olasılık | Etki | Genel Risk |
|------|----------|------|------------|
| Log'lara credential yazılması | Orta | Kritik | **YÜKSEK** |
| Yetkisiz credential erişimi | Düşük | Kritik | **ORTA** |

**Önlemler:**

```python
# Sensitive data filtering in logs
SENSITIVE_PATTERNS = [
    r'password["\s:=]+[^\s,}]+',
    r'token["\s:=]+[^\s,}]+',
    r'api[_-]?key["\s:=]+[^\s,}]+',
    r'Authorization:\s*Bearer\s+\S+',
]

def sanitize_log(message: str) -> str:
    for pattern in SENSITIVE_PATTERNS:
        message = re.sub(pattern, '[REDACTED]', message, flags=re.IGNORECASE)
    return message
```

**Vault politikası:**

```hcl
# vault-policy.hcl
path "secret/z-cep/auth/*" {
  capabilities = ["read"]
  # Only z-cep-runner service account
  allowed_parameters = {
    "service_account" = ["z-cep-runner"]
  }
}
```

### 3.2 Platform Attack Surface

| Risk | Olasılık | Etki | Genel Risk |
|------|----------|------|------------|
| Z-CEP platform compromise | Düşük | Kritik | **ORTA** |
| Runner node compromise | Düşük | Yüksek | **ORTA** |

**Önlemler:**

- [ ] mTLS between all components
- [ ] Network isolation (VLAN)
- [ ] Regular security updates
- [ ] Principle of least privilege

```yaml
# Network policy (K8s)
apiVersion: networking.k8s.io/v1
kind: NetworkPolicy
metadata:
  name: z-cep-api
spec:
  podSelector:
    matchLabels:
      app: z-cep-api
  policyTypes:
    - Ingress
    - Egress
  ingress:
    - from:
        - podSelector:
            matchLabels:
              app: z-cep-web
      ports:
        - protocol: TCP
          port: 5000
```

### 3.3 Scan Data Leakage

| Risk | Olasılık | Etki | Genel Risk |
|------|----------|------|------------|
| Sensitive data in scan results | Orta | Orta | **ORTA** |
| Raw output exposure | Düşük | Orta | **DÜŞÜK** |

**Önlemler:**

```python
# PII detection in scan results
def redact_sensitive_data(finding: dict) -> dict:
    # Credit card patterns
    finding['evidence'] = re.sub(
        r'\b\d{4}[\s-]?\d{4}[\s-]?\d{4}[\s-]?\d{4}\b',
        '[CREDIT_CARD_REDACTED]',
        finding['evidence']
    )
    # Email addresses in unexpected places
    # SSN-like patterns
    # etc.
    return finding
```

---

## 4. Compliance Riskleri

### 4.1 Audit Trail Gaps

| Risk | Olasılık | Etki | Genel Risk |
|------|----------|------|------------|
| Eksik audit log | Düşük | Yüksek | **ORTA** |
| Log tampering | Düşük | Kritik | **ORTA** |

**Önlemler:**

```yaml
# Immutable logging
logging:
  destination: 
    - type: elasticsearch
      index: z-cep-audit
      immutable: true
    - type: s3
      bucket: z-cep-audit-backup
      worm: true  # Write Once Read Many
  
  retention:
    audit: 7years
    operational: 1year
```

### 4.2 Scan Without Authorization

| Risk | Olasılık | Etki | Genel Risk |
|------|----------|------|------------|
| Unauthorized target scanning | Düşük | Kritik | **ORTA** |

**Önlemler:**

```python
# Pre-scan authorization check
class ScanAuthorizationService:
    def authorize_scan(self, asset: Asset, user: User) -> bool:
        # 1. Asset must exist in inventory
        if not asset.is_active:
            raise UnauthorizedScanException("Asset not in active inventory")
        
        # 2. Owner must be defined
        if not asset.owner_email:
            raise UnauthorizedScanException("Asset has no defined owner")
        
        # 3. User must have permission
        if not self.user_can_scan(user, asset):
            raise UnauthorizedScanException("User not authorized for this asset")
        
        # 4. Production requires additional approval
        if asset.environment == "prod":
            if not self.has_prod_approval(asset, user):
                raise UnauthorizedScanException("Production scan requires approval")
        
        # 5. Log authorization
        self.audit_log.log_authorization(user, asset, "APPROVED")
        
        return True
```

### 4.3 Data Retention Violation

| Risk | Olasılık | Etki | Genel Risk |
|------|----------|------|------------|
| Findings retained too long | Orta | Orta | **ORTA** |
| Evidence not properly deleted | Orta | Orta | **ORTA** |

**Önlemler:**

```sql
-- Automated data retention
CREATE OR REPLACE FUNCTION enforce_retention() RETURNS void AS $$
BEGIN
    -- Archive old findings (> 5 years)
    INSERT INTO findings_archive
    SELECT * FROM findings 
    WHERE created_at < NOW() - INTERVAL '5 years';
    
    DELETE FROM findings 
    WHERE created_at < NOW() - INTERVAL '5 years';
    
    -- Delete old evidences (> 2 years)
    DELETE FROM evidences 
    WHERE created_at < NOW() - INTERVAL '2 years';
    
    -- Delete old scan outputs (> 1 year)
    DELETE FROM scan_runs 
    WHERE completed_at < NOW() - INTERVAL '1 year'
    AND raw_output_path IS NOT NULL;
END;
$$ LANGUAGE plpgsql;

-- Schedule monthly
SELECT cron.schedule('retention-cleanup', '0 3 1 * *', 'SELECT enforce_retention()');
```

---

## 5. Risk Azaltma Matrisi

| Risk | Önlem | Uygulama | Sorumlu | Deadline |
|------|-------|----------|---------|----------|
| Prod etkileme | Rate limiting | ✅ | Platform Team | Sprint 1 |
| Credential leak | Vault integration | ✅ | Security Team | Sprint 1 |
| Audit gaps | Immutable logging | ✅ | Platform Team | Sprint 1 |
| Scanner crash | Circuit breaker | ✅ | Platform Team | Sprint 2 |
| Network congestion | Bandwidth limits | ⏳ | Network Team | Sprint 2 |
| Data retention | Automated cleanup | ⏳ | DBA | Sprint 3 |

---

## 6. Incident Response

### 6.1 Scan-Caused Outage

```
┌─────────────────────────────────────────────────────────────┐
│              SCAN OUTAGE RESPONSE FLOW                       │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  1. DETECT                                                   │
│     • Monitoring alert                                       │
│     • User report                                            │
│                                                              │
│  2. STOP                                                     │
│     • Auto-pause triggers OR                                 │
│     • Manual: POST /scans/{id}/cancel                        │
│                                                              │
│  3. ASSESS                                                   │
│     • Check target system health                             │
│     • Identify affected users                                │
│                                                              │
│  4. COMMUNICATE                                              │
│     • Notify asset owner                                     │
│     • Update incident ticket                                 │
│                                                              │
│  5. RECOVER                                                  │
│     • Wait for target stabilization                          │
│     • Adjust scan parameters                                 │
│                                                              │
│  6. REVIEW                                                   │
│     • Post-incident review                                   │
│     • Update rate limits                                     │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

### 6.2 Credential Compromise

```
┌─────────────────────────────────────────────────────────────┐
│            CREDENTIAL COMPROMISE RESPONSE                    │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  IMMEDIATE (0-1 hour):                                       │
│  • Revoke Vault tokens                                       │
│  • Rotate affected credentials                               │
│  • Disable test accounts                                     │
│                                                              │
│  SHORT-TERM (1-24 hours):                                    │
│  • Audit all credential access                               │
│  • Check for unauthorized scans                              │
│  • Notify security team                                      │
│                                                              │
│  LONG-TERM:                                                  │
│  • Root cause analysis                                       │
│  • Improve controls                                          │
│  • Update procedures                                         │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

---

## 7. Monitoring Dashboard

### 7.1 Operational Health Metrics

| Metric | Warning | Critical | Action |
|--------|---------|----------|--------|
| Scan failure rate | > 10% | > 25% | Investigate scanner |
| Queue length | > 50 | > 100 | Scale runners |
| DB connections | > 80% | > 95% | Connection pool |
| Disk usage | > 70% | > 85% | Cleanup or expand |
| Memory usage | > 80% | > 90% | Restart or scale |

### 7.2 Security Health Metrics

| Metric | Warning | Critical | Action |
|--------|---------|----------|--------|
| Failed logins | > 5/min | > 20/min | Block IP |
| Unauthorized scan attempts | > 1 | > 5 | Investigate user |
| Vault access failures | > 3 | > 10 | Check credentials |

---

## 8. Perioodik Kontroller

### 8.1 Daily

- [ ] Check scan completion rates
- [ ] Review failed scans
- [ ] Monitor disk usage

### 8.2 Weekly

- [ ] Review error logs
- [ ] Check certificate expiry
- [ ] Validate backups

### 8.3 Monthly

- [ ] Rotate service credentials
- [ ] Review access permissions
- [ ] Update scanner signatures
- [ ] Test disaster recovery

### 8.4 Quarterly

- [ ] Security assessment of Z-CEP itself
- [ ] Penetration test of platform
- [ ] Compliance audit preparation

---

*Bu doküman Z-CEP operasyonel risk yönetimi referans dokümanıdır.*
