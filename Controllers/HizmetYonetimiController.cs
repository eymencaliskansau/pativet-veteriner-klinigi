using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Admin)]
public class HizmetYonetimiController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Hizmetler";
        ViewData["Lead"] = "Süre ve ücret, yeni randevuya kaydedilir.";
        var hizmetler = await db.Hizmetler.AsNoTracking().OrderBy(h => h.Sira).ThenBy(h => h.Ad).ToListAsync();
        return View(hizmetler);
    }

    public IActionResult Olustur()
    {
        ViewData["Title"] = "Hizmet ekle";
        ViewData["Lead"] = "Muayene, aşı, bakım ve benzeri hizmetler buradan tanımlanır.";
        return View("Form", new HizmetForm());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(HizmetForm form)
    {
        ViewData["Title"] = "Hizmet ekle";
        ViewData["Lead"] = "Muayene, aşı, bakım ve benzeri hizmetler buradan tanımlanır.";
        var klinikId = await KlinikId();
        if (klinikId is null)
        {
            ModelState.AddModelError(string.Empty, "Önce bir klinik kaydı gerekli.");
        }

        if (!ModelState.IsValid || klinikId is null)
        {
            return View("Form", form);
        }

        db.Hizmetler.Add(new Hizmet
        {
            KlinikId = klinikId.Value,
            Ad = form.Ad.Trim(),
            Aciklama = Bos(form.Aciklama),
            SureDakika = form.SureDakika,
            Ucret = form.Ucret,
            Sira = form.Sira,
            Aktif = form.Aktif
        });
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Hizmet kaydedildi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet is null)
        {
            return NotFound();
        }

        ViewData["Title"] = "Hizmeti düzenle";
        ViewData["Lead"] = hizmet.Ad;
        return View("Form", Form(hizmet));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, HizmetForm form)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet is null)
        {
            return NotFound();
        }

        ViewData["Title"] = "Hizmeti düzenle";
        ViewData["Lead"] = hizmet.Ad;
        if (!ModelState.IsValid)
        {
            return View("Form", form);
        }

        hizmet.Ad = form.Ad.Trim();
        hizmet.Aciklama = Bos(form.Aciklama);
        hizmet.SureDakika = form.SureDakika;
        hizmet.Ucret = form.Ucret;
        hizmet.Sira = form.Sira;
        hizmet.Aktif = form.Aktif;
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet is null)
        {
            return NotFound();
        }

        if (await db.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            hizmet.Aktif = false;
            await db.SaveChangesAsync();
            TempData["Mesaj"] = "Bu hizmete bağlı randevu olduğu için kayıt silinmedi, pasife alındı.";
            return RedirectToAction(nameof(Index));
        }

        db.Hizmetler.Remove(hizmet);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<int?> KlinikId() => await db.Klinikler.Select(k => (int?)k.Id).FirstOrDefaultAsync();

    private static HizmetForm Form(Hizmet hizmet) => new()
    {
        Id = hizmet.Id,
        Ad = hizmet.Ad,
        Aciklama = hizmet.Aciklama,
        SureDakika = hizmet.SureDakika,
        Ucret = hizmet.Ucret,
        Sira = hizmet.Sira,
        Aktif = hizmet.Aktif
    };

    private static string? Bos(string? deger) => string.IsNullOrWhiteSpace(deger) ? null : deger.Trim();
}
