using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Admin)]
public class YonetimController(ApplicationDbContext db, RandevuServisi randevular) : Controller
{
    public async Task<IActionResult> Index()
    {
        var sonRandevular = await db.Randevular
            .AsNoTracking()
            .Include(r => r.EvcilHayvan).ThenInclude(h => h.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.VeterinerHekim).ThenInclude(h => h.Kullanici)
            .OrderByDescending(r => r.OlusturmaTarihi)
            .Take(8)
            .ToListAsync();

        var model = new YonetimOzetViewModel
        {
            HizmetSayisi = await db.Hizmetler.CountAsync(h => h.Aktif),
            HekimSayisi = await db.VeterinerHekimler.CountAsync(h => h.Aktif),
            HayvanSayisi = await db.EvcilHayvanlar.CountAsync(),
            BekleyenRandevu = await db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor),
            Randevular = new RandevuTabloViewModel
            {
                SahipGoster = true,
                Kayitlar = sonRandevular,
                BosBaslik = "Randevu yok",
                BosMesaj = "Sistemde henüz randevu kaydı yok."
            }
        };

        return View(model);
    }

    public async Task<IActionResult> Randevular(RandevuDurumu? durum = null)
    {
        ViewData["Title"] = "Tüm randevular";
        ViewData["Lead"] = "Onay, red ve muayene notu yönetici olarak da işlenir.";
        ViewData["SeciliDurum"] = durum;

        var sorgu = db.Randevular
            .AsNoTracking()
            .Include(r => r.EvcilHayvan).ThenInclude(h => h.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.VeterinerHekim).ThenInclude(h => h.Kullanici)
            .AsQueryable();

        if (durum is not null)
        {
            sorgu = sorgu.Where(r => r.Durum == durum.Value);
        }

        var kayitlar = await sorgu
            .OrderBy(r => r.Durum == RandevuDurumu.Bekliyor ? 0 : 1)
            .ThenBy(r => r.Baslangic)
            .ToListAsync();

        return View(new RandevuTabloViewModel
        {
            SahipGoster = true,
            KararController = "Yonetim",
            Kayitlar = kayitlar,
            BosBaslik = durum is null ? "Randevu yok" : "Bu durumda randevu yok",
            BosMesaj = durum is null ? "Sistemde henüz randevu kaydı yok." : "Başka bir durum seçerek diğer kayıtları görebilirsiniz."
        });
    }

    public async Task<IActionResult> Klinik()
    {
        var klinik = await db.Klinikler.Include(k => k.CalismaSaatleri).FirstOrDefaultAsync();
        if (klinik is null)
        {
            return NotFound();
        }

        ViewData["Title"] = "Klinik";
        ViewData["Lead"] = "Adres ve haftalık çalışma saatleri.";
        return View(Form(klinik));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Klinik(KlinikDuzenleForm form)
    {
        var klinik = await db.Klinikler.Include(k => k.CalismaSaatleri).FirstOrDefaultAsync(k => k.Id == form.Id);
        if (klinik is null)
        {
            return NotFound();
        }

        ViewData["Title"] = "Klinik";
        ViewData["Lead"] = "Adres ve haftalık çalışma saatleri.";
        foreach (var gun in form.Gunler.Where(g => g.Calisiyor && g.Bitis <= g.Baslangic))
        {
            ModelState.AddModelError(string.Empty, $"{gun.GunAdi} için kapanış, açılıştan sonra olmalıdır.");
        }

        if (!ModelState.IsValid)
        {
            return View(form);
        }

        klinik.Ad = form.Ad.Trim();
        klinik.Adres = form.Adres.Trim();
        klinik.Telefon = form.Telefon.Trim();
        klinik.Aciklama = string.IsNullOrWhiteSpace(form.Aciklama) ? null : form.Aciklama.Trim();
        foreach (var gun in form.Gunler)
        {
            var kayit = klinik.CalismaSaatleri.FirstOrDefault(s => s.Gun == gun.Gun);
            if (kayit is null)
            {
                kayit = new KlinikCalismaSaati { Gun = gun.Gun };
                klinik.CalismaSaatleri.Add(kayit);
            }

            kayit.Kapali = !gun.Calisiyor;
            kayit.Acilis = gun.Calisiyor ? gun.Baslangic : default;
            kayit.Kapanis = gun.Calisiyor ? gun.Bitis : default;
        }

        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Klinik bilgisi güncellendi.";
        return RedirectToAction(nameof(Klinik));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Onayla(int id) => Karar(randevular.OnaylaAsync(new KararVeren(true, null), id));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Reddet(int id, string? metin) =>
        Karar(randevular.ReddetAsync(new KararVeren(true, null), id, metin ?? string.Empty));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Tamamla(int id, string? metin) =>
        Karar(randevular.TamamlaAsync(new KararVeren(true, null), id, metin ?? string.Empty));

    private async Task<IActionResult> Karar(Task<RandevuIslemSonucu> islem)
    {
        var sonuc = await islem;
        if (sonuc.KayitYok)
        {
            return NotFound();
        }

        TempData[sonuc.Basarili ? "Mesaj" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Randevular));
    }

    private static KlinikDuzenleForm Form(Klinik klinik)
    {
        var gunler = Enum.GetValues<DayOfWeek>().OrderBy(TarihMetin.HaftaSirasi).Select(gun =>
        {
            var kayit = klinik.CalismaSaatleri.FirstOrDefault(s => s.Gun == gun);
            var kapali = kayit is null || kayit.Kapali;
            return new GunSaatSatiri
            {
                Gun = gun,
                Calisiyor = !kapali,
                Baslangic = kapali ? new TimeOnly(9, 0) : kayit!.Acilis,
                Bitis = kapali ? (gun == DayOfWeek.Saturday ? new TimeOnly(14, 0) : new TimeOnly(18, 0)) : kayit!.Kapanis
            };
        }).ToList();

        return new KlinikDuzenleForm
        {
            Id = klinik.Id,
            Ad = klinik.Ad,
            Adres = klinik.Adres,
            Telefon = klinik.Telefon,
            Aciklama = klinik.Aciklama,
            Gunler = gunler
        };
    }
}
