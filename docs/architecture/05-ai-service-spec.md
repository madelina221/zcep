# Z-CEP: AI Servis Spesifikasyonu

> **Versiyon**: 1.0  
> **Tarih**: 2026-01-08  
> **Teknoloji**: Python + FastAPI

---

## 1. Servis Genel Bakış

### 1.1 Amaç

AI Servisi, Z-CEP platformuna karar desteği sağlayan bağımsız bir mikroservistir.

> [!IMPORTANT]
> AI karar verici değil, karar destekçisidir. Son söz her zaman insan + politika.

### 1.2 Yetenekler

| Yetenek | Açıklama | Öncelik |
|---------|----------|---------|
| **False-Positive Scoring** | Bulgunun gerçek mi yoksa yanlış pozitif mi olduğunu skorlar | P0 |
| **Exploitability Analysis** | Açığın pratikte sömürülebilirliğini değerlendirir | P0 |
| **Remediation Generator** | Teknoloji stack'e göre düzeltme önerisi üretir | P0 |
| **Attack Surface Detection** | Endpoint/port değişimlerini tespit eder | P1 |

### 1.3 AI Yapmaz

- ❌ Tarama yapmaz
- ❌ Payload üretmez
- ❌ Exploit çalıştırmaz
- ❌ Kesin karar vermez (sadece skor/öneri)

---

## 2. Mimari

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                            AI SERVICE                                        │
├─────────────────────────────────────────────────────────────────────────────┤
│                                                                              │
│  ┌─────────────────────────────────────────────────────────────────────┐    │
│  │                         FastAPI Application                          │    │
│  │  ┌───────────────┐  ┌───────────────┐  ┌───────────────┐            │    │
│  │  │ /analyze/*    │  │ /health       │  │ /metrics      │            │    │
│  │  └───────────────┘  └───────────────┘  └───────────────┘            │    │
│  └─────────────────────────────────────────────────────────────────────┘    │
│                                     │                                        │
│  ┌─────────────────────────────────────────────────────────────────────┐    │
│  │                       Analysis Engines                               │    │
│  │  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐  ┌───────────┐   │    │
│  │  │     FP      │  │Exploitabil- │  │ Remediation │  │  Attack   │   │    │
│  │  │   Scorer    │  │ity Analyzer │  │  Generator  │  │  Surface  │   │    │
│  │  └─────────────┘  └─────────────┘  └─────────────┘  └───────────┘   │    │
│  └─────────────────────────────────────────────────────────────────────┘    │
│                                     │                                        │
│  ┌─────────────────────────────────────────────────────────────────────┐    │
│  │                         Model Adapters                               │    │
│  │  ┌─────────────────┐  ┌─────────────────┐  ┌─────────────────┐      │    │
│  │  │   Local LLM    │  │   Azure OpenAI  │  │  Custom ML      │      │    │
│  │  │ (Llama/Mistral)│  │   (Optional)    │  │  (Historical)   │      │    │
│  │  └─────────────────┘  └─────────────────┘  └─────────────────┘      │    │
│  └─────────────────────────────────────────────────────────────────────┘    │
│                                                                              │
└─────────────────────────────────────────────────────────────────────────────┘
```

---

## 3. API Endpoints

### 3.1 Health Check

```http
GET /health
```

**Response:**

```json
{
  "status": "healthy",
  "version": "1.0.0",
  "models": {
    "llm": "llama-3-8b",
    "fp_classifier": "v2.1",
    "status": "loaded"
  },
  "uptime_seconds": 86400
}
```

---

### 3.2 Analyze Finding

Ana analiz endpoint'i - tek bulgu analizi.

```http
POST /analyze/finding
```

**Request:**

```json
{
  "finding_id": "550e8400-e29b-41d4-a716-446655440000",
  "scanner_type": "zap",
  "raw_output": {
    "alert": "SQL Injection",
    "risk": "High",
    "confidence": "Medium",
    "url": "https://app.example.com/api/login",
    "param": "username",
    "attack": "' OR '1'='1",
    "evidence": "SQL syntax error in response",
    "cweid": 89,
    "wascid": 19,
    "description": "SQL injection may be possible...",
    "solution": "Use parameterized queries...",
    "reference": "https://owasp.org/..."
  },
  "asset_context": {
    "asset_id": "550e8400-e29b-41d4-a716-446655440001",
    "hostname": "app.example.com",
    "technology_stack": {
      "web_server": "nginx/1.18",
      "runtime": "java/17",
      "framework": "spring-boot/3.0",
      "database": "postgresql/14"
    },
    "environment": "production",
    "criticality": "critical",
    "internet_exposed": true,
    "auth_required": true
  },
  "historical_data": {
    "previous_occurrences": 0,
    "last_seen": null,
    "was_previously_fp": false,
    "similar_findings_fp_rate": 0.12
  }
}
```

**Response:**

```json
{
  "finding_id": "550e8400-e29b-41d4-a716-446655440000",
  "analysis": {
    "false_positive": {
      "score": 0.08,
      "confidence": 0.92,
      "reasoning": "SQL error message in response confirms injection vulnerability. Scanner attack payload caused database error, indicating lack of input sanitization. Spring Boot with PostgreSQL is a confirmed vulnerable configuration when using string concatenation in queries.",
      "contributing_factors": [
        {
          "factor": "evidence_quality",
          "weight": 0.4,
          "value": "strong",
          "explanation": "SQL syntax error in response is definitive evidence"
        },
        {
          "factor": "scanner_confidence",
          "weight": 0.2,
          "value": "medium",
          "explanation": "ZAP medium confidence but with strong evidence"
        },
        {
          "factor": "historical_fp_rate",
          "weight": 0.2,
          "value": "low",
          "explanation": "12% FP rate for similar findings"
        },
        {
          "factor": "technology_match",
          "weight": 0.2,
          "value": "confirmed",
          "explanation": "Java/Spring with PostgreSQL known vulnerable pattern"
        }
      ]
    },
    "exploitability": {
      "score": 0.92,
      "business_impact": "critical",
      "reasoning": "Internet-facing login endpoint with SQL injection allows authentication bypass and potential data exfiltration. Production environment with critical classification means customer data at risk.",
      "attack_vectors": [
        {
          "vector": "authentication_bypass",
          "likelihood": "high",
          "description": "Attacker can bypass login using simple payloads"
        },
        {
          "vector": "data_exfiltration",
          "likelihood": "high",
          "description": "UNION-based injection could extract user data"
        },
        {
          "vector": "privilege_escalation",
          "likelihood": "medium",
          "description": "May be able to modify user roles in database"
        }
      ],
      "mitigating_factors": [
        "Requires attacker to reach login page",
        "No evidence of blind/time-based, likely easier to detect"
      ]
    },
    "remediation": {
      "summary": "Replace string concatenation with PreparedStatement in Spring Data JPA",
      "priority": "immediate",
      "estimated_effort": "4-8 hours",
      "steps": [
        {
          "order": 1,
          "action": "Identify all SQL queries using string concatenation",
          "command": "grep -r \"\\\"SELECT.*+\" src/",
          "notes": "Look for string concatenation in repository classes"
        },
        {
          "order": 2,
          "action": "Replace with parameterized queries",
          "code_before": "String sql = \"SELECT * FROM users WHERE username='\" + username + \"'\";",
          "code_after": "@Query(\"SELECT u FROM User u WHERE u.username = :username\")\nUser findByUsername(@Param(\"username\") String username);",
          "notes": "Use Spring Data JPA @Query annotation"
        },
        {
          "order": 3,
          "action": "Add input validation layer",
          "code_example": "@Pattern(regexp = \"^[a-zA-Z0-9_]+$\", message = \"Invalid username format\")\nprivate String username;",
          "notes": "Add Bean Validation annotations to DTO"
        },
        {
          "order": 4,
          "action": "Enable WAF SQL injection rules",
          "notes": "Configure nginx ModSecurity or cloud WAF as defense in depth"
        },
        {
          "order": 5,
          "action": "Add SQL injection specific test cases",
          "code_example": "@Test\nvoid testSqlInjectionPrevention() {\n  // Test with malicious payloads\n}",
          "notes": "Add to integration test suite"
        }
      ],
      "references": [
        {
          "title": "OWASP SQL Injection Prevention Cheat Sheet",
          "url": "https://cheatsheetseries.owasp.org/cheatsheets/SQL_Injection_Prevention_Cheat_Sheet.html"
        },
        {
          "title": "Spring Data JPA Query Methods",
          "url": "https://docs.spring.io/spring-data/jpa/docs/current/reference/html/#jpa.query-methods"
        }
      ]
    },
    "priority_recommendation": "immediate",
    "confidence": 0.94,
    "model_version": "1.0.0",
    "processing_time_ms": 1250
  },
  "processed_at": "2026-01-08T03:00:00Z"
}
```

---

### 3.3 Batch Analysis

Toplu bulgu analizi.

```http
POST /analyze/batch
```

**Request:**

```json
{
  "findings": [
    { "finding_id": "uuid1", "scanner_type": "zap", "raw_output": {...}, "asset_context": {...} },
    { "finding_id": "uuid2", "scanner_type": "zap", "raw_output": {...}, "asset_context": {...} }
  ],
  "options": {
    "skip_remediation": false,
    "parallel": true
  }
}
```

**Response:**

```json
{
  "results": [
    { "finding_id": "uuid1", "analysis": {...} },
    { "finding_id": "uuid2", "analysis": {...} }
  ],
  "summary": {
    "total": 2,
    "processed": 2,
    "failed": 0,
    "avg_processing_time_ms": 1100
  },
  "processed_at": "2026-01-08T03:00:00Z"
}
```

---

### 3.4 Attack Surface Analysis

Attack surface değişim analizi.

```http
POST /analyze/attack-surface
```

**Request:**

```json
{
  "asset_id": "550e8400-e29b-41d4-a716-446655440001",
  "asset_info": {
    "hostname": "app.example.com",
    "environment": "production",
    "criticality": "critical"
  },
  "current_scan": {
    "scan_id": "uuid",
    "scan_date": "2026-01-08T00:00:00Z",
    "endpoints": [
      { "url": "/api/users", "methods": ["GET", "POST"] },
      { "url": "/api/login", "methods": ["POST"] },
      { "url": "/api/admin", "methods": ["GET", "POST", "DELETE"] },
      { "url": "/api/admin/users", "methods": ["GET", "POST"] }
    ],
    "open_ports": [80, 443, 8080, 8443],
    "technologies": {
      "web_server": "nginx/1.19",
      "runtime": "java/17",
      "database": "postgresql/14"
    }
  },
  "baseline_scan": {
    "scan_id": "uuid",
    "scan_date": "2025-12-08T00:00:00Z",
    "endpoints": [
      { "url": "/api/users", "methods": ["GET", "POST"] },
      { "url": "/api/login", "methods": ["POST"] }
    ],
    "open_ports": [80, 443],
    "technologies": {
      "web_server": "nginx/1.18",
      "runtime": "java/17",
      "database": "postgresql/14"
    }
  }
}
```

**Response:**

```json
{
  "asset_id": "550e8400-e29b-41d4-a716-446655440001",
  "analysis": {
    "changes_detected": true,
    "risk_delta": "+35%",
    "overall_risk_level": "high",
    "summary": "Significant attack surface expansion detected. New admin panel exposed with DELETE capabilities, plus two additional ports opened.",
    "endpoint_changes": {
      "added": [
        {
          "url": "/api/admin",
          "methods": ["GET", "POST", "DELETE"],
          "risk": "critical",
          "reasoning": "Admin panel with DELETE capability exposed. Requires immediate auth verification.",
          "recommendations": [
            "Verify admin panel requires authentication",
            "Confirm role-based access control is enforced",
            "Add rate limiting to prevent brute force",
            "Consider IP whitelisting for admin access"
          ]
        },
        {
          "url": "/api/admin/users",
          "methods": ["GET", "POST"],
          "risk": "high",
          "reasoning": "User management endpoint exposed. Potential for privilege escalation if not properly secured.",
          "recommendations": [
            "Verify only admin roles can access",
            "Add audit logging for all operations"
          ]
        }
      ],
      "removed": [],
      "modified": []
    },
    "port_changes": {
      "added": [
        {
          "port": 8080,
          "risk": "medium",
          "reasoning": "HTTP-alt port opened. Often used for development/debug services.",
          "recommendations": [
            "Verify this is intentional",
            "If development port, restrict to internal network",
            "Ensure same security as port 80"
          ]
        },
        {
          "port": 8443,
          "risk": "low",
          "reasoning": "HTTPS-alt port. Lower risk if TLS configured properly.",
          "recommendations": [
            "Verify TLS configuration matches port 443",
            "Check certificate validity"
          ]
        }
      ],
      "removed": []
    },
    "technology_changes": {
      "updated": [
        {
          "component": "web_server",
          "from": "nginx/1.18",
          "to": "nginx/1.19",
          "risk": "info",
          "reasoning": "Minor version update. Review release notes for security fixes."
        }
      ]
    },
    "trend_analysis": {
      "endpoint_growth_30d": "+100%",
      "port_growth_30d": "+100%",
      "anomaly_detected": true,
      "anomaly_description": "Unusual expansion rate. Previous 30-day average was 0% growth."
    },
    "priority_actions": [
      {
        "priority": 1,
        "action": "Verify /api/admin authentication and authorization",
        "rationale": "Admin panel with DELETE extremely dangerous if unprotected"
      },
      {
        "priority": 2,
        "action": "Review port 8080 purpose and restrict access",
        "rationale": "Development ports should not be exposed in production"
      },
      {
        "priority": 3,
        "action": "Schedule full authenticated scan of new endpoints",
        "rationale": "New functionality needs security assessment"
      }
    ]
  },
  "processed_at": "2026-01-08T03:00:00Z"
}
```

---

## 4. Model Configuration

### 4.1 Model Hierarchy

```yaml
# config/models.yaml
models:
  primary:
    type: local_llm
    name: llama-3-8b-instruct
    path: /models/llama-3-8b-instruct
    parameters:
      temperature: 0.1
      max_tokens: 2048
      top_p: 0.9
  
  fallback:
    type: azure_openai
    endpoint: https://z-cep-ai.openai.azure.com
    deployment: gpt-4-turbo
    api_version: "2024-02-15-preview"
    # API key from environment: AZURE_OPENAI_KEY

  specialized:
    fp_classifier:
      type: sklearn
      path: /models/fp_classifier_v2.pkl
      version: 2.1
    
    exploitability_model:
      type: xgboost
      path: /models/exploitability_v1.pkl
      version: 1.0
```

### 4.2 Prompt Templates

```python
# prompts/finding_analysis.py

FP_ANALYSIS_PROMPT = """
You are a security expert analyzing a vulnerability finding from an automated scanner.

## Finding Details
Scanner: {scanner_type}
Vulnerability: {title}
Severity: {severity}
Confidence: {confidence}
URL: {url}
Parameter: {param}
Evidence: {evidence}

## Asset Context
Technology Stack: {technology_stack}
Environment: {environment}
Internet Exposed: {internet_exposed}

## Historical Data
Previous FP Rate for Similar: {similar_fp_rate}%

## Task
Analyze if this is a true positive or false positive.

Respond in JSON format:
{{
  "is_false_positive": boolean,
  "confidence": 0.0-1.0,
  "reasoning": "detailed explanation",
  "contributing_factors": [...]
}}
"""

REMEDIATION_PROMPT = """
You are a security engineer providing remediation guidance.

## Vulnerability
Type: {vulnerability_type}
CWE: {cweid}
Description: {description}

## Target Environment
Runtime: {runtime}
Framework: {framework}
Database: {database}

## Task
Provide specific, actionable remediation steps for this technology stack.
Include code examples where applicable.

Respond in JSON format:
{{
  "summary": "one-line summary",
  "steps": [...],
  "code_examples": [...],
  "references": [...]
}}
"""
```

---

## 5. Training & Improvement

### 5.1 Feedback Loop

```
┌─────────────────────────────────────────────────────────────┐
│                    FEEDBACK LOOP                             │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  ┌──────────┐     ┌──────────┐     ┌──────────┐             │
│  │ AI Score │────►│  Human   │────►│ Feedback │             │
│  │          │     │ Decision │     │ Stored   │             │
│  └──────────┘     └──────────┘     └──────────┘             │
│                                           │                  │
│       ┌───────────────────────────────────┘                 │
│       │                                                      │
│       ▼                                                      │
│  ┌──────────┐     ┌──────────┐                              │
│  │ Monthly  │────►│  Model   │                              │
│  │ Retrain  │     │ Updated  │                              │
│  └──────────┘     └──────────┘                              │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

### 5.2 Feedback API

```http
POST /feedback
```

**Request:**

```json
{
  "finding_id": "uuid",
  "ai_prediction": {
    "false_positive_score": 0.08,
    "exploitability_score": 0.92
  },
  "human_decision": {
    "is_false_positive": false,
    "actual_severity": "critical",
    "was_exploited": false,
    "remediation_applied": true,
    "remediation_effective": true
  },
  "feedback_by": "user-uuid",
  "notes": "AI assessment was accurate"
}
```

### 5.3 Training Data Structure

```json
{
  "training_sample": {
    "id": "uuid",
    "finding_type": "sql_injection",
    "scanner_type": "zap",
    "raw_output": {...},
    "asset_context": {...},
    "labels": {
      "is_false_positive": false,
      "exploitability": 0.92,
      "actual_impact": "high"
    },
    "feedback_source": "human_review",
    "created_at": "2026-01-08T00:00:00Z"
  }
}
```

---

## 6. Performance Requirements

| Metric | Target | Measurement |
|--------|--------|-------------|
| Single finding analysis | < 3 sec | P95 latency |
| Batch analysis (10 findings) | < 15 sec | P95 latency |
| Attack surface analysis | < 5 sec | P95 latency |
| Availability | 99.5% | Monthly uptime |
| Accuracy (FP detection) | > 85% | Monthly accuracy |

---

## 7. Deployment

### 7.1 Docker Configuration

```dockerfile
# Dockerfile
FROM python:3.11-slim

WORKDIR /app

# Install dependencies
COPY requirements.txt .
RUN pip install --no-cache-dir -r requirements.txt

# Copy application
COPY . .

# Download/copy models
COPY models/ /models/

# Run with uvicorn
CMD ["uvicorn", "main:app", "--host", "0.0.0.0", "--port", "8000"]
```

### 7.2 Docker Compose

```yaml
# docker-compose.ai.yml
services:
  ai-service:
    build: ./ai-service
    container_name: z-cep-ai
    ports:
      - "8000:8000"
    volumes:
      - ./models:/models:ro
      - ./config:/app/config:ro
    environment:
      - MODEL_PATH=/models
      - LOG_LEVEL=INFO
      - AZURE_OPENAI_KEY=${AZURE_OPENAI_KEY}
    deploy:
      resources:
        limits:
          cpus: '4'
          memory: 8G
        reservations:
          devices:
            - driver: nvidia
              count: 1
              capabilities: [gpu]
    healthcheck:
      test: ["CMD", "curl", "-f", "http://localhost:8000/health"]
      interval: 30s
      timeout: 10s
      retries: 3
```

---

## 8. Security Considerations

### 8.1 Data Handling

- AI servisi hassas veri işlemez (credentials, PII)
- Raw output'lar loglanmaz, sadece analiz sonuçları
- Model eğitim verileri anonimleştirilir

### 8.2 Access Control

- Sadece Z-CEP backend erişebilir
- mTLS ile iletişim
- Rate limiting: 100 req/min

### 8.3 Audit

Tüm AI kararları loglanır:

```json
{
  "timestamp": "2026-01-08T03:00:00Z",
  "finding_id": "uuid",
  "model_version": "1.0.0",
  "prediction": {
    "fp_score": 0.08,
    "exploit_score": 0.92
  },
  "processing_time_ms": 1250
}
```

---

*Bu doküman Z-CEP AI Servis spesifikasyonunun referans dokümanıdır.*
