# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci No** | G231210087 |
| **Ad Soyad** | Kuzey Coşar |
| **Ders Grubu** | 2. Öğretim A Grubu |
| **GitHub** | https://github.com/Kuzey-Cosar/Veteriner_Klinigi |

## Proje Hakkında

Sakarya Üniversitesi Web Programlama dersi (2026-2027 Güz) proje ödevi.

ASP.NET Core MVC (.NET 10) ile geliştirilen bu uygulama bir veteriner kliniğinin şu işlerini yönetir:

- Kliniğin sunduğu hizmetler (muayene, aşı, kısırlaştırma vb.), süreleri ve ücretleri
- Veteriner hekimler, uzmanlık alanları ve haftalık müsaitlik saatleri
- Hayvan sahipleri, evcil hayvanları ve aşı kayıtları
- Randevular (çakışma kontrolü ve Bekliyor → Onaylandı/Reddedildi akışı) ile muayene notları
- LINQ ile filtreleme yapan bir REST API
- Yapay zekâ asistanlarının çağırabileceği bir MCP (Model Context Protocol) sunucusu

## Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10 LTS), C#
- Entity Framework Core (Code First, Migration) ve SQLite
- ASP.NET Core Identity (rol bazlı yetkilendirme: Admin, Veteriner, Uye)
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5, jQuery, jQuery Validation

_Rapor bölümleri (ER diyagramı, ekran görüntüleri, API uçları, MCP araçları) proje ilerledikçe eklenecektir._
