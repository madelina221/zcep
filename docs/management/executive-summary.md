# Z-CEP: Yönetici Özeti

> **Hazırlayan**: Security Architecture Team  
> **Tarih**: 2026-01-08  
> **Hedef Kitle**: Üst Yönetim, CISO, IT Direktörleri

---

## 1. Nedir?

**Z-CEP (Zorlu Continuous Exposure Platform)**, kurum içi sistemlerin güvenlik açıklarını sürekli ve otomatik olarak tarayan, bulunan açıkları yöneten bir platformdur.

### Tek Cümleyle

> "Pentest'i satın alan kurum değil, kendi güvenliğini yöneten kurum olmak."

---

## 2. Neden Gerekli?

| Mevcut Durum | Z-CEP ile |
|--------------|-----------|
| Yılda 1-2 pentest | Sürekli tarama |
| Sonuçlar geç geliyor | Anında görünürlük |
| Dış bağımlılık | Kurum içi yetkinlik |
| Yüksek maliyet | Kontrollü maliyet |
| Spot bakış | Trend takibi |

---

## 3. Ne Yapar?

```
┌─────────────────────────────────────────────────────────────┐
│                    Z-CEP KAPSAMI                             │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  🌐 WEB UYGULAMALARI      🖥️ SUNUCU/NETWORK      🔌 PORT    │
│  • SQL Injection           • OS açıkları          • Açık    │
│  • XSS                     • Servis açıkları        portlar │
│  • Auth bypass             • TLS/SSL               • Yeni   │
│  • Session issues          • SMB/RDP                servis  │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

### Ne Yapmaz?

- ❌ Saldırı yapmaz
- ❌ Veri sızdırmaz
- ❌ İzinsiz tarama yapmaz
- ❌ Pentest'in yerini almaz (tamamlar)

---

## 4. Temel Faydalar

### 4.1 Risk Görünürlüğü

```
┌──────────────────────────────────────────┐
│          ÖNCESİ → SONRASI                │
├──────────────────────────────────────────┤
│  "Açığımız var mı?" → "12 kritik açık"   │
│  "Hangi sistem?"    → "app.prod.com"     │
│  "Ne zaman?"        → "3 gün önce çıktı" │
│  "Kim sorumlu?"     → "IT Platform Team" │
│  "Ne yapılacak?"    → "SQL injection..."│
└──────────────────────────────────────────┘
```

### 4.2 Hız

| Metrik | Eski Model | Z-CEP |
|--------|-----------|--------|
| Tespit süresi | 6-12 ay | < 1 hafta |
| Raporlama | Pentest sonunda | Anlık |
| Trend takibi | Yok | Sürekli |

### 4.3 Maliyet Kontrolü

- Dış pentest maliyeti azalır (tamamen kalkmaz)
- Açık başına düzeltme maliyeti düşer (erken tespit)
- Olay müdahale maliyeti azalır (önleme)

---

## 5. Dashboard Özeti

Z-CEP size şu soruları anında cevaplayacak:

| Soru | Cevap Kaynağı |
|------|---------------|
| "Bugün kritik açık var mı?" | Ana dashboard |
| "Son 30 gün trend nasıl?" | Trend grafikleri |
| "En riskli sistemler hangileri?" | Top 10 listesi |
| "Hangi birim geride?" | Owner bazlı görünüm |
| "SLA ihlali var mı?" | SLA dashboard |

### Dashboard Görünümü

```
┌─────────────────────────────────────────────────────────────┐
│  Z-CEP DASHBOARD                              [Ocak 2026]    │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────┐     │
│  │ KRİTİK   │  │  YÜKSEK  │  │   ORTA   │  │  DÜŞÜK   │     │
│  │    12    │  │    45    │  │   234    │  │   556    │     │
│  │   ▲3     │  │   ▼5     │  │   ▼12    │  │   ▲8     │     │
│  └──────────┘  └──────────┘  └──────────┘  └──────────┘     │
│                                                              │
│  TREND (30 Gün)                    EN RİSKLİ SİSTEMLER       │
│  ┌─────────────────────┐          ┌─────────────────────┐   │
│  │    ╭─╮              │          │ 1. app.prod         │   │
│  │   ╭╯ ╰─╮            │          │ 2. db.prod          │   │
│  │  ╭╯    ╰──╮         │          │ 3. api.prod         │   │
│  │ ─╯        ╰─────    │          │ 4. admin.internal   │   │
│  └─────────────────────┘          └─────────────────────┘   │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

---

## 6. Uyumluluk

| Düzenleme | Katkı |
|-----------|-------|
| **ISO 27001** | A.12.6 Technical Vulnerability Management |
| **KVKK** | Teknik tedbirler dokumentasyonu |
| **SOC 2** | CC7.1 Vulnerability Management |
| **PCI-DSS** | Requirement 11.2 |

### Denetim Soruları

Z-CEP şu denetim sorularını cevaplayabilir:

✅ "Sistemlerinizi düzenli tarıyor musunuz?"  
✅ "Açıkları ne kadar sürede kapatıyorsunuz?"  
✅ "Bu süreci dokümante ettiniz mi?"  
✅ "Trend'leri takip ediyor musunuz?"

---

## 7. Timeline

```
┌─────────────────────────────────────────────────────────────┐
│                    90 GÜNLÜK YOL HARİTASI                    │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  Hafta   1-2    3-4    5-6    7-8    9-10   11-12           │
│          ───    ───    ───    ───    ────   ─────           │
│           │      │      │      │      │       │             │
│           ▼      ▼      ▼      ▼      ▼       ▼             │
│         Asset  Network  Web   Auth    AI   Dashboard        │
│         Nmap   OpenVAS  ZAP   Scan  Triage  Reports         │
│                                                              │
│  M1 ────────────────────────────────────────────────► M6    │
│  "Portlar     "Network     "Web      "Full     "Yönetim     │
│   görünür"     açıkları"    açık"    kapsam"   dashboard"   │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

---

## 8. Yatırım

### 8.1 Kaynak İhtiyacı

| Kaynak | Miktar | Not |
|--------|--------|-----|
| Platform Sunucu | 1 | 8 CPU, 32GB RAM |
| Database Sunucu | 1 | 8 CPU, 64GB RAM |
| Runner Node | 3 | DMZ, Internal, Prod |
| Geliştirici | 2-3 FTE | 90 gün |
| Security Engineer | 1 FTE | Yarı zamanlı |

### 8.2 Araç Maliyetleri

| Araç | Maliyet | Not |
|------|---------|-----|
| OWASP ZAP | ₺0 | Open source |
| OpenVAS | ₺0 | Community edition |
| Nmap | ₺0 | Open source |
| PostgreSQL | ₺0 | Open source |
| AI (Local LLM) | ₺0 | Open source |

> **Toplam yazılım lisans maliyeti: ₺0**

---

## 9. Riskler ve Önlemler

| Risk | Önlem |
|------|-------|
| Prod etkileme | Rate limiting, zaman penceresi |
| Credential sızıntı | Vault, maskeleme |
| Yanlış pozitif | AI scoring, human review |
| Kaynak yetersizliği | Önceliklendirme |

---

## 10. Sonuç

### Z-CEP Size Şunları Sağlar:

1. **Görünürlük**: Tüm açıkları tek yerden görün
2. **Hız**: Açıkları hemen tespit edin
3. **Kontrol**: Trendi takip edin, SLA uygulayın
4. **Uyumluluk**: Denetim sorularına hazır olun
5. **Maliyet**: Dış bağımlılığı azaltın

### Bir Sonraki Adım

> **Onay** → Sprint 1 başlangıcı (2 hafta içinde Asset + Nmap operasyonel)

---

*Bu özet Z-CEP projesinin yönetim sunumudur.*
