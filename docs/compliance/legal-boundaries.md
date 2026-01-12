# Z-CEP: Yasal ve Kurumsal Sınırlar

> **Versiyon**: 1.0  
> **Tarih**: 2026-01-08  
> **Durum**: Yasal İnceleme Gerektirir

---

## 1. Temel Prensipler

> [!CAUTION]
> Bu platform bir saldırı aracı değildir. Yanlış kullanım yasal sonuçlar doğurabilir.

### 1.1 Bu Sistem NEDİR?

✅ Kurumun **kendi sistemlerini** tarayan bir güvenlik aracı  
✅ **İzinli ve planlanmış** taramalar yapan platform  
✅ **Denetlenebilir** ve **loglanabilir** bir süreç  
✅ Pentest'i **tamamlayan** bir çözüm  

### 1.2 Bu Sistem NE DEĞİLDİR?

❌ Pentest aracı değildir  
❌ Saldırı/Exploit aracı değildir  
❌ Üçüncü taraf sistemleri tarama aracı değildir  
❌ Veri sızdırma aracı değildir  

---

## 2. İzin Gereksinimleri

### 2.1 Tarama İzni

```
┌─────────────────────────────────────────────────────────────┐
│                    İZİN PİRAMİDİ                             │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│                    ┌─────────────────┐                      │
│                    │  Yönetim Onayı  │                      │
│                    │ (CISO / IT Dir) │                      │
│                    └────────┬────────┘                      │
│                             │                                │
│              ┌──────────────┼──────────────┐                │
│              │              │              │                │
│         ┌────▼────┐   ┌─────▼─────┐  ┌─────▼────┐          │
│         │ Birim   │   │  Owner    │  │ Platform │          │
│         │ Onayı   │   │  Onayı    │  │  Config  │          │
│         └─────────┘   └───────────┘  └──────────┘          │
│                                                              │
│         "Bu birimden    "Bu sistemi    "Tarama şu          │
│          sistem tarana-  taraya-        kurallara           │
│          bilir"          bilirsiniz"    uymalı"             │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

### 2.2 İzin Belgelendirme

Her tarama için aşağıdaki bilgiler dokümante edilmelidir:

| Alan | Gereklilik | Kaynak |
|------|------------|--------|
| Hedef sistem | Zorunlu | Asset envanteri |
| Sistem sahibi | Zorunlu | Owner bilgisi |
| Tarama kapsamı | Zorunlu | Scan profile |
| Tarama zamanı | Zorunlu | Schedule |
| Yetki veren | Zorunlu | Audit log |

### 2.3 İzin Olmadan Tarama Yapılamaz

```python
# Pre-scan authorization check
class AuthorizationGuard:
    def can_scan(self, asset: Asset) -> bool:
        # 1. Asset envanterde kayıtlı mı?
        if not asset.is_active:
            raise UnauthorizedException("Asset not in inventory")
        
        # 2. Owner tanımlı mı?
        if not asset.owner_email:
            raise UnauthorizedException("No owner defined")
        
        # 3. Tarama izni var mı?
        if not asset.scan_allowed:
            raise UnauthorizedException("Scanning not permitted")
        
        return True
```

---

## 3. Yasal Uyumluluk

### 3.1 KVKK (Kişisel Verilerin Korunması Kanunu)

| Madde | İlgili Husus | Z-CEP Uyumu |
|-------|--------------|-------------|
| Madde 4 | Veri işleme ilkeleri | Sadece teknik zafiyet verisi işlenir |
| Madde 5 | İşleme şartları | Meşru menfaat kapsamında |
| Madde 12 | Güvenlik tedbirleri | Zafiyetlerin tespiti güvenlik tedbiridir |

**KVKK Açıklaması:**

> Z-CEP kişisel veri işlemez. Sadece teknik güvenlik zafiyetlerini tespit eder. Tarama sonucunda ortaya çıkan bulgular kişisel veri içermez.

### 3.2 ISO 27001

| Kontrol | Açıklama | Z-CEP Katkısı |
|---------|----------|---------------|
| A.12.6.1 | Teknik zafiyet yönetimi | Sürekli zafiyet taraması |
| A.18.2.3 | Teknik uyumluluk incelemesi | Otomatik kontrol |

### 3.3 Türk Ceza Kanunu

> [!WARNING]
> TCK 243-245 maddeleri bilişim suçlarını düzenler. Z-CEP'in yanlış kullanımı suç oluşturabilir.

| Madde | Suç | Z-CEP Koruması |
|-------|-----|----------------|
| 243 | Bilişim sistemine girme | Sadece izinli sistemler |
| 244 | Sistemi engelleme | Rate limiting |
| 245 | Banka/kredi kartı | Kapsam dışı |

**Koruma Mekanizmaları:**

1. ✅ Asset envanteri = izinli hedefler
2. ✅ Owner zorunluluğu = sahiplik onayı
3. ✅ Audit log = kanıt
4. ✅ Rate limit = zarar önleme

---

## 4. Kurumsal Politikalar

### 4.1 Tarama Politikası

```yaml
scan_policy:
  # Genel kurallar
  general:
    only_registered_assets: true
    owner_required: true
    audit_all_actions: true
  
  # Production kuralları
  production:
    allowed_hours: "22:00-06:00"
    rate_limit: 10  # req/sec
    requires_approval: true
    approval_level: "manager"
    notification_required: true
  
  # Test/Dev kuralları
  non_production:
    allowed_hours: "00:00-23:59"
    rate_limit: 100
    requires_approval: false
```

### 4.2 Veri Saklama Politikası

| Veri Tipi | Saklama Süresi | Silme Yöntemi |
|-----------|----------------|---------------|
| Audit logs | 7 yıl | Arşivleme |
| Findings | 5 yıl | Arşivleme sonra silme |
| Scan outputs | 1 yıl | Güvenli silme |
| Evidences | 2 yıl | Güvenli silme |

### 4.3 Erişim Politikası

| Rol | Erişim | Kısıtlama |
|-----|--------|-----------|
| Platform Admin | Tüm sistem | MFA zorunlu |
| Security Admin | Tarama yönetimi | Credentials masked |
| System Owner | Kendi sistemleri | Read-only findings |
| Viewer | Dashboard | Sadece özet |

---

## 5. Üçüncü Taraf Sistemler

### 5.1 Kesinlikle Yasak

> [!CAUTION]
> Aşağıdaki sistemler HİÇBİR KOŞULDA taranamaz:

- ❌ Kuruma ait olmayan sistemler
- ❌ Müşteri/partner sistemleri
- ❌ Cloud provider altyapısı
- ❌ ISP/Telekom altyapısı
- ❌ Kamu kurumları

### 5.2 Özel Onay Gerektiren

- ⚠️ SaaS uygulamaları (kontrat kontrolü)
- ⚠️ Ortak kullanılan sistemler (tüm tarafların onayı)
- ⚠️ Yeni satın alınan şirket sistemleri

---

## 6. Olay Durumunda

### 6.1 Yanlışlıkla Yetkisiz Tarama

```
┌─────────────────────────────────────────────────────────────┐
│              UNAUTHORIZED SCAN RESPONSE                      │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  1. DURDUR                                                   │
│     Taramayı hemen iptal et                                  │
│                                                              │
│  2. DOKÜMANTE ET                                             │
│     Ne oldu, neden oldu, kim yaptı                          │
│                                                              │
│  3. BİLDİR                                                   │
│     • CISO                                                   │
│     • Hukuk                                                  │
│     • Etkilenen taraf (gerekirse)                           │
│                                                              │
│  4. ANALİZ ET                                                │
│     Root cause analysis                                      │
│                                                              │
│  5. ÖNLE                                                     │
│     Tekrar olmaması için kontrol ekle                       │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

### 6.2 Yasal Talep Durumunda

Yetkili mercilerden gelen taleplerde:

1. Hukuk departmanı koordinasyonu
2. Audit log'ların hazırlanması
3. Tüm işlemlerin dokümantasyonu

---

## 7. Feragatname Metni

Aşağıdaki metin Z-CEP kullanıcılarına gösterilmelidir:

```
┌─────────────────────────────────────────────────────────────┐
│                      KULLANICI ONAYI                         │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  Bu platform sadece kurumun sahip olduğu ve tarama izni     │
│  verilen sistemleri taramak için kullanılabilir.            │
│                                                              │
│  Kullanıcı olarak:                                           │
│                                                              │
│  □ Sadece yetkili olduğum sistemleri tarayacağım            │
│  □ Tarama sonuçlarını gizli tutacağım                       │
│  □ Platformu kötüye kullanmayacağım                         │
│  □ Şüpheli durumları bildireceğim                           │
│                                                              │
│  Bu kuralların ihlali disiplin ve/veya yasal işlem          │
│  gerektirebilir.                                             │
│                                                              │
│                    [✓] Onaylıyorum                          │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

---

## 8. Yıllık Gözden Geçirme

Bu doküman yılda en az bir kez veya mevzuat değişikliklerinde gözden geçirilmelidir:

- [ ] KVKK güncellemeleri
- [ ] TCK değişiklikleri
- [ ] Kurumsal politika değişiklikleri
- [ ] Yeni yasal gereksinimler

---

## 9. Onay

| Rol | Ad Soyad | İmza | Tarih |
|-----|----------|------|-------|
| CISO | | | |
| Hukuk | | | |
| IT Direktörü | | | |

---

*Bu doküman Z-CEP yasal ve kurumsal sınırlarını tanımlar.*
