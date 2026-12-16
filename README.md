# PatiVet — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** `b231210022`
- **Adı Soyadı:** Eymen Çalışkan
- **Ders Grubu:** 1. Öğretim A Grubu
- **GitHub Bağlantısı:** https://github.com/eymencaliskansau/pativet-veteriner-klinigi

---

## Proje Hakkında

PatiVet; **ASP.NET Core MVC (.NET 10 LTS)**, **Entity Framework Core (SQLite)**, **ASP.NET Core Identity**, **REST API** ve **Model Context Protocol (MCP)** kullanılarak geliştirilmiş bir veteriner kliniği randevu ve hasta takip sistemidir.

### Temel Özellikler
- **3 Rol Bazlı Yetkilendirme:** `Admin`, `Veteriner`, `Uye`
- **Klinik ve Hizmet Yönetimi:** Klinik çalışma saatleri, sunulan hizmetlerin süre ve ücret tanımları
- **Veteriner Hekim Yönetimi:** Uzmanlık alanları, verebildiği hizmetler ve haftalık müsaitlik saatleri
- **Evcil Hayvan ve Aşı Takibi:** Üyeye özel evcil hayvan kartları, aşı geçmişi ve yaklaşan/gecikmiş doz uyarıları
- **Çakışma Kontrollü Randevu Sistemi:** Hizmet süresi + hekim müsaitliği + klinik saatleri + hayvan/hekim mevcut randevuları dikkate alınarak 15 dakikalık slot üretimi; `Bekliyor` → `Onaylandi` / `Reddedildi` / `Tamamlandi` (muayene notu) / `Iptal` akışı
- **REST API ve Raporlama:** DTO tabanlı, LINQ sorgulu ve HTTP durum kodlu uçlar (`/api/...`)
- **MCP Sunucusu (`/mcp`):** Yapay zekâ asistanlarının Bearer token yetkilendirmesi ile çağırabileceği servis katmanı paylaşımlı araçlar

---

## Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    AspNetUsers ||--o{ EvcilHayvanlar : "sahip"
    AspNetUsers ||--o| VeterinerHekimler : "hesap"
    Klinikler ||--o{ KlinikCalismaSaatleri : "saatler"
    Klinikler ||--o{ Hizmetler : "hizmetler"
    Klinikler ||--o{ VeterinerHekimler : "hekimler"
    VeterinerHekimler ||--o{ HekimMusaitlikleri : "musaitlik"
    VeterinerHekimler }o--o{ UzmanlikAlanlari : "uzmanlik"
    VeterinerHekimler }o--o{ Hizmetler : "verir"
    EvcilHayvanlar ||--o{ AsiKayitlari : "asilar"
    EvcilHayvanlar ||--o{ Randevular : "randevular"
    Hizmetler ||--o{ Randevular : "hizmet"
    VeterinerHekimler ||--o{ Randevular : "hekim"
```

---

## Kurulum ve Çalıştırma

1. `appsettings.json` içindeki `Seed:AdminEmail` değeri (`b231210022@sakarya.edu.tr`) üzerinden yönetici hesabı otomatik oluşturulur.
2. MCP API anahtarını depoya eklemeden yerel gizli ayarlara tanımlayın:
   ```powershell
   dotnet user-secrets set "Mcp:ApiKey" "gizli-mcp-anahtariniz"
   ```
   *(Alternatif olarak `.gitignore` tarafından hariç tutulan `appsettings.Development.local.json` dosyasını kullanabilirsiniz.)*
3. Uygulamayı başlatın:
   ```powershell
   dotnet run
   ```

---

## REST API Uçları

| Yöntem | Uç | Yetki | Açıklama |
|---|---|---|---|
| `GET` | `/api/hekimler` | Açık | Aktif veteriner hekimleri uzmanlık ve hizmetleriyle DTO olarak döner (`200`). |
| `GET` | `/api/hekimler/uygun?hizmetId=1&tarih=2026-12-07` | Açık | Seçilen tarih ve hizmet için uygun hekim saatlerini döner (`200`, `400`, `404`). |
| `GET` | `/api/hayvanlar/{id}/asilar` | Giriş gerekli | Kullanıcının yetkili olduğu evcil hayvanın aşı takvimini döner (`200`, `404`). |
| `GET` | `/api/rapor/hizmetler` | `Admin` | LINQ `GroupBy` ile hizmet türüne göre randevu sayısı ve toplam ciro raporunu döner (`200`). |
| `POST` | `/api/randevular` | `Uye` | Çakışma kontrolüyle `Bekliyor` durumunda randevu oluşturur (`201`, `400`). |
| `GET` | `/api/randevular/{id}` | `Uye` | Üyenin kendi randevusunun özet DTO'sunu döner (`200`, `404`). |

### Örnek İstek ve Cevap
**İstek:**
```http
GET /api/hekimler HTTP/1.1
```
**Cevap (`200 OK`):**
```json
[
  {
    "id": 1,
    "ad": "Veteriner Hekim Elif Demir",
    "unvan": "Veteriner Hekim",
    "uzmanliklar": ["Cerrahi", "Küçük hayvan"],
    "hizmetler": ["Muayene", "Aşı", "Kısırlaştırma", "Diş temizliği", "Tıraş ve bakım"]
  }
]
```

---

## MCP (Model Context Protocol) Araçları

MCP sunucusu `/mcp` ucundan Streamable HTTP taşımı ile hizmet verir ve `Authorization: Bearer <Mcp:ApiKey>` başlığı ile korunur.

| Araç | Açıklama | Veri Yazma |
|---|---|---|
| `hizmetleri_listele` | Aktif hizmetleri (ID, ad, süre, ücret) listeler. | Hayır |
| `hayvanlarim` | Kimliği doğrulanan üyenin evcil hayvanlarını listeler. | Hayır |
| `uygun_saatler` | Seçilen `hizmetId` ve `tarih` için boş hekim saatlerini listeler. | Hayır |
| `asi_takvimi` | Kullanıcının kendi hayvanının geçmiş ve yaklaşan aşılarını döner. | Hayır |
| `randevu_olustur` | Kullanıcının kendi hayvanı için `Bekliyor` durumunda randevu oluşturur; çakışma varsa nedenini açıklar. | Evet |

---

## Uygulama Ekranları ve Rotalar

- **Genel Vitrin:** `/` (Ana Sayfa), `/Klinik` (Klinik Bilgileri ve Çalışma Saatleri), `/Hizmetler` (Hizmet Kataloğu)
- **Üye İşlemleri (`Uye`):** `/Hayvanlar` (Evcil Hayvan ve Aşı Takibi), `/Randevular` (Çakışma Kontrollü Randevu Alma ve Geçmiş)
- **Veteriner Hekim Paneli (`Veteriner`):** `/HekimPanel` (Randevu Onay/Red/Muayene Notu ve Hasta Kartından Aşı Girişi)
- **Yönetim Paneli (`Admin`):** `/Yonetim` (LINQ Hizmet Ciro Raporu, Klinik/Saatler, Hizmet CRUD, Hekim CRUD ve Randevular)
- **API & MCP:** `/api/...` (REST Uçları) ve `/mcp` (Streamable HTTP MCP Sunucusu)
