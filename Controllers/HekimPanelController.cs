using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Veteriner)]
public class HekimPanelController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> users,
    RandevuServisi randevular) : Controller
{
    public async Task<IActionResult> Index(RandevuDurumu? durum = null)
    {
        var hekim = await Hekim();
        if (hekim is null)
        {
            return View(new HekimPanelViewModel
            {
                Randevular = new RandevuTabloViewModel
                {
                    BosBaslik = "Hekim profili yok",
                    BosMesaj = "Bu hesaba bağlı bir veteriner kaydı bulunamadı."
                }
            });
        }

        var tumu = await db.Randevular
            .AsNoTracking()
            .Include(r => r.EvcilHayvan).ThenInclude(h => h.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.VeterinerHekim).ThenInclude(h => h.Kullanici)
            .Where(r => r.VeterinerHekimId == hekim.Id)
            .OrderBy(r => r.Durum == RandevuDurumu.Bekliyor ? 0 : 1)
            .ThenBy(r => r.Baslangic)
            .ToListAsync();

        var suzulen = durum is null
            ? tumu
            : tumu.Where(r => r.Durum == durum.Value).ToList();

        return View(new HekimPanelViewModel
        {
            Hekim = hekim,
            SeciliDurum = durum,
            BekleyenSayisi = tumu.Count(r => r.Durum == RandevuDurumu.Bekliyor),
            OnayliSayisi = tumu.Count(r => r.Durum == RandevuDurumu.Onaylandi),
            TamamlananSayisi = tumu.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
            Randevular = new RandevuTabloViewModel
            {
                SahipGoster = true,
                HastaKartLink = true,
                KararController = "HekimPanel",
                Kayitlar = suzulen,
                BosBaslik = durum is null ? "Size atanmış randevu yok" : "Bu durumda randevu yok",
                BosMesaj = durum is null
                    ? "Onay bekleyen kayıtlar oluşunca bu listede görünecek."
                    : "Filtreyi temizleyerek tüm randevularınızı görebilirsiniz."
            }
        });
    }

    public async Task<IActionResult> Hasta(int id)
    {
        var hekim = await Hekim();
        if (hekim is null)
        {
            return NotFound();
        }

        var hayvan = await HekimHastasi(hekim.Id, id);
        if (hayvan is null)
        {
            return NotFound();
        }

        ViewData["Title"] = $"{hayvan.Ad} · Hasta kartı";
        ViewData["Lead"] = $"{hayvan.Tur} · {hayvan.Irk} · Sahibi: {(string.IsNullOrWhiteSpace(hayvan.Sahip?.AdSoyad) ? hayvan.Sahip?.Email : hayvan.Sahip?.AdSoyad)}";
        return View(new HekimHastaViewModel
        {
            Hayvan = hayvan,
            Asi = new AsiForm { EvcilHayvanId = hayvan.Id }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiEkle(AsiForm asi)
    {
        var hekim = await Hekim();
        if (hekim is null)
        {
            return NotFound();
        }

        var hayvan = await HekimHastasi(hekim.Id, asi.EvcilHayvanId);
        if (hayvan is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            ViewData["Title"] = $"{hayvan.Ad} · Hasta kartı";
            ViewData["Lead"] = $"{hayvan.Tur} · {hayvan.Irk}";
            return View(nameof(Hasta), new HekimHastaViewModel { Hayvan = hayvan, Asi = asi });
        }

        db.AsiKayitlari.Add(new AsiKaydi
        {
            EvcilHayvanId = hayvan.Id,
            AsiAdi = asi.AsiAdi.Trim(),
            UygulamaTarihi = asi.UygulamaTarihi,
            SonrakiDozTarihi = asi.SonrakiDozTarihi,
            Not = string.IsNullOrWhiteSpace(asi.Not) ? null : asi.Not.Trim()
        });
        await db.SaveChangesAsync();

        TempData["Mesaj"] = $"{hayvan.Ad} için aşı kaydı eklendi.";
        return RedirectToAction(nameof(Hasta), new { id = hayvan.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id)
    {
        var veren = await Veren();
        if (veren is null)
        {
            return NotFound();
        }

        return Bitir(await randevular.OnaylaAsync(veren, id));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id, string? metin)
    {
        var veren = await Veren();
        if (veren is null)
        {
            return NotFound();
        }

        return Bitir(await randevular.ReddetAsync(veren, id, metin ?? string.Empty));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Tamamla(int id, string? metin)
    {
        var veren = await Veren();
        if (veren is null)
        {
            return NotFound();
        }

        return Bitir(await randevular.TamamlaAsync(veren, id, metin ?? string.Empty));
    }

    private IActionResult Bitir(RandevuIslemSonucu sonuc)
    {
        if (sonuc.KayitYok)
        {
            return NotFound();
        }

        TempData[sonuc.Basarili ? "Mesaj" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    private async Task<KararVeren?> Veren()
    {
        var hekim = await Hekim();
        return hekim is null ? null : new KararVeren(false, hekim.Id);
    }

    private Task<VeterinerHekim?> Hekim()
    {
        var userId = users.GetUserId(User);
        return db.VeterinerHekimler
            .Include(h => h.Kullanici)
            .Include(h => h.Uzmanliklar)
            .FirstOrDefaultAsync(h => h.KullaniciId == userId);
    }

    private async Task<EvcilHayvan?> HekimHastasi(int hekimId, int hayvanId)
    {
        var hayvan = await db.EvcilHayvanlar
            .AsNoTracking()
            .Include(h => h.Sahip)
            .Include(h => h.AsiKayitlari)
            .Include(h => h.Randevular).ThenInclude(r => r.Hizmet)
            .Include(h => h.Randevular).ThenInclude(r => r.VeterinerHekim).ThenInclude(v => v.Kullanici)
            .FirstOrDefaultAsync(h => h.Id == hayvanId && h.Randevular.Any(r => r.VeterinerHekimId == hekimId));

        if (hayvan is not null)
        {
            hayvan.AsiKayitlari = hayvan.AsiKayitlari.OrderByDescending(a => a.UygulamaTarihi).ToList();
            hayvan.Randevular = hayvan.Randevular.OrderByDescending(r => r.Baslangic).ToList();
        }

        return hayvan;
    }
}
