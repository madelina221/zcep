# Z-CEP: Sistem Genel Bakışı

> **Versiyon**: 1.0  
> **Tarih**: 2026-01-08  
> **Durum**: Onaylı

---

## 1. Giriş

### 1.1 Ürün Tanımı

**Z-CEP (Zorlu Continuous Exposure Platform)**, kurumsal ortamda sürekli güvenlik açığı taraması ve yönetimi sağlayan on-premise bir güvenlik platformudur.

### 1.2 Vizyon

> "Pentest'i satın alan kurum değil, kendi güvenliğini yöneten kurum olmak."

### 1.3 Temel İlkeler

| İlke | Açıklama |
|------|----------|
| **Güvenlik** | Sadece envanterden gelen ve owner'ı belli hedefler taranır |
| **Denetlenebilirlik** | Her işlem audit log'lu, KVKK/ISO 27001 uyumlu |
| **Operasyonel Güvenlik** | Prod sistemler asla çökertilmez, rate limit zorunlu |
| **İzolasyon** | Her motor ayrı container, segment bazlı firewall |

---

## 2. Platform Ne Yapar, Ne Yapmaz?

### ✅ YAPAR

- Web uygulamalarında OWASP Top 10 açıklarını tespit eder
- Network ve sunucularda OS/servis zafiyetlerini bulur
- Açık port ve bilinmeyen servisleri keşfeder
- Bulguları tekilleştirir, önceliklendirir
- AI ile false-positive azaltır, remediation önerir
- Trend raporları üretir

### ❌ YAPMAZ

- Exploit çalıştırmaz
- Veri sızdırmaz
- İzinsiz sistem taramaz
- Pentest yerine geçmez (tamamlayıcıdır)

---

## 3. Hedef Kullanıcılar

| Rol | Platform Kullanımı |
|-----|-------------------|
| **Security Admin** | Tarama planları, bulgu yönetimi, konfigürasyon |
| **System Owner** | Kendi sistemlerinin bulgularını görüntüleme |
| **Platform Admin** | Teknik yönetim, runner bakımı, entegrasyonlar |
| **Yönetici** | Risk dashboard, trend raporları |

---

## 4. Kapsam

### 4.1 Taranabilir Varlıklar

```
┌─────────────────────────────────────────────────────────────┐
│                    TARAMA KAPSAMI                            │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│   ┌─────────────────┐  ┌─────────────────┐                  │
│   │ Web Uygulamaları│  │ Network/Sunucu  │                  │
│   │                 │  │                 │                  │
│   │ • Intranet apps │  │ • Windows/Linux │                  │
│   │ • Internal APIs │  │ • Network cihaz │                  │
│   │ • Admin panels  │  │ • Database srv  │                  │
│   │ • Test ortamlar │  │ • File servers  │                  │
│   └────────┬────────┘  └────────┬────────┘                  │
│            │                    │                            │
│            └──────────┬─────────┘                            │
│                       │                                      │
│            ┌──────────▼──────────┐                          │
│            │    Port/Servis      │                          │
│            │    • TCP/UDP ports  │                          │
│            │    • Unknown svc    │                          │
│            └─────────────────────┘                          │
└─────────────────────────────────────────────────────────────┘
```

### 4.2 Ortamlar

| Ortam | Rate Limit | Zaman Penceresi | Özel Kural |
|-------|-----------|-----------------|------------|
| **Production** | 10 req/sec | 22:00-06:00 | Owner onayı zorunlu |
| **Test/Staging** | 50 req/sec | 7/24 | Standart tarama |
| **Development** | 100 req/sec | 7/24 | Agresif tarama izinli |

---

## 5. Teknoloji Stack'i

### 5.1 Temel Bileşenler

```
┌─────────────────────────────────────────────────────────────┐
│                     TEKNOLOJİ STACK                          │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  BACKEND          │  DATA             │  SCANNER             │
│  ─────────────    │  ─────────────    │  ─────────────       │
│  .NET 9           │  PostgreSQL       │  OWASP ZAP           │
│  ASP.NET Core     │  Redis            │  OpenVAS             │
│  Worker Service   │  ELK/Seq          │  Nmap                │
│                   │                   │                       │
│  FRONTEND         │  AI               │  INFRA               │
│  ─────────────    │  ─────────────    │  ─────────────       │
│  Next.js/React    │  FastAPI          │  Docker              │
│  Chart.js         │  Python           │  On-Prem VM          │
│                   │  Local/Azure LLM  │  K8s (optional)      │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

### 5.2 Stack Seçim Gerekçeleri

| Teknoloji | Neden? |
|-----------|--------|
| **.NET 9** | SSO/RBAC entegrasyonu, Worker mimarisi, kurumsal audit |
| **PostgreSQL** | JSONB ile raw output, güçlü index, vendor lock-in yok |
| **Redis** | Job queue, rate limit, scan state |
| **FastAPI** | AI entegrasyonu için hızlı, izole, model bağımsız |
| **Docker** | İzolasyon, version control, kolay deployment |

---

## 6. Güvenlik Mimarisi

### 6.1 Erişim Kontrolü

```
┌─────────────────────────────────────────────────────────────┐
│                    RBAC MATRİSİ                              │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  Kaynak              Admin   SecAdmin  Owner    Viewer       │
│  ──────────────────  ──────  ────────  ──────   ──────       │
│  Platform Config     ✅       ❌        ❌        ❌           │
│  Scanner Config      ✅       ✅        ❌        ❌           │
│  Scan Execution      ✅       ✅        Own       ❌           │
│  Findings (All)      ✅       ✅        ❌        ❌           │
│  Findings (Own)      ✅       ✅        ✅        ❌           │
│  Dashboard           ✅       ✅        ✅        ✅           │
│  Audit Logs          ✅       ❌        ❌        ❌           │
│  Credentials         ✅       Masked   ❌        ❌           │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

### 6.2 Audit Trail

Her işlemde kaydedilen bilgiler:

- **Kim**: Kullanıcı ID, rol, IP adresi
- **Ne**: İşlem tipi, hedef asset, scope
- **Ne Zaman**: Timestamp (UTC)
- **Hangi Payload**: ZAP için script/policy, OpenVAS için scan config
- **Hangi Motor**: Scanner tipi ve versiyonu
- **Sonuç**: Başarı/hata durumu, bulgu sayısı

---

## 7. Uyumluluk

### 7.1 Yasal Çerçeve

> [!CAUTION]
> Bu sistem bir saldırı aracı değildir. Sadece kurumun sahip olduğu ve izin verdiği sistemleri tarar.

| Düzenleme | Uyum Durumu | Açıklama |
|-----------|-------------|----------|
| **KVKK** | ✅ | Kişisel veri işlenmez, sadece teknik zafiyet |
| **ISO 27001** | ✅ | A.12.6 Technical Vulnerability Management |
| **PCI-DSS** | ✅ | Req 11.2 Network Vulnerability Scans |
| **SOC 2** | ✅ | CC7.1 Vulnerability Management |

### 7.2 Denetim Hazırlığı

Platform şu soruları cevaplayabilir durumda olmalı:

1. "Hangi sistemler tarandı?" → Asset envanteri
2. "Ne zaman tarandı?" → Scan history
3. "Kim tetikledi?" → Audit log
4. "Açıklar ne zaman kapatıldı?" → Finding lifecycle
5. "SLA ihlali var mı?" → Assignment tracking

---

## 8. Entegrasyonlar

### 8.1 Kurumsal Sistemler

```
┌─────────────────────────────────────────────────────────────┐
│                    ENTEGRASYON HARİTASI                      │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  ┌──────────┐    ┌──────────┐    ┌──────────┐               │
│  │   CMDB   │◄──►│  Z-CEP   │◄──►│   Jira   │               │
│  └──────────┘    └────┬─────┘    └──────────┘               │
│                       │                                      │
│       ┌───────────────┼───────────────┐                     │
│       │               │               │                     │
│  ┌────▼────┐    ┌─────▼─────┐   ┌────▼────┐                │
│  │   AD    │    │   Teams   │   │  SIEM   │                │
│  │  (SSO)  │    │  (Alert)  │   │  (Log)  │                │
│  └─────────┘    └───────────┘   └─────────┘                │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

### 8.2 Entegrasyon Detayları

| Sistem | Yön | Amaç |
|--------|-----|------|
| **Active Directory** | Import | SSO, kullanıcı rolleri |
| **CMDB** | Import | Asset envanteri, owner bilgisi |
| **Jira/ServiceNow** | Export | Açık kayıt, atama, takip |
| **Teams/Mail** | Export | Kritik bulgu bildirimi |
| **ELK/SIEM** | Export | Güvenlik olayları, korelasyon |

---

## 9. Performans Hedefleri

| Metrik | Hedef | Ölçüm |
|--------|-------|-------|
| Web tarama (URL/dakika) | 100+ | ZAP metrics |
| Network tarama (host/saat) | 50+ | OpenVAS logs |
| Port tarama (host/dakika) | 100+ | Nmap timing |
| Finding işleme (adet/sn) | 50+ | API response time |
| Dashboard yükleme | < 2 sn | Frontend metrics |

---

## 10. Sonraki Adımlar

Onaylanan bu genel bakış dokümanı sonrasında:

1. [02-component-design.md](file:///c:/Project/Z-CEP/docs/architecture/02-component-design.md) - Bileşen detayları
2. [03-database-schema.md](file:///c:/Project/Z-CEP/docs/architecture/03-database-schema.md) - Veritabanı şeması
3. [04-api-contracts.md](file:///c:/Project/Z-CEP/docs/architecture/04-api-contracts.md) - API kontratları
4. [05-ai-service-spec.md](file:///c:/Project/Z-CEP/docs/architecture/05-ai-service-spec.md) - AI servis detayları

---

*Bu doküman Z-CEP projesinin temel referans dokümanıdır.*
