# Z-CEP: Authenticated Scanning Kılavuzu

> **Versiyon**: 1.0  
> **Tarih**: 2026-01-08  
> **Motor**: OWASP ZAP

---

## 1. Genel Bakış

Authenticated scanning, login gerektiren uygulamalarda "login sonrası" sayfaların taranmasını sağlar. Bu olmadan, tarama sadece public sayfaları görebilir.

### 1.1 Neden Önemli?

| Auth Olmadan | Auth İle |
|--------------|----------|
| Sadece login page | Dashboard, admin panel |
| Public API'ler | Protected API'ler |
| %10-20 coverage | %80-90 coverage |

---

## 2. ZAP Authentication Türleri

### 2.1 Form-Based Authentication

En yaygın yöntem. HTML form ile login.

```yaml
authentication:
  method: form
  loginUrl: "https://app.example.com/login"
  loginRequestData: "username={%username%}&password={%password%}"
  usernameParameter: "username"
  passwordParameter: "password"
```

### 2.2 JSON-Based Authentication

API login, JSON body ile.

```yaml
authentication:
  method: json
  loginUrl: "https://app.example.com/api/auth/login"
  loginRequestData: '{"email": "{%username%}", "password": "{%password%}"}'
  usernameParameter: "email"
  passwordParameter: "password"
```

### 2.3 Script-Based Authentication

Karmaşık login flow'ları için.

```javascript
// login-script.js
function authenticate(helper, paramsValues, credentials) {
    var loginUrl = paramsValues.get("loginUrl");
    var csrfToken = getCsrfToken();
    
    var msg = helper.prepareMessage();
    msg.setRequestHeader(new HttpRequestHeader(
        HttpRequestHeader.POST, 
        new URI(loginUrl, true), 
        HttpHeader.HTTP11
    ));
    msg.setRequestBody("username=" + credentials.getParam("username") + 
                       "&password=" + credentials.getParam("password") +
                       "&_csrf=" + csrfToken);
    
    helper.sendAndReceive(msg);
    return msg;
}
```

---

## 3. Context Tanımlama

### 3.1 ZAP Automation Framework YAML

```yaml
# z-cep-auth-context.yaml
env:
  contexts:
    - name: "authenticated-context"
      urls:
        - "https://app.example.com"
      includePaths:
        - "https://app.example.com/.*"
      excludePaths:
        - ".*logout.*"
        - ".*signout.*"
        - ".*password-reset.*"
      
      authentication:
        method: "form"
        parameters:
          loginPageUrl: "https://app.example.com/login"
          loginRequestUrl: "https://app.example.com/api/auth/login"
          loginRequestBody: "username={%username%}&password={%password%}"
        verification:
          method: "response"
          loggedInRegex: "\\QDashboard\\E"
          loggedOutRegex: "\\QLogin\\E|\\QSign in\\E"
      
      sessionManagement:
        method: "cookie"
        parameters:
          cookieName: "session_id"
      
      users:
        - name: "test-user"
          credentials:
            username: "${TEST_USER}"
            password: "${TEST_PASS}"

jobs:
  - type: spider
    parameters:
      context: "authenticated-context"
      user: "test-user"
      maxDuration: 10

  - type: spiderAjax
    parameters:
      context: "authenticated-context"
      user: "test-user"
      maxDuration: 5

  - type: activeScan
    parameters:
      context: "authenticated-context"
      user: "test-user"
      policy: "z-cep-policy"
```

### 3.2 Session Verification

Login başarılı olduğunu doğrulama stratejileri:

| Strateji | Kullanım | Örnek |
|----------|----------|-------|
| **Response Regex** | Sayfa içeriği kontrolü | `loggedInRegex: "Dashboard"` |
| **Poll URL** | Session geçerliliği kontrolü | `pollUrl: "/api/me"` |
| **Response Status** | HTTP status kontrolü | `pollUrl` 200 dönmeli |

---

## 4. Credentials Yönetimi

### 4.1 Güvenli Saklama

> [!CAUTION]
> Credentials ASLA source code veya config dosyasında plaintext saklanmaz.

```
┌─────────────────────────────────────────────────────────────┐
│                CREDENTIALS WORKFLOW                          │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  ┌──────────┐     ┌──────────┐     ┌──────────┐             │
│  │  Admin   │────►│  Z-CEP   │────►│  Vault   │             │
│  │  (UI)    │     │  API     │     │(HashiCorp)             │
│  └──────────┘     └──────────┘     └──────────┘             │
│                        │                 │                   │
│                        │                 │                   │
│                        ▼                 ▼                   │
│                   ┌─────────────────────────┐               │
│                   │    DB: auth_configs     │               │
│                   │ credentials_vault_path  │               │
│                   │ (sadece path, not cred) │               │
│                   └─────────────────────────┘               │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

### 4.2 Vault Entegrasyonu

```python
# credential_service.py
import hvac

class CredentialService:
    def __init__(self, vault_url: str, vault_token: str):
        self.client = hvac.Client(url=vault_url, token=vault_token)
    
    def get_credentials(self, vault_path: str) -> dict:
        """
        Vault'tan credentials çeker.
        Path format: secret/z-cep/auth/{asset-id}
        """
        secret = self.client.secrets.kv.v2.read_secret_version(
            path=vault_path,
            mount_point='secret'
        )
        return {
            'username': secret['data']['data']['username'],
            'password': secret['data']['data']['password']
        }
    
    def store_credentials(self, vault_path: str, username: str, password: str):
        """
        Credentials'ı Vault'a yazar.
        """
        self.client.secrets.kv.v2.create_or_update_secret(
            path=vault_path,
            secret={'username': username, 'password': password},
            mount_point='secret'
        )
```

### 4.3 Test User Gereksinimleri

| Gereksinim | Açıklama |
|------------|----------|
| **Dedicated Account** | Sadece test için ayrı hesap |
| **Minimal Privileges** | Sadece gerekli yetkiler |
| **No Personal Data** | PII olmayan test data |
| **Password Policy** | Kurumsal politikaya uygun |
| **Audit Trail** | Login'ler loglanmalı |

---

## 5. CSRF Token Yönetimi

### 5.1 Anti-CSRF Token Handler

```yaml
authentication:
  method: "form"
  parameters:
    loginPageUrl: "https://app.example.com/login"
    loginRequestUrl: "https://app.example.com/api/auth/login"
    loginRequestBody: "username={%username%}&password={%password%}&_csrf={%csrf_token%}"
  
sessionManagement:
  method: "cookie"
  parameters:
    cookieName: "XSRF-TOKEN"
```

### 5.2 JavaScript Token Script

```javascript
// csrf-extractor.js
function extractCSRF(msg) {
    var body = msg.getResponseBody().toString();
    var pattern = /name="_csrf"\s+value="([^"]+)"/;
    var match = pattern.exec(body);
    if (match) {
        return match[1];
    }
    
    // Meta tag'den al
    pattern = /meta\s+name="csrf-token"\s+content="([^"]+)"/;
    match = pattern.exec(body);
    if (match) {
        return match[1];
    }
    
    return null;
}
```

---

## 6. Erişim Kontrolü

### 6.1 Rol Bazlı Yetkilendirme

| Rol | Auth Config Görme | Auth Config Oluşturma | Credentials Görme | Tarama Çalıştırma |
|-----|-------------------|----------------------|-------------------|-------------------|
| **Platform Admin** | ✅ | ✅ | ✅ (Vault'tan) | ✅ |
| **Security Admin** | ✅ | ✅ | ❌ (Masked: ****) | ✅ |
| **System Owner** | Own only | ❌ | ❌ | Own assets only |
| **Viewer** | ❌ | ❌ | ❌ | ❌ |

### 6.2 UI'da Credentials Maskeleme

```typescript
// auth-config-display.tsx
interface AuthConfigDisplay {
  id: string;
  name: string;
  authType: string;
  loginUrl: string;
  username: string;      // Gösterilir
  password: "********";  // Her zaman masked
  vaultPath: string;     // Admin only
}
```

---

## 7. Common Patterns

### 7.1 Cookie-Based Session

```yaml
sessionManagement:
  method: "cookie"
  parameters:
    cookieName: "JSESSIONID"
```

### 7.2 JWT Token

```yaml
sessionManagement:
  method: "httpAuthentication"
  parameters:
    headerName: "Authorization"
    headerValue: "Bearer {%token%}"
```

### 7.3 OAuth2

```yaml
authentication:
  method: "script"
  parameters:
    scriptFileName: "oauth2-login.js"
    oauthClientId: "${OAUTH_CLIENT_ID}"
    oauthClientSecret: "${OAUTH_CLIENT_SECRET}"
    tokenEndpoint: "https://auth.example.com/oauth/token"
```

---

## 8. Troubleshooting

### 8.1 Common Issues

| Sorun | Belirtiler | Çözüm |
|-------|-----------|-------|
| **Login Failing** | Spider sadece login page görüyor | loginRequestBody format kontrolü |
| **Session Lost** | İlk birkaç sayfa sonra logout | Session verification regex kontrolü |
| **CSRF Error** | 403 errors | CSRF token extraction ekle |
| **SSO Redirect** | Login redirect loop | SSO için script auth kullan |

### 8.2 Debug Logging

```yaml
# ZAP automation debug
env:
  parameters:
    failOnError: false
    failOnWarning: false
    progressToStdout: true

jobs:
  - type: script
    parameters:
      action: add
      type: authentication
      engine: ECMAScript
      name: "debug-auth"
      file: "/zap/scripts/debug-auth.js"
```

---

## 9. Best Practices

1. **Test Environment First**: Her zaman test ortamında dene
2. **Minimal Scope**: Sadece gerekli sayfaları include et
3. **Exclude Logout**: Logout URL'leri mutlaka exclude et
4. **Session Timeout**: Uzun taramalarda session yenileme ekle
5. **Credentials Rotation**: Test kullanıcı şifrelerini düzenli değiştir
6. **Audit**: Tüm auth config değişikliklerini logla

---

*Bu doküman Z-CEP authenticated scanning kılavuzudur.*
