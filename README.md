# OAuth Authorization API

Auth0 ile OAuth 2.0 Authorization Code + PKCE akışı üzerinden access token alan ve bu token'ları JWT Bearer ile doğrulayan ASP.NET Core Web API örneği. Örnek; anonim erişim, oturum açmış kullanıcı, rol, permission ve rol+permission birlikte denetimini gösterir.

## Teknoloji ve NuGet paketleri

Proje `net10.0` hedefler. `OAuth.Authorization.API.csproj` dosyasındaki doğrudan paketler:

| NuGet paketi | Sürüm | Kullanım |
|---|---:|---|
| `Microsoft.AspNetCore.Authentication.JwtBearer` | `10.0.15` | `Authorization: Bearer <token>` başlığındaki JWT'yi doğrular. Auth0'ın issuer/discovery bilgilerini ve imza anahtarlarını kullanır; issuer, audience, imza ve token süresi kontrollerini sağlar. |
| `Microsoft.AspNetCore.OpenApi` | `10.0.15` | ASP.NET Core'un yerleşik OpenAPI belge üretimi için `AddOpenApi()` ve `MapOpenApi()` servis/endpoint desteğini sağlar. |
| `Swashbuckle.AspNetCore` | `10.3.1` | Swagger belge üretimini ve Swagger UI'ı sağlar; OAuth2 şeması ve Swagger arayüzündeki PKCE giriş akışı burada yapılandırılır. |

Kimlik doğrulama ve yetkilendirme middleware'i ASP.NET Core framework'ünün parçalarıdır; ayrıca `AddAuthentication`, `AddAuthorization` veya controller servisleri için bir NuGet paketi eklenmemiştir. `Microsoft.IdentityModel.Tokens` gibi bazı assembly'ler JWT paketinin bağımlılıkları olarak gelir, doğrudan `PackageReference` değildir.

## Auth0 Dashboard yapılandırması

Aşağıdaki ayarlar kodun beklediği değerlerle eşleşmelidir. Auth0 Dashboard menü isimleri arayüz güncellemelerine göre küçük farklılıklar gösterebilir.

### 1. API oluşturun

1. Auth0 Dashboard'da **Applications > APIs > Create API** sayfasına gidin.
2. İsim olarak örneğin `OAuth Authorization API` girin.
3. **Identifier** alanını belirleyin. Bu değer API audience'dır ve uygulamadaki `Auth0:Audience` ile birebir aynı olmalıdır. Örnek yapılandırmada kullanılan identifier `https://myenterpriseapi` değeridir; kendi Auth0 API'niz için bu değeri kullanabilir veya kendi identifier'ınızı seçip yapılandırmanın tamamında aynı değeri kullanabilirsiniz.
4. Signing algorithm olarak **RS256** kullanın.
5. API'nin **Settings** bölümünde **Enable RBAC** seçeneğini etkinleştirin. **Add Permissions in the Access Token** seçeneğini de etkinleştirin; böylece tanımlı API izinleri access token içindeki `permissions` claim'ine eklenir.
6. **Permissions** bölümünde aşağıdaki izinleri tanımlayın (açıklamalar isteğe bağlıdır):

   | Permission / scope | Kullanım |
   |---|---|
   | `read:products` | Ürünleri okuma; mevcut `ReadProducts` policy'si bunu ister. |
   | `create:products` | Ürün oluşturma ve mevcut silme policy'si. |
   | `read:admin` | Swagger'da istenebilen scope; şu an bir controller policy'si tarafından kullanılmıyor. |
   | `read:reports` | Swagger'da istenebilen scope; şu an bir controller policy'si tarafından kullanılmıyor. |

### 2. Swagger UI için Auth0 uygulaması oluşturun

1. **Applications > Applications > Create Application** yolunu izleyin.
2. Swagger UI tarayıcıdan Authorization Code + PKCE kullanacağı için **Single Page Application** türünde bir uygulama oluşturun. Bu uygulama için client secret API'ye eklenmez; yalnızca `ClientId` gerekir.
3. Uygulamanın **Settings** bölümündeki **Allowed Callback URLs** alanına uygulamanın çalışacağı Swagger OAuth callback adreslerini girin. Mevcut `Properties/launchSettings.json` profillerine göre örnek adresler:

   ```text
   https://localhost:7052/swagger/oauth2-redirect.html
   http://localhost:5023/swagger/oauth2-redirect.html
   ```

4. **Allowed Web Origins** alanına yerel origin'leri ekleyin:

   ```text
   https://localhost:7052
   http://localhost:5023
   ```

5. **Allowed Logout URLs** bu örnekte kullanılmıyor; uygulamaya çıkış akışı eklenirse Swagger UI'ın çalıştığı origin'i ekleyin.
6. Uygulama ayarlarını kaydedin ve **Client ID** değerini alın. Değeri `Auth0:ClientId` ayarına yazın.
7. Bu uygulamanın **Advanced Settings > Grant Types** bölümünde **Authorization Code** etkin olmalıdır. PKCE, Swagger UI'daki `OAuthUsePkce()` ile kullanılır.

### 3. Roller ve access token'daki role claim'i

Projede `[Authorize(Roles = "Admin")]` ve `AdminProductManagement` policy'si `Admin` rolünü kontrol eder. Auth0 API'sinde RBAC açıkken Dashboard'da bir **Admin** rolü oluşturun, gerekli kullanıcılara atayın ve kullanıcıya API için gereken permission'ları verin.

Kod, rol claim'inin adını `https://myenterpriseapi/roles` olarak yapılandırmıştır (`Program.cs` içindeki `RoleClaimType`). Auth0'ın rollerini access token'a bu adla eklemek için **Actions > Library** altında bir **Login / Post Login** action oluşturup aşağıdaki mantığı ekleyin; action'ı **Login** flow'una ekleyip deploy edin:

```javascript
exports.onExecutePostLogin = async (event, api) => {
  const roles = event.authorization?.roles;
  if (roles?.length) {
	api.accessToken.setCustomClaim("https://myenterpriseapi/roles", roles);
  }
};
```

`https://myenterpriseapi` namespace'i, projedeki role claim ayarıyla aynı olmalıdır. Farklı namespace kullanırsanız `Program.cs`'deki `RoleClaimType` değerini de güncelleyin. Auth0 rolünü kullanıcıya atamak tek başına yeterli değildir: access token'ın bu role claim'ini içerdiğini kontrol edin.

## Uygulama yapılandırması

Aşağıdaki JSON gerekli Auth0 ayarlarının biçimidir. `ClientId`, Swagger UI'ın çalıştığı ortamda tanımlanmalıdır; depodaki mevcut ayarlarda yalnızca `appsettings.Development.json` içinde bulunur:

```json
{
  "Auth0": {
	"Domain": "YOUR_TENANT_DOMAIN",
	"Audience": "YOUR_API_IDENTIFIER",
	"ClientId": "YOUR_SWAGGER_APPLICATION_CLIENT_ID"
  }
}
```

- `Domain`: Auth0 tenant domain'i; yalnızca domain kısmı yazılır (ör. `tenant.us.auth0.com`), `https://` eklenmez.
- `Audience`: Dashboard'da oluşturduğunuz API'nin **Identifier** değeriyle tamamen aynı olmalıdır.
- `ClientId`: Swagger UI için oluşturulan SPA uygulamasının Client ID'sidir. Yalnızca Swagger UI OAuth başlatırken kullanılır.

**Önemli:** Depodaki mevcut `appsettings.json` ile `appsettings.Development.json` farklı Auth0 domain ve audience değerleri içeriyor. `Development` ortamında `appsettings.Development.json`, aynı anahtarlar için temel ayarları geçersiz kılar; bu yüzden tek bir Auth0 tenant/API seçip iki dosyayı veya kullandığınız ortam değişkenlerini tutarlı hale getirin. Örnek değerleri kendi Dashboard bilgilerinizle değiştirin. Gerçek ortam sırlarını kaynak koda koymayın; environment variable veya .NET User Secrets kullanın. Örnek environment variable adları:

```text
Auth0__Domain
Auth0__Audience
Auth0__ClientId
```

## Program.cs servisleri ve istek hattı

`Program.cs` içinde kayıt edilen servis ve middleware'ler:

1. **`AddControllers()`**: Attribute routing kullanan API controller'larını etkinleştirir.
2. **`AddOpenApi()`**: ASP.NET Core OpenAPI belgesi üretim servislerini ekler; Development ortamında `MapOpenApi()` ile yerleşik OpenAPI endpoint'i yayınlanır.
3. **`AddEndpointsApiExplorer()`**: Endpoint metadata'sını API Explorer'a sunar; Swagger belge üreticisi endpoint'leri keşfeder.
4. **`AddSwaggerGen(...)`**: `v1` Swagger belgesini, başlık/açıklamayı ve OAuth2 `Authorization Code` şemasını tanımlar. Auth0 authorize ve token URL'leri `Auth0:Domain` değerinden türetilir. `openid`, `profile`, `email` ile API permission scope'ları Swagger belgesinde listelenir.
5. **`AddAuthentication(...).AddJwtBearer(...)`**: Varsayılan authenticate/challenge şemasını Bearer yapar. `Authority`, Auth0 tenant issuer'ına; `Audience`, API identifier'ına ayarlanır. `TokenValidationParameters` issuer, audience, yaşam süresi ve imza anahtarı doğrulamasını etkinleştirir. `RoleClaimType`, role tabanlı kontrollerin `https://myenterpriseapi/roles` claim'ini okumasını sağlar.
6. **`AddAuthorization(...)`**: Role ve permission policy'lerini tanımlar (aşağıdaki tabloya bakın).
7. **Development Swagger UI**: `OAuthClientId` ile SPA uygulamasını seçer, `OAuthUsePkce()` ile PKCE'yi açar, `audience` query parametresini Auth0 authorize isteğine ekler, scope ayıracını boşluk yapar ve talep edilecek scope'ları listeler. Bu ayar Swagger'da **Authorize** düğmesinin kullanılmasını sağlar.
8. **Middleware sırası**: `UseHttpsRedirection()`, `UseAuthentication()`, `UseAuthorization()` ve `MapControllers()` çağrılır. Kimlik doğrulama yetkilendirmeden önce çalışır. OpenAPI ve Swagger yalnızca `Development` ortamında açılır.

### Yetkilendirme policy'leri

| Policy | Gereksinim | Kullanıldığı yer |
|---|---|---|
| `AdminOnly` | `Admin` rolü | Şu anda controller'da policy adıyla kullanılmıyor; role örneği doğrudan `[Authorize(Roles = "Admin")]` ile gösteriliyor. |
| `ReadProducts` | `permissions` claim'inde `read:products` | `GET /api/products/reports` |
| `CreateProducts` | `permissions` claim'inde `create:products` | `POST /api/products/create` |
| `AdminProductManagement` | `Admin` rolü **ve** `permissions` claim'inde `create:products` | `DELETE /api/products/{id}` |

> `GET /api/products/reports` adı rapor endpoint'ini ima etse de mevcut kod `ReadProducts` policy'sini ister (`read:products`). `read:reports` scope'u Swagger'da listelenir ancak şu an route policy'si tarafından istenmiyor. İzin gereksinimini değiştirecekseniz policy ve Auth0 API permission tanımlarını birlikte güncelleyin.

## API endpoint'leri

| Method | Path | Erişim | Örnek yanıt |
|---|---|---|---|
| `GET` | `/api/products/public` | Anonim (`[AllowAnonymous]`) | `Public products` |
| `GET` | `/api/products/all` | Geçerli access token (`[Authorize]`) | `All products` |
| `GET` | `/api/products/admin` | `Admin` rolü | `Welcome Admin!` |
| `GET` | `/api/products/reports` | `read:products` permission'ı | `You have read:products permission` |
| `POST` | `/api/products/create` | `create:products` permission'ı | `Product created successfully` |
| `DELETE` | `/api/products/{id}` | `Admin` rolü ve `create:products` permission'ı | `Product {id} deleted successfully` |

Bu controller şu an örnek metin yanıtları döndürür; kalıcı ürün deposu veya gerçek CRUD işlemi içermez. `Models/Product.cs` örnek bir modeldir ve mevcut controller tarafından kullanılmaz.

## Çalıştırma ve deneme

Gereksinim: .NET 10 SDK. Önce yukarıdaki Auth0 ayarlarını ve callback adreslerini kendi ortamınıza göre düzenleyin. Depo kökünden:

```powershell
dotnet restore .\OAuth.Authorization.API\OAuth.Authorization.API.csproj
dotnet run --project .\OAuth.Authorization.API\OAuth.Authorization.API.csproj
```

`Properties/launchSettings.json` Development profilleriyle uygulama adresleri `https://localhost:7052` ve `http://localhost:5023` olarak tanımlıdır. Swagger UI:

```text
https://localhost:7052/swagger
```

veya HTTP profiliyle:

```text
http://localhost:5023/swagger
```

Swagger'da **Authorize** seçeneğini kullanarak Auth0 ile giriş yapın. Access token'ın `aud` değerinin API Identifier ile, `iss` değerinin Auth0 tenant domain'i ile eşleştiğini; gerekli `permissions` ve `https://myenterpriseapi/roles` claim'lerinin token'da bulunduğunu kontrol edin. Ardından endpoint'leri deneyin. Beklenen davranış: token olmadan korumalı endpoint'ler `401`, geçerli token olup gereken rol/permission yoksa `403` döndürür.

## Referans
mail: odevlerprojeler2015@gmail.com
Projeye ait paylaşılan yönlendirme: [ChatGPT paylaşımı](https://chatgpt.com/share/6b14a759-1d90-83ed-af29-90e8e377ac92). Bu doküman hazırlanırken bağlantı içeriği erişilebilir bir sohbet metni sunmadı (yalnızca genel paylaşım sayfası döndü); bu nedenle talimatlar doğrulanabilen proje kodu, NuGet yapılandırması ve Auth0 entegrasyon ayarlarına göre yazılmıştır.


