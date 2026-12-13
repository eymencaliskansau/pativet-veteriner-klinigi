using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Uye)]
public class RandevularController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> users,
    RandevuServisi randevular) : Controller
{
    public async Task<IActionResult> Index()
    {
        var userId = KullaniciId();
        var kayitlar = await db.Randevular
            .AsNoTracking()
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.VeterinerHekim).ThenInclude(h => h.Kullanici)
            .Where(r => r.EvcilHayvan.SahipId == userId)
            .OrderByDescending(r => r.Baslangic)
            .ToListAsync();

        return View(new RandevuTabloViewModel
        {
            IptalGoster = true,
            Kayitlar = kayitlar,
            BosBaslik = "Henüz randevunuz yok",
            BosMesaj = "Hayvan, hizmet ve tarih seçerek uygun hekim saatlerinden randevu alabilirsiniz."
        });
    }

    public async Task<IActionResult> Olustur(int? evcilHayvanId, int? hizmetId, DateOnly? tarih)
    {
        var sayfa = await Sayfa(evcilHayvanId, hizmetId, tarih);
        if (sayfa.Hayvanlar.Count == 0)
        {
            return View(sayfa);
        }

        if (evcilHayvanId is null && hizmetId is null && tarih is null)
        {
            return View(sayfa);
        }

        sayfa.Arandi = true;
        if (evcilHayvanId is null || hizmetId is null || tarih is null)
        {
            sayfa.Uyari = "Hayvan, hizmet ve tarih birlikte seçilmelidir.";
            return View(sayfa);
        }

        if (sayfa.Hayvanlar.All(h => h.Id != evcilHayvanId))
        {
            return NotFound();
        }

        var uygunluk = await randevular.UygunSaatlerAsync(hizmetId.Value, tarih.Value, evcilHayvanId);
        sayfa.Uyari = uygunluk.Engel;
        sayfa.Gruplar = uygunluk.Gruplar;
        return View(sayfa);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(int evcilHayvanId, int hizmetId, string? secim)
    {
        if (!SecimCoz(secim, out var hekimId, out var baslangic))
        {
            TempData["Hata"] = "Bir saat seçin.";
            return RedirectToAction(nameof(Olustur), new { evcilHayvanId, hizmetId, tarih = "" });
        }

        var sonuc = await randevular.OlusturAsync(KullaniciId(), new RandevuTalebi
        {
            EvcilHayvanId = evcilHayvanId,
            HizmetId = hizmetId,
            VeterinerHekimId = hekimId,
            Baslangic = baslangic
        });

        if (sonuc.KayitYok)
        {
            return NotFound();
        }

        if (!sonuc.Basarili)
        {
            TempData["Hata"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Olustur), new
            {
                evcilHayvanId,
                hizmetId,
                tarih = DateOnly.FromDateTime(baslangic).ToString("yyyy-MM-dd")
            });
        }

        TempData["Mesaj"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await randevular.IptalAsync(KullaniciId(), id);
        if (sonuc.KayitYok)
        {
            return NotFound();
        }

        TempData[sonuc.Basarili ? "Mesaj" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    private async Task<RandevuOlusturSayfa> Sayfa(int? evcilHayvanId, int? hizmetId, DateOnly? tarih)
    {
        var hayvanlar = await db.EvcilHayvanlar.AsNoTracking()
            .Where(h => h.SahipId == KullaniciId())
            .OrderBy(h => h.Ad)
            .Select(h => new HayvanSecenegi { Id = h.Id, Etiket = h.Ad + " · " + h.Tur })
            .ToListAsync();

        var hizmetKayitlari = await db.Hizmetler.AsNoTracking()
            .Where(h => h.Aktif)
            .OrderBy(h => h.Sira)
            .Select(h => new { h.Id, h.Ad, h.SureDakika, h.Ucret })
            .ToListAsync();
        var hizmetler = hizmetKayitlari
            .Select(h => new HizmetSecenegi
            {
                Id = h.Id,
                Etiket = $"{h.Ad} · {h.SureDakika} dk · {h.Ucret:C}"
            })
            .ToList();

        return new RandevuOlusturSayfa
        {
            EvcilHayvanId = evcilHayvanId,
            HizmetId = hizmetId,
            Tarih = tarih,
            Hayvanlar = hayvanlar,
            Hizmetler = hizmetler
        };
    }

    private string KullaniciId() => users.GetUserId(User) ?? string.Empty;

    private static bool SecimCoz(string? secim, out int hekimId, out DateTime baslangic)
    {
        hekimId = 0;
        baslangic = default;
        if (string.IsNullOrWhiteSpace(secim))
        {
            return false;
        }

        var parca = secim.Split('|', 2);
        return parca.Length == 2
            && int.TryParse(parca[0], out hekimId)
            && DateTime.TryParseExact(parca[1], "yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out baslangic);
    }
}
