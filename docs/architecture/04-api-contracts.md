# Z-CEP: API Kontratları

> **Versiyon**: 1.0  
> **Tarih**: 2026-01-08  
> **Format**: OpenAPI 3.0 Compatible

---

## 1. API Genel Bakış

### 1.1 Base URLs

| Ortam | URL |
|-------|-----|
| Production | `https://z-cep.internal/api/v1` |
| Test | `https://z-cep-test.internal/api/v1` |

### 1.2 Authentication

```http
Authorization: Bearer <JWT_TOKEN>
```

JWT Token kurumsal SSO üzerinden alınır.

### 1.3 Common Response Format

```json
{
  "success": true,
  "data": { ... },
  "error": null,
  "meta": {
    "timestamp": "2026-01-08T03:00:00Z",
    "request_id": "uuid"
  }
}
```

### 1.4 Error Response

```json
{
  "success": false,
  "data": null,
  "error": {
    "code": "VALIDATION_ERROR",
    "message": "Invalid request parameters",
    "details": [
      { "field": "hostname", "message": "Required field" }
    ]
  },
  "meta": {
    "timestamp": "2026-01-08T03:00:00Z",
    "request_id": "uuid"
  }
}
```

---

## 2. Asset API

### 2.1 List Assets

```http
GET /assets
```

**Query Parameters:**

| Param | Type | Required | Description |
|-------|------|----------|-------------|
| `page` | int | No | Page number (default: 1) |
| `page_size` | int | No | Items per page (default: 20, max: 100) |
| `environment` | string | No | Filter: prod, staging, test, dev |
| `criticality` | string | No | Filter: critical, high, medium, low |
| `owner_email` | string | No | Filter by owner |
| `is_active` | bool | No | Filter active status |
| `search` | string | No | Search hostname/IP |

**Response:**

```json
{
  "success": true,
  "data": {
    "items": [
      {
        "id": "uuid",
        "hostname": "app.example.com",
        "ip_address": "10.0.1.50",
        "asset_type": "web",
        "environment": "prod",
        "owner_unit": "IT",
        "owner_email": "owner@example.com",
        "criticality": "high",
        "internet_exposed": true,
        "last_scan_date": "2026-01-07T22:00:00Z",
        "finding_summary": {
          "critical": 2,
          "high": 5,
          "medium": 12,
          "low": 8
        }
      }
    ],
    "pagination": {
      "page": 1,
      "page_size": 20,
      "total_items": 150,
      "total_pages": 8
    }
  }
}
```

### 2.2 Get Asset Detail

```http
GET /assets/{id}
```

**Response:**

```json
{
  "success": true,
  "data": {
    "id": "uuid",
    "hostname": "app.example.com",
    "ip_address": "10.0.1.50",
    "asset_type": "web",
    "environment": "prod",
    "owner_unit": "IT",
    "owner_team": "Platform Team",
    "owner_email": "owner@example.com",
    "criticality": "high",
    "internet_exposed": true,
    "auth_required": true,
    "technology_stack": {
      "web_server": "nginx/1.18",
      "runtime": "java/17",
      "database": "postgresql/14"
    },
    "scan_profile": {
      "id": "uuid",
      "name": "ZAP Full Scan"
    },
    "cmdb_sync_id": "CMDB-12345",
    "last_scan_date": "2026-01-07T22:00:00Z",
    "next_scheduled_scan": "2026-01-14T22:00:00Z",
    "created_at": "2025-06-15T10:00:00Z",
    "updated_at": "2026-01-07T22:30:00Z"
  }
}
```

### 2.3 Create Asset

```http
POST /assets
```

**Request Body:**

```json
{
  "hostname": "newapp.example.com",
  "ip_address": "10.0.1.100",
  "asset_type": "web",
  "environment": "prod",
  "owner_unit": "IT",
  "owner_team": "Platform Team",
  "owner_email": "owner@example.com",
  "criticality": "high",
  "internet_exposed": false,
  "auth_required": true,
  "technology_stack": {
    "web_server": "nginx",
    "runtime": "nodejs"
  },
  "scan_profile_id": "uuid"
}
```

### 2.4 Update Asset

```http
PUT /assets/{id}
```

### 2.5 Delete (Deactivate) Asset

```http
DELETE /assets/{id}
```

---

## 3. Scan API

### 3.1 List Scan Runs

```http
GET /scans
```

**Query Parameters:**

| Param | Type | Description |
|-------|------|-------------|
| `scanner_type` | string | zap, openvas, nmap |
| `status` | string | queued, running, completed, failed |
| `from_date` | datetime | Filter start date |
| `to_date` | datetime | Filter end date |

**Response:**

```json
{
  "success": true,
  "data": {
    "items": [
      {
        "id": "uuid",
        "scan_name": "Weekly ZAP Scan",
        "scanner_type": "zap",
        "trigger_type": "scheduled",
        "status": "completed",
        "started_at": "2026-01-07T22:00:00Z",
        "completed_at": "2026-01-07T23:15:00Z",
        "target_count": 25,
        "finding_count": 47,
        "new_finding_count": 3
      }
    ]
  }
}
```

### 3.2 Get Scan Detail

```http
GET /scans/{id}
```

**Response:**

```json
{
  "success": true,
  "data": {
    "id": "uuid",
    "scan_name": "Weekly ZAP Scan",
    "scanner_type": "zap",
    "scan_profile": {
      "id": "uuid",
      "name": "ZAP Full Scan"
    },
    "trigger_type": "scheduled",
    "triggered_by": {
      "id": "uuid",
      "display_name": "System"
    },
    "status": "completed",
    "started_at": "2026-01-07T22:00:00Z",
    "completed_at": "2026-01-07T23:15:00Z",
    "targets": [
      {
        "asset_id": "uuid",
        "hostname": "app.example.com",
        "status": "completed",
        "finding_count": 12
      }
    ],
    "finding_summary": {
      "critical": 1,
      "high": 5,
      "medium": 20,
      "low": 21
    },
    "runner_node": "zap-runner-01"
  }
}
```

### 3.3 Create Manual Scan

```http
POST /scans
```

**Request Body:**

```json
{
  "scan_name": "Ad-hoc Security Test",
  "scanner_type": "zap",
  "scan_profile_id": "uuid",
  "asset_ids": ["uuid1", "uuid2"],
  "priority": "high"
}
```

**Response:**

```json
{
  "success": true,
  "data": {
    "id": "uuid",
    "status": "queued",
    "estimated_start": "2026-01-08T03:15:00Z"
  }
}
```

### 3.4 Cancel Scan

```http
POST /scans/{id}/cancel
```

### 3.5 Get Scan Output

```http
GET /scans/{id}/output
```

Returns raw scanner output (XML/JSON).

---

## 4. Findings API

### 4.1 List Findings

```http
GET /findings
```

**Query Parameters:**

| Param | Type | Description |
|-------|------|-------------|
| `asset_id` | uuid | Filter by asset |
| `severity` | string | critical, high, medium, low, info |
| `status` | string | new, triaged, assigned, etc. |
| `scanner_type` | string | zap, openvas, nmap |
| `vulnerability_id` | string | CVE filter |
| `is_active` | bool | Active findings only |

**Response:**

```json
{
  "success": true,
  "data": {
    "items": [
      {
        "id": "uuid",
        "title": "SQL Injection - Login Form",
        "severity": "critical",
        "cvss_score": 9.8,
        "risk_score": 10.0,
        "status": "new",
        "asset": {
          "id": "uuid",
          "hostname": "app.example.com"
        },
        "endpoint": "/api/login",
        "first_seen_at": "2026-01-07T22:30:00Z",
        "occurrence_count": 1
      }
    ]
  }
}
```

### 4.2 Get Finding Detail

```http
GET /findings/{id}
```

**Response:**

```json
{
  "success": true,
  "data": {
    "id": "uuid",
    "title": "SQL Injection - Login Form",
    "description": "The login endpoint is vulnerable to SQL injection...",
    "severity": "critical",
    "cvss_score": 9.8,
    "cvss_vector": "CVSS:3.1/AV:N/AC:L/PR:N/UI:N/S:U/C:H/I:H/A:H",
    "risk_score": 10.0,
    "vulnerability_id": "CWE-89",
    "status": "new",
    "asset": {
      "id": "uuid",
      "hostname": "app.example.com",
      "environment": "prod",
      "criticality": "high"
    },
    "endpoint": "/api/login",
    "parameter": "username",
    "method": "POST",
    "evidences": [
      {
        "id": "uuid",
        "type": "request",
        "content": "POST /api/login HTTP/1.1\n..."
      },
      {
        "id": "uuid",
        "type": "response",
        "content": "HTTP/1.1 200 OK\n..."
      }
    ],
    "remediation_hint": "Use parameterized queries",
    "ai_analysis": {
      "false_positive_score": 0.05,
      "exploitability_score": 0.95,
      "remediation": {
        "summary": "Replace string concatenation with prepared statements",
        "steps": ["..."]
      }
    },
    "first_seen_at": "2026-01-07T22:30:00Z",
    "last_seen_at": "2026-01-07T22:30:00Z",
    "occurrence_count": 1,
    "scan_run": {
      "id": "uuid",
      "scan_name": "Weekly ZAP Scan"
    }
  }
}
```

### 4.3 Update Finding Status

```http
PATCH /findings/{id}/status
```

**Request Body:**

```json
{
  "status": "triaged",
  "reason": "Confirmed as valid finding"
}
```

### 4.4 Mark as False Positive

```http
POST /findings/{id}/false-positive
```

**Request Body:**

```json
{
  "reason": "Test environment, intentional vulnerable code for training"
}
```

### 4.5 Bulk Operations

```http
POST /findings/bulk
```

**Request Body:**

```json
{
  "action": "update_status",
  "finding_ids": ["uuid1", "uuid2"],
  "data": {
    "status": "triaged"
  }
}
```

---

## 5. Assignment API

### 5.1 Create Assignment

```http
POST /assignments
```

**Request Body:**

```json
{
  "finding_id": "uuid",
  "assigned_to": "uuid",
  "priority": "high",
  "sla_override_days": null,
  "create_ticket": true,
  "ticket_system": "jira"
}
```

**Response:**

```json
{
  "success": true,
  "data": {
    "id": "uuid",
    "finding_id": "uuid",
    "assigned_to": {
      "id": "uuid",
      "display_name": "John Doe"
    },
    "sla_deadline": "2026-01-15T23:59:59Z",
    "priority": "high",
    "status": "assigned",
    "external_ticket": {
      "id": "SEC-1234",
      "url": "https://jira.example.com/browse/SEC-1234"
    }
  }
}
```

### 5.2 Update Assignment

```http
PATCH /assignments/{id}
```

**Request Body:**

```json
{
  "status": "in_progress",
  "resolution_notes": "Started implementing fix"
}
```

### 5.3 Add Comment

```http
POST /assignments/{id}/comments
```

**Request Body:**

```json
{
  "comment": "Waiting for deployment window",
  "is_internal": false
}
```

### 5.4 Mark as Fixed

```http
POST /assignments/{id}/fix
```

**Request Body:**

```json
{
  "resolution_notes": "Fixed by commit abc123, parameterized all queries",
  "request_verification": true
}
```

### 5.5 Verify Fix

```http
POST /assignments/{id}/verify
```

**Request Body:**

```json
{
  "verification_result": "passed",
  "notes": "Re-scan confirmed fix"
}
```

---

## 6. Scan Profile API

### 6.1 List Profiles

```http
GET /scan-profiles
```

### 6.2 Get Profile

```http
GET /scan-profiles/{id}
```

### 6.3 Create Profile

```http
POST /scan-profiles
```

**Request Body (ZAP):**

```json
{
  "name": "Custom Web Scan",
  "description": "Custom policy for internal apps",
  "scanner_type": "zap",
  "scan_policy": {
    "mode": "full",
    "spider_minutes": 15,
    "ajax_spider": true,
    "active_scan": true,
    "policy": "custom",
    "excluded_rules": [10096, 10097]
  },
  "rate_limit": 20,
  "max_duration_minutes": 90,
  "allowed_time_windows": [
    { "day": "saturday", "start": "22:00", "end": "06:00" },
    { "day": "sunday", "start": "00:00", "end": "23:59" }
  ]
}
```

---

## 7. Dashboard API

### 7.1 Get Overview

```http
GET /dashboard/overview
```

**Response:**

```json
{
  "success": true,
  "data": {
    "today": {
      "critical_findings": 12,
      "high_findings": 45,
      "new_findings": 8,
      "fixed_findings": 15
    },
    "totals": {
      "active_findings": 847,
      "assets_scanned": 250,
      "pending_assignments": 134
    },
    "sla": {
      "breached": 5,
      "at_risk": 12
    }
  }
}
```

### 7.2 Get Trends

```http
GET /dashboard/trends
```

**Query Parameters:**

| Param | Type | Description |
|-------|------|-------------|
| `period` | string | 7d, 30d, 90d |
| `group_by` | string | day, week |

**Response:**

```json
{
  "success": true,
  "data": {
    "findings_trend": [
      { "date": "2026-01-01", "new": 45, "fixed": 38 },
      { "date": "2026-01-02", "new": 32, "fixed": 41 }
    ],
    "severity_distribution": {
      "critical": 12,
      "high": 45,
      "medium": 234,
      "low": 556
    }
  }
}
```

### 7.3 Get Top Risky Assets

```http
GET /dashboard/top-risks
```

**Response:**

```json
{
  "success": true,
  "data": {
    "assets": [
      {
        "id": "uuid",
        "hostname": "app.prod.example.com",
        "risk_score": 9.8,
        "critical_count": 3,
        "high_count": 12,
        "owner_email": "owner@example.com"
      }
    ]
  }
}
```

---

## 8. Report API

### 8.1 Generate Report

```http
POST /reports/generate
```

**Request Body:**

```json
{
  "report_type": "executive_summary",
  "format": "pdf",
  "parameters": {
    "date_range": {
      "from": "2025-12-01",
      "to": "2025-12-31"
    },
    "include_sections": ["overview", "trends", "top_risks"]
  }
}
```

**Response:**

```json
{
  "success": true,
  "data": {
    "report_id": "uuid",
    "status": "generating",
    "estimated_completion": "2026-01-08T03:05:00Z"
  }
}
```

### 8.2 Get Report Status

```http
GET /reports/{id}
```

### 8.3 Download Report

```http
GET /reports/{id}/download
```

Returns binary file (PDF/Excel).

---

## 9. Audit API

### 9.1 List Audit Logs

```http
GET /audit
```

**Query Parameters:**

| Param | Type | Description |
|-------|------|-------------|
| `user_id` | uuid | Filter by user |
| `action` | string | Filter by action type |
| `entity_type` | string | asset, scan, finding, etc. |
| `from_date` | datetime | Start date |
| `to_date` | datetime | End date |

**Response:**

```json
{
  "success": true,
  "data": {
    "items": [
      {
        "id": "uuid",
        "user": {
          "id": "uuid",
          "display_name": "John Doe"
        },
        "action": "scan.triggered",
        "entity_type": "scan_run",
        "entity_id": "uuid",
        "changes": {
          "status": { "old": null, "new": "queued" }
        },
        "ip_address": "10.0.0.50",
        "created_at": "2026-01-08T03:00:00Z"
      }
    ]
  }
}
```

---

## 10. Webhook Events

### 10.1 Event Types

| Event | Description |
|-------|-------------|
| `finding.new` | New finding detected |
| `finding.status_changed` | Finding status updated |
| `scan.completed` | Scan finished |
| `scan.failed` | Scan failed |
| `assignment.sla_warning` | SLA deadline approaching |
| `assignment.sla_breached` | SLA exceeded |

### 10.2 Webhook Payload

```json
{
  "event": "finding.new",
  "timestamp": "2026-01-08T03:00:00Z",
  "data": {
    "finding_id": "uuid",
    "title": "SQL Injection",
    "severity": "critical",
    "asset": {
      "id": "uuid",
      "hostname": "app.example.com"
    }
  }
}
```

---

*Bu doküman Z-CEP API kontratlarının referans dokümanıdır.*
