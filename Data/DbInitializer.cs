using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var rol in Roller.Tumu)
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                await roleManager.CreateAsync(new IdentityRole(rol));
            }
        }

        var config = services.GetRequiredService<IConfiguration>();
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var sifre = Gerekli(config, "Seed:DemoPassword");

        await KullaniciyiHazirla(users, Gerekli(config, "Seed:AdminEmail"), Gerekli(config, "Seed:AdminPassword"), "Eymen", "Çalışkan", Roller.Admin);
        var elif = await KullaniciyiHazirla(users, Gerekli(config, "Seed:VeterinerEmail"), sifre, "Elif", "Demir", Roller.Veteriner);
        var kerem = await KullaniciyiHazirla(users, Gerekli(config, "Seed:Veteriner2Email"), sifre, "Kerem", "Aydın", Roller.Veteriner);
        var ayse = await KullaniciyiHazirla(users, Gerekli(config, "Seed:UyeEmail"), sifre, "Ayşe", "Yılmaz", Roller.Uye);

        if (await db.Klinikler.AnyAsync())
        {
            return;
        }

        var kucukHayvan = new UzmanlikAlani { Ad = "Küçük hayvan" };
        var egzotik = new UzmanlikAlani { Ad = "Egzotik hayvan" };
        var cerrahi = new UzmanlikAlani { Ad = "Cerrahi" };
        var dermatoloji = new UzmanlikAlani { Ad = "Dermatoloji" };

        var muayene = HizmetOlustur("Muayene", "Genel sağlık kontrolü ve şikayete yönelik değerlendirme.", 30, 500m, 1);
        var asi = HizmetOlustur("Aşı", "Koruyucu aşı uygulaması ve aşı kartının güncellenmesi.", 20, 350m, 2);
        var kisirlastirma = HizmetOlustur("Kısırlaştırma", "Planlı cerrahi operasyon ve operasyon sonrası kontrol.", 90, 2500m, 3);
        var dis = HizmetOlustur("Diş temizliği", "Diş taşı temizliği ve ağız içi kontrol.", 45, 1200m, 4);
        var tiraz = HizmetOlustur("Tıraş ve bakım", "Tüy bakımı ve temel hijyen uygulaması.", 60, 800m, 5);

        var klinik = new Klinik
        {
            Ad = "PatiVet Veteriner Kliniği",
            Adres = "Arabacı Alanı Mah. Üniversite Cad. No: 42, Serdivan / Sakarya",
            Telefon = "0264 000 00 00",
            Aciklama = "Küçük dostlar için muayene, aşı, cerrahi ve bakım randevularını hekim müsaitliğine göre planlarız. Aşı geçmişi ve muayene notları hayvan kartında durur.",
            Aktif = true,
            Hizmetler = [muayene, asi, kisirlastirma, dis, tiraz]
        };

        foreach (var gun in Enum.GetValues<DayOfWeek>())
        {
            var kapali = gun == DayOfWeek.Sunday;
            var cumartesi = gun == DayOfWeek.Saturday;
            klinik.CalismaSaatleri.Add(new KlinikCalismaSaati
            {
                Gun = gun,
                Acilis = kapali ? default : new TimeOnly(9, 0),
                Kapanis = kapali ? default : cumartesi ? new TimeOnly(14, 0) : new TimeOnly(18, 0),
                Kapali = kapali
            });
        }

        klinik.Hekimler.Add(new VeterinerHekim
        {
            KullaniciId = elif.Id,
            Unvan = "Veteriner Hekim",
            Aktif = true,
            Uzmanliklar = [kucukHayvan, cerrahi],
            Hizmetler = [muayene, asi, kisirlastirma, dis, tiraz],
            Musaitlikler = Musaitlik(new TimeOnly(9, 0), new TimeOnly(17, 0), cumartesiBitis: new TimeOnly(13, 0))
        });

        klinik.Hekimler.Add(new VeterinerHekim
        {
            KullaniciId = kerem.Id,
            Unvan = "Veteriner Hekim",
            Aktif = true,
            Uzmanliklar = [kucukHayvan, dermatoloji, egzotik],
            Hizmetler = [muayene, asi],
            Musaitlikler = Musaitlik(new TimeOnly(12, 0), new TimeOnly(18, 0))
        });

        var randevuBaslangic = DateTime.Today.AddDays(2).AddHours(11);
        var derin = new EvcilHayvan
        {
            SahipId = ayse.Id,
            Ad = "Derin",
            Tur = "Tavşan",
            Irk = "Hollanda Lop",
            DogumTarihi = new DateOnly(2022, 4, 12),
            Kilo = 4.2m,
            AsiKayitlari =
            [
                new AsiKaydi
                {
                    AsiAdi = "Karma aşı",
                    UygulamaTarihi = new DateOnly(2025, 11, 2),
                    SonrakiDozTarihi = new DateOnly(2026, 11, 2),
                    Not = "Yıllık hatırlatma dozu."
                }
            ],
            Randevular =
            [
                new Randevu
                {
                    Hizmet = muayene,
                    VeterinerHekim = klinik.Hekimler.First(),
                    Baslangic = randevuBaslangic,
                    Bitis = randevuBaslangic.AddMinutes(muayene.SureDakika),
                    Ucret = muayene.Ucret,
                    Durum = RandevuDurumu.Bekliyor,
                    OlusturmaTarihi = DateTime.Now
                }
            ]
        };

        db.Add(klinik);
        db.Add(derin);
        await db.SaveChangesAsync();
    }

    private static async Task<ApplicationUser> KullaniciyiHazirla(
        UserManager<ApplicationUser> users,
        string email,
        string sifre,
        string ad,
        string soyad,
        string rol)
    {
        var mevcut = await users.FindByEmailAsync(email);
        if (mevcut is not null)
        {
            if (!await users.IsInRoleAsync(mevcut, rol))
            {
                await users.AddToRoleAsync(mevcut, rol);
            }

            return mevcut;
        }

        var kullanici = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            Ad = ad,
            Soyad = soyad
        };

        var sonuc = await users.CreateAsync(kullanici, sifre);
        if (!sonuc.Succeeded)
        {
            var hatalar = string.Join(" ", sonuc.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Kullanıcı oluşturulamadı ({email}): {hatalar}");
        }

        await users.AddToRoleAsync(kullanici, rol);
        return kullanici;
    }

    private static Hizmet HizmetOlustur(string ad, string aciklama, int sure, decimal ucret, int sira) => new()
    {
        Ad = ad,
        Aciklama = aciklama,
        SureDakika = sure,
        Ucret = ucret,
        Sira = sira,
        Aktif = true
    };

    private static List<HekimMusaitlik> Musaitlik(TimeOnly baslangic, TimeOnly bitis, TimeOnly? cumartesiBitis = null)
    {
        var gunler = new[]
        {
            DayOfWeek.Monday,
            DayOfWeek.Tuesday,
            DayOfWeek.Wednesday,
            DayOfWeek.Thursday,
            DayOfWeek.Friday
        };

        var liste = gunler.Select(gun => new HekimMusaitlik
        {
            Gun = gun,
            Baslangic = baslangic,
            Bitis = bitis
        }).ToList();

        if (cumartesiBitis is not null)
        {
            liste.Add(new HekimMusaitlik
            {
                Gun = DayOfWeek.Saturday,
                Baslangic = baslangic,
                Bitis = cumartesiBitis.Value
            });
        }

        return liste;
    }

    private static string Gerekli(IConfiguration config, string anahtar) =>
        config[anahtar] ?? throw new InvalidOperationException($"Yapılandırma anahtarı eksik: {anahtar}");
}
