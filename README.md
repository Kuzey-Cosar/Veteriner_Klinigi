# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci No** | G231210087 |
| **Ad Soyad** | Kuzey Coşar |
| **Ders Grubu** | 2. Öğretim A Grubu |
| **GitHub** | https://github.com/Kuzey-Cosar/Veteriner_Klinigi |

Sakarya Üniversitesi · Web Programlama Dersi · 2026-2027 Güz Dönemi Proje Ödevi

---

## İçindekiler

1. [Proje Hakkında](#1-proje-hakkında)
2. [Kullanılan Teknolojiler](#2-kullanılan-teknolojiler)
3. [Kurulum ve Çalıştırma](#3-kurulum-ve-çalıştırma)
4. [Roller ve Hazır Hesaplar](#4-roller-ve-hazır-hesaplar)
5. [Veritabanı Modeli (ER Diyagramı)](#5-veritabanı-modeli-er-diyagramı)
6. [Mimari ve Proje Yapısı](#6-mimari-ve-proje-yapısı)
7. [Önemli İş Kuralları](#7-önemli-iş-kuralları)
8. [Ekran Görüntüleri](#8-ekran-görüntüleri)
9. [REST API](#9-rest-api)
10. [MCP Sunucusu (Yapay Zekâ Entegrasyonu)](#10-mcp-sunucusu-yapay-zekâ-entegrasyonu)
11. [Güvenlik](#11-güvenlik)

---

## 1. Proje Hakkında

**Pati Veteriner Kliniği**, ASP.NET Core MVC ile geliştirilmiş bir veteriner kliniği randevu ve hasta takip sistemidir.

- **Klinik yönetimi:** Kliniğin çalışma saatleri, sunduğu hizmetler (muayene, aşı, kısırlaştırma, diş temizliği, tıraş ve bakım...) ile bu hizmetlerin süre ve ücretleri tanımlanır.
- **Veteriner hekimler:** Her hekimin uzmanlık alanları, verebildiği hizmetler ve haftalık çalışma saatleri tutulur. Her hekimin kendi giriş hesabı vardır.
- **Hayvan sahipleri:** Siteye üye olur, birden fazla evcil hayvan kaydeder (tür, ırk, doğum tarihi, kilo, isteğe bağlı fotoğraf) ve hayvanlarının aşı kayıtlarını tutar.
- **Randevu sistemi:** Üye; hayvanını, hizmeti ve tarihi seçer, sistem o gün uygun olan hekimleri ve boş saatleri listeler. Hekimin müsaitliği, önceki randevular ve **hizmet süresi** dikkate alınır. Randevu "Onay Bekliyor" durumunda oluşur; Admin veya ilgili veteriner onaylar ya da reddeder. Tamamlanan randevu için hekim muayene notu girer.
- **REST API:** Hekimler, hizmetler, aşı takvimi, randevular ve hizmet bazlı ciro raporu için DTO döndüren, LINQ ile filtreleme yapan uçlar.
- **MCP sunucusu:** Uygulamanın işlevleri bir yapay zekâ asistanının çağırabileceği araçlar olarak sunulur. Hayvan sahibi asistana *"Pamuk'un bir sonraki aşısı ne zaman?"* diye sorduğunda cevap doğrudan bu uygulamadan gelir.

---

## 2. Kullanılan Teknolojiler

| Alan | Teknoloji |
|---|---|
| Çatı | ASP.NET Core MVC (.NET 10 LTS), C# |
| Veritabanı | SQLite, Entity Framework Core 10 (Code First + Migration), LINQ |
| Kimlik / Yetki | ASP.NET Core Identity, rol bazlı yetkilendirme |
| API | ASP.NET Core Web API (`[ApiController]`), OpenAPI + Scalar arayüzü |
| Yapay zekâ | ModelContextProtocol.AspNetCore (MCP C# SDK) |
| Arayüz | Bootstrap 5, HTML5, CSS3, JavaScript, jQuery, jQuery Validation |
| Diğer | GitHub Actions (her push'ta otomatik derleme kontrolü) |

---

## 3. Kurulum ve Çalıştırma

**Gereksinimler:** [.NET 10 SDK](https://dotnet.microsoft.com/download), Git. MCP testi için ayrıca Node.js.

```bash
git clone https://github.com/Kuzey-Cosar/Veteriner_Klinigi
cd Veteriner_Klinigi/VeterinerKlinik
dotnet run
```

Uygulama `http://localhost:5283` adresinde açılır.

- Veritabanı (`veteriner.db`) ilk çalıştırmada **migration'lar uygulanarak otomatik oluşturulur** ve örnek veriler (roller, admin, örnek hekim, hizmetler, örnek üye ve hayvanı) eklenir.
- Bağlantı dizesi şifre içermez (SQLite dosyası). Veritabanı dosyası ve yüklenen fotoğraflar `.gitignore` ile depo dışında tutulur.

| Adres | Açıklama |
|---|---|
| `http://localhost:5283` | Web uygulaması |
| `http://localhost:5283/scalar` | REST API dokümantasyonu ve test arayüzü (geliştirme ortamı) |
| `http://localhost:5283/openapi/v1.json` | OpenAPI belgesi |
| `http://localhost:5283/mcp` | MCP sunucu ucu (token gerekir) |

---

## 4. Roller ve Hazır Hesaplar

| Rol | E-posta | Şifre | Yetkiler |
|---|---|---|---|
| **Admin** | `g231210087@sakarya.edu.tr` | `sau` | Admin paneli; klinik bilgisi, hizmet, uzmanlık, veteriner ve çalışma saati yönetimi; tüm randevuları filtreleme, onaylama/reddetme, silme; ciro raporu |
| **Veteriner** | `veteriner@klinik.com` | `123` | Veteriner paneli; **sadece kendi** randevularını onaylama/reddetme, muayene notu girme, hastanın aşı geçmişini görme |
| **Üye** (hayvan sahibi) | `uye@test.com` | `123` | Evcil hayvan ve aşı kaydı yönetimi, randevu alma/iptal, MCP token oluşturma |

Siteden **Kayıt Ol** sayfasıyla oluşturulan her hesap otomatik olarak **Üye** rolünü alır. Veteriner hesapları Admin tarafından hekim eklenirken oluşturulur.

---

## 5. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    Kullanici ||--o{ EvcilHayvan : "sahibidir"
    Kullanici |o--o| Veteriner : "giriş hesabı"
    EvcilHayvan ||--o{ AsiKaydi : "aşıları"
    EvcilHayvan ||--o{ Randevu : "randevuları"
    Veteriner ||--o{ Randevu : "randevuları"
    Hizmet ||--o{ Randevu : "hizmeti"
    Veteriner ||--o{ MusaitlikSaati : "çalışma saatleri"
    Veteriner }o--o{ Hizmet : "verebildiği hizmetler"
    Veteriner }o--o{ Uzmanlik : "uzmanlık alanları"

    Kullanici {
        string Id PK
        string AdSoyad
        string Email
        string PhoneNumber
    }
    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
        TimeOnly AcilisSaati
        TimeOnly KapanisSaati
    }
    Hizmet {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
    }
    Uzmanlik {
        int Id PK
        string Ad
    }
    Veteriner {
        int Id PK
        string Ad
        string Soyad
        string Telefon
        string KullaniciId FK "benzersiz"
    }
    MusaitlikSaati {
        int Id PK
        int VeterinerId FK
        DayOfWeek Gun
        TimeOnly Baslangic
        TimeOnly Bitis
    }
    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string Irk
        DateOnly DogumTarihi
        decimal Kilo
        string FotografYolu
        string SahipId FK
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        DateOnly YapildigiTarih
        DateOnly SonrakiDozTarihi "boş olabilir"
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        DateTime Baslangic
        int SureDakika "hizmetten kopyalanır"
        decimal Ucret "hizmetten kopyalanır"
        RandevuDurumu Durum
        string RedNedeni
        string MuayeneNotu
    }
```

**Tablolar hakkında notlar**

- `Kullanici`, Identity'nin `IdentityUser` sınıfından türetilmiştir. Roller Identity'nin `AspNetRoles` / `AspNetUserRoles` tablolarında tutulur.
- `Veteriner ↔ Hizmet` ve `Veteriner ↔ Uzmanlik` **çoka çok** ilişkilerdir. Ara tablolar (`VeterinerHizmetleri`, `VeterinerUzmanliklari`) EF Core tarafından oluşturulur.
- `Veteriner.KullaniciId` benzersizdir: bir giriş hesabı yalnızca bir hekime bağlanabilir.
- `Randevu`, oluşturulduğu andaki **süre ve ücreti kendi üzerine kopyalar**. Hizmetin fiyatı sonradan değişse de geçmiş randevular ve ciro raporu etkilenmez.
- `RandevuDurumu`: `Bekliyor → Onaylandi / Reddedildi`, `Onaylandi → Tamamlandi` (muayene notu ile) ve üye tarafından `IptalEdildi`.
- **Silme davranışları:** Hayvan silinince aşı kayıtları da silinir (*Cascade*). Randevusu olan hayvan, hekim veya hizmet silinemez (*Restrict*), böylece geçmiş kayıtlar bozulmaz.
- Klinik tek kayıttır (ödevde tek klinik üzerinde çalışmaya izin verilmektedir); Admin düzenler.

---

## 6. Mimari ve Proje Yapısı

İş kuralları **tek bir servis katmanında** yazılmıştır. MVC sayfaları, REST API ve MCP araçları bu servisleri çağırır; böylece örneğin randevu çakışma kuralı üç kanalda da birebir aynı çalışır.

```
        ┌───────────────┐   ┌───────────────┐   ┌───────────────┐
        │ MVC Sayfaları │   │   REST API    │   │  MCP Araçları │
        │ (Controllers) │   │(Controllers/  │   │    (Mcp/)     │
        │               │   │     Api)      │   │               │
        └───────┬───────┘   └───────┬───────┘   └───────┬───────┘
                └───────────────────┼───────────────────┘
                           ┌────────▼────────┐
                           │  Servis Katmanı │  RandevuServisi, AsiServisi
                           └────────┬────────┘
                           ┌────────▼────────┐
                           │ EF Core + SQLite│  UygulamaDbContext
                           └─────────────────┘
```

```
VeterinerKlinik/
├── Areas/Admin/            Admin paneli (Panel, Klinik, Hizmet, Uzmanlik, Veteriner, Randevu)
├── Controllers/            Üye ve veteriner sayfaları (Hesap, EvcilHayvan, Randevu, VeterinerPaneli, McpErisim)
│   └── Api/                REST API (Hizmetler, Veterinerler, Hayvanlar, Randevular, Raporlar)
├── Data/                   DbContext, başlangıç verileri, roller
├── Mcp/                    MCP araçları ve token doğrulama
├── Migrations/             EF Core migration'ları
├── Models/
│   ├── Entities/           Veritabanı varlıkları
│   ├── ViewModels/         Form modelleri
│   └── Dtos/               API ve servis veri transfer nesneleri
├── Services/               İş kuralları (RandevuServisi, AsiServisi)
├── Views/                  Razor görünümleri
└── wwwroot/                CSS, JS, Bootstrap, jQuery
```

---

## 7. Önemli İş Kuralları

**Randevu çakışma kontrolü** (`RandevuServisi`)

İki zaman aralığı `A_başlangıç < B_bitiş` **ve** `B_başlangıç < A_bitiş` ise çakışır. Bitiş zamanı `başlangıç + hizmet süresi` olarak hesaplanır; böylece 90 dakikalık bir kısırlaştırma, 20 dakikalık başka bir muayenenin üzerine denk gelemez. Sadece `Bekliyor` ve `Onaylandi` durumundaki randevular dolu sayılır.

Randevu kaydedilirken sırasıyla kontrol edilenler:
1. Hayvan giriş yapan kullanıcıya ait mi?
2. Seçilen hekim bu hizmeti veriyor mu?
3. Saat geçmişte mi?
4. Hizmetin tamamı hekimin o günkü çalışma aralıklarından birine sığıyor mu?
5. Hekimin o saatte başka bir randevusu var mı?

Herhangi biri sağlanmazsa randevu oluşturulmaz ve kullanıcıya **nedeni** gösterilir, örneğin *"Ayşe Yılmaz bu saatte dolu (10:00 - 10:20 arası başka bir randevusu var)."*

**Uygun saatler:** Seçilen gün için hizmeti verebilen her hekimin çalışma aralığında 15'er dakika ilerlenir; hizmet süresi aralığa sığıyor ve hiçbir randevuyla çakışmıyorsa o saat listelenir. Randevu alma ekranında bu liste jQuery ile sayfa yenilenmeden getirilir.

**Çalışma saatleri:** Hekim çalışma aralıkları klinik açılış-kapanış saatleri içinde olmalıdır ve aynı gün içinde birbiriyle çakışamaz.

**Validation:** Kurallar model sınıflarında DataAnnotations ile tanımlıdır. İstemci tarafında jQuery Validation, sunucu tarafında `ModelState` aynı kuralları kontrol eder. Veritabanı gerektiren kurallar (aynı isimde hizmet, e-posta kullanımda vb.) sunucuda kontrol edilir.

---

## 8. Ekran Görüntüleri

| | |
|---|---|
| **Ana sayfa** ![Ana sayfa](docs/ekran-goruntuleri/01-ana-sayfa.png) | **Admin paneli** ![Admin paneli](docs/ekran-goruntuleri/02-admin-panel.png) |
| **Veteriner hekim yönetimi** ![Hekimler](docs/ekran-goruntuleri/03-veteriner-yonetimi.png) | **Hayvanlarım** ![Hayvanlarım](docs/ekran-goruntuleri/04-hayvanlarim.png) |
| **Hayvan detayı ve aşı takvimi** ![Hayvan detayı](docs/ekran-goruntuleri/05-hayvan-detay.png) | **Randevu alma (uygun saatler)** ![Randevu al](docs/ekran-goruntuleri/06-randevu-al.png) |
| **Çakışma uyarısı** ![Çakışma](docs/ekran-goruntuleri/07-cakisma-uyarisi.png) | **Veteriner paneli** ![Veteriner paneli](docs/ekran-goruntuleri/08-veteriner-paneli.png) |

---

## 9. REST API

Tüm uçlar **entity yerine DTO** döndürür ve uygun HTTP durum kodlarını kullanır. İş kuralları MVC ile aynı servis katmanındadır. Etkileşimli dokümantasyon: `/scalar`.

| Metot | Uç | Açıklama | Yetki |
|---|---|---|---|
| `GET` | `/api/hizmetler?maksUcret=` | Hizmet listesi (ücrete göre filtre) | Herkes |
| `GET` | `/api/hizmetler/{id}` | Tek hizmet | Herkes |
| `GET` | `/api/veterinerler?uzmanlik=&hizmetId=&gun=` | Tüm veteriner hekimler (LINQ filtreleri) | Herkes |
| `GET` | `/api/veterinerler/{id}` | Tek hekim | Herkes |
| `GET` | `/api/veterinerler/uygun?hizmetId=&tarih=` | Belirli tarihte, seçilen hizmet için uygun hekimler ve boş saatler | Herkes |
| `GET` | `/api/hayvanlar?tur=` | Giriş yapan üyenin hayvanları | Üye |
| `GET` | `/api/hayvanlar/{id}/asilar` | Bir evcil hayvanın aşı geçmişi ve yaklaşan aşıları | Üye (kendi hayvanı) |
| `GET` | `/api/randevular?durum=` | Üyenin randevuları | Üye |
| `GET` | `/api/randevular/{id}` | Tek randevu | Üye (kendi randevusu) |
| `POST` | `/api/randevular` | Randevu talebi oluşturur (`Bekliyor`) | Üye |
| `DELETE` | `/api/randevular/{id}` | Randevuyu iptal eder | Üye |
| `GET` | `/api/raporlar/hizmet-ciro?baslangic=&bitis=` | Hizmet türüne göre randevu sayısı ve ciro raporu | Admin |

**Kullanılan durum kodları:** `200 OK`, `201 Created` (+ `Location` başlığı), `204 No Content`, `400 Bad Request` (hatalı istek veya iş kuralı ihlali, nedeni gövdede), `401 Unauthorized` (giriş yapılmamış), `403 Forbidden` (rol yetkisi yok), `404 Not Found` (kayıt yok veya başka kullanıcıya ait).

### Örnek 1: Aşı takvimi

```http
GET /api/hayvanlar/1/asilar
```

```json
HTTP/1.1 200 OK
Content-Type: application/json; charset=utf-8

{
  "evcilHayvanId": 1,
  "evcilHayvanAdi": "Pamuk",
  "yapilanAsilar": [
    { "id": 1, "asiAdi": "Karma Aşı", "yapildigiTarih": "2026-06-01", "sonrakiDozTarihi": "2027-06-01" },
    { "id": 2, "asiAdi": "Kuduz", "yapildigiTarih": "2026-01-15", "sonrakiDozTarihi": "2027-01-15" }
  ],
  "yaklasanAsilar": [
    { "id": 2, "asiAdi": "Kuduz", "yapildigiTarih": "2026-01-15", "sonrakiDozTarihi": "2027-01-15" },
    { "id": 1, "asiAdi": "Karma Aşı", "yapildigiTarih": "2026-06-01", "sonrakiDozTarihi": "2027-06-01" }
  ]
}
```

### Örnek 2: Randevu oluşturma

```http
POST /api/randevular
Content-Type: application/json

{
  "evcilHayvanId": 1,
  "hizmetId": 1,
  "veterinerId": 1,
  "baslangic": "2026-12-21T10:00"
}
```

```json
HTTP/1.1 201 Created
Location: http://localhost:5283/api/randevular/5

{
  "id": 5,
  "evcilHayvan": "Pamuk",
  "hizmet": "Genel Muayene",
  "veteriner": "Ayşe Yılmaz",
  "baslangic": "2026-12-21T10:00:00",
  "sureDakika": 20,
  "ucret": 500,
  "durum": "Bekliyor",
  "redNedeni": null,
  "muayeneNotu": null
}
```

Aynı istek tekrar gönderildiğinde:

```json
HTTP/1.1 400 Bad Request

{ "hata": "Ayşe Yılmaz bu saatte dolu (10:00 - 10:20 arası başka bir randevusu var)." }
```

### Örnek 3: Hizmet bazlı ciro raporu (LINQ `GroupBy`)

```http
GET /api/raporlar/hizmet-ciro?baslangic=2026-12-01&bitis=2026-12-31
```

```json
[
  { "hizmetId": 1, "hizmetAdi": "Genel Muayene", "toplamRandevu": 4, "tamamlananRandevu": 2,
    "bekleyenVeyaOnayli": 2, "ciro": 1000, "beklenenGelir": 500 },
  { "hizmetId": 2, "hizmetAdi": "Aşı", "toplamRandevu": 1, "tamamlananRandevu": 0,
    "bekleyenVeyaOnayli": 1, "ciro": 0, "beklenenGelir": 0 }
]
```

![Scalar API arayüzü](docs/ekran-goruntuleri/09-api-scalar.png)

---

## 10. MCP Sunucusu (Yapay Zekâ Entegrasyonu)

Uygulama, **Model Context Protocol** üzerinden yapay zekâ asistanlarının (Claude Desktop, VS Code vb.) çağırabileceği araçlar sunar. Sunucu resmî `ModelContextProtocol.AspNetCore` paketiyle yazılmıştır ve web uygulamasıyla aynı süreçte, `/mcp` adresinde **Streamable HTTP** üzerinden çalışır.

### Araçlar

| Araç | Tür | Açıklama |
|---|---|---|
| `uygun_saatler(hizmetId, tarih)` | Okuma | O gün, seçilen hizmet için boş olan hekim ve saatleri listeler |
| `asi_takvimi(hayvanAdi)` | Okuma | Evcil hayvanın geçmiş ve yaklaşan aşılarını döner |
| `randevu_olustur(hayvanAdi, hizmetId, veterinerId, tarih, saat)` | **Yazma** | `Bekliyor` durumunda randevu oluşturur; çakışma varsa nedenini açıklar |
| `hizmetleri_listele()` | Okuma | Hizmetleri numara, süre ve ücretleriyle listeler |
| `hayvanlarim()` | Okuma | Kullanıcının evcil hayvanlarını listeler |
| `randevularim()` | Okuma | Kullanıcının randevularını durumlarıyla listeler |

Araçlar `Mcp/KlinikAraclari.cs` dosyasındadır ve **MVC sayfaları ile REST API'nin kullandığı aynı servisleri** (`RandevuServisi`, `AsiServisi`) çağırır.

### Yetkilendirme

- MCP istemcileri tarayıcı çerezi kullanamadığı için her üye, site içindeki **🤖 Asistan** sayfasından kişisel bir erişim anahtarı (token) oluşturur.
- İstemci her istekte `Authorization: Bearer <token>` başlığını gönderir. `McpTokenHandler` token'ın SHA-256 özetini veritabanındaki özetle karşılaştırır. **Token'ın kendisi veritabanında saklanmaz.**
- `/mcp` ucu `RequireAuthorization("McpErisimi")` ile korunur: token yoksa veya geçersizse istek `401` ile reddedilir.
- Araç metotlarındaki `ClaimsPrincipal` parametresi SDK tarafından token sahibiyle doldurulur ve asistana gösterilmez. Tüm sorgular bu kullanıcıya göre filtrelendiği için **araçlar yalnızca ilgili kullanıcının verisini döndürür**.

### Bağlanma

**MCP Inspector ile test** (ücretli bir yapay zekâ aboneliği gerekmez):

```bash
npx @modelcontextprotocol/inspector
```

Açılan arayüzde *Transport Type:* `Streamable HTTP`, *URL:* `http://localhost:5283/mcp`, *Authentication:* `Authorization` başlığına `Bearer <token>` girilip **Connect** denir.

**VS Code** (`.vscode/mcp.json`):

```json
{
  "servers": {
    "veteriner-klinik": {
      "type": "http",
      "url": "http://localhost:5283/mcp",
      "headers": { "Authorization": "Bearer vk_..." }
    }
  }
}
```

### Örnek kullanım

| | |
|---|---|
| **`asi_takvimi` çağrısı** ![asi_takvimi](docs/ekran-goruntuleri/10-mcp-asi-takvimi.png) | **`randevu_olustur` çağrısı** ![randevu_olustur](docs/ekran-goruntuleri/11-mcp-randevu-olustur.png) |

---

## 11. Güvenlik

- **Rol bazlı yetkilendirme:** Admin sayfaları `[Authorize(Roles = "Admin")]`, veteriner paneli `Veteriner`, üye sayfaları `Uye` rolüyle korunur.
- **Nesne düzeyinde yetki (IDOR koruması):** Üye sayfalarındaki tüm sorgular `SahipId == giriş yapan kullanıcı` şartıyla yapılır. Adres çubuğunda id değiştirilerek başka bir üyenin hayvanı, aşı kaydı veya randevusu açılmaya çalışılırsa **404** döner. Veteriner yalnızca kendi randevularını yönetebilir.
- **Formdaki değere güvenmeme:** Kayıt sahibi (`SahipId`) ve ilişkili hayvan id'si formdan değil oturumdan / doğrulanmış kayıttan alınır. Düzenlemelerde yalnızca formdaki alanlar tek tek güncellenir (overposting koruması).
- **CSRF:** Tüm POST formlarında anti-forgery token (`[ValidateAntiForgeryToken]`) kullanılır.
- **Dosya yükleme:** Sadece JPG/PNG/WEBP ve en fazla 2 MB kabul edilir. Dosya adı kullanıcıdan alınmaz, `Guid` ile rastgele verilir.
- **Açık yönlendirme:** Giriş sonrası ve listelere dönüşte `returnUrl` için `Url.IsLocalUrl` kontrolü yapılır.
- **Gizli bilgiler:** Depoda parola veya API anahtarı yoktur. SQLite bağlantı dizesi parola içermez; veritabanı dosyası ve yüklenen fotoğraflar `.gitignore` ile hariç tutulur. MCP token'ları özet (hash) olarak saklanır.
