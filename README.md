# PatiVet — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** `b231210022`
- **Adı Soyadı:** Eymen Çalışkan
- **Ders Grubu:** 1. Öğretim A Grubu
- **GitHub Bağlantısı:** https://github.com/eymencaliskansau/pativet-veteriner-klinigi

## Proje Hakkında

PatiVet; **ASP.NET Core MVC (.NET 10 LTS)**, **Entity Framework Core (SQLite)**, **ASP.NET Core Identity**, **REST API** ve **Model Context Protocol (MCP)** kullanılarak geliştirilen bir veteriner kliniği randevu ve hasta takip sistemidir.

Bu sistemle evcil hayvan sahipleri hayvanlarının profillerini ve aşı geçmişlerini takip edebilir, veteriner hekimlerin çalışma saatleri ve hizmet sürelerine göre çakışmasız randevu oluşturabilir; veteriner hekimler randevu ve hasta muayene/aşı kayıtlarını yönetebilir; yöneticiler ise klinik, hizmet ve hekim tanımlamalarını tek panelden yürütebilir.

### Teknoloji Yığını
- **Backend & Web:** ASP.NET Core MVC (.NET 10)
- **Veritabanı & ORM:** Entity Framework Core + SQLite
- **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (`Admin`, `Veteriner`, `Uye` rolleri)
- **Arayüz:** Razor Views + Bootstrap 5 + jQuery Validation
- **API & Yapay Zekâ Entegrasyonu:** REST API (DTO + LINQ) ve MCP Sunucusu (`ModelContextProtocol.AspNetCore`)

### Planlanan Modüller
- Klinik tanıtımı, çalışma saatleri ve hizmet kataloğu
- 3 rol bazlı (`Admin`, `Veteriner`, `Uye`) yetkilendirme ve güvenlik kontrolleri
- Evcil hayvan kayıtları ve yaklaşan/gecikmiş aşı takibi
- Çakışma kontrollü 15 dakikalık slot üretimi ve randevu onay/muayene akışı
- Raporlama amaçlı REST API uçları ve MCP araçları
