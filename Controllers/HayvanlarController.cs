using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Uye)]
public class HayvanlarController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> users,
    IWebHostEnvironment env) : Controller
{
    private static readonly string[] IzinliUzantilar = [".jpg", ".jpeg", ".png", ".webp"];
    private const long MaksimumDosyaBayt = 2 * 1024 * 1024;
    public async Task<IActionResult> Index()
    {
        var hayvanlar = await db.EvcilHayvanlar
            .AsNoTracking()
            .Include(h => h.AsiKayitlari)
            .Where(h => h.SahipId == KullaniciId)
            .OrderBy(h => h.Ad)
            .ToListAsync();

        foreach (var hayvan in hayvanlar)
        {
            hayvan.AsiKayitlari = hayvan.AsiKayitlari
                .OrderByDescending(a => a.UygulamaTarihi)
                .ToList();
        }

        return View(hayvanlar);
    }

    public IActionResult Olustur()
    {
        ViewData["Title"] = "Hayvan ekle";
        ViewData["Lead"] = "Kayıt yalnızca sizin hesabınıza bağlanır.";
        return View(new EvcilHayvanForm());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(EvcilHayvanForm form)
    {
        ViewData["Title"] = "Hayvan ekle";
        ViewData["Lead"] = "Kayıt yalnızca sizin hesabınıza bağlanır.";
        FotografiDogrula(form.Fotograf);
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var hayvan = new EvcilHayvan { SahipId = KullaniciId };
        form.Uygula(hayvan);
        if (form.Fotograf is not null)
        {
            hayvan.FotografYolu = await FotografKaydetAsync(form.Fotograf);
        }

        db.EvcilHayvanlar.Add(hayvan);
        await db.SaveChangesAsync();

        TempData["Mesaj"] = $"{hayvan.Ad} kaydedildi.";
        return RedirectToAction(nameof(Detay), new { id = hayvan.Id });
    }

    public async Task<IActionResult> Detay(int id)
    {
        var hayvan = await SahibinHayvani(id, asiDahil: true);
        if (hayvan is null)
        {
            return NotFound();
        }

        ViewData["Title"] = hayvan.Ad;
        ViewData["Lead"] = $"{hayvan.Tur} · {hayvan.Irk}";
        return View(new HayvanDetayViewModel
        {
            Hayvan = hayvan,
            Asi = new AsiForm { EvcilHayvanId = hayvan.Id }
        });
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var hayvan = await SahibinHayvani(id, asiDahil: false);
        if (hayvan is null)
        {
            return NotFound();
        }

        ViewData["Title"] = "Hayvanı düzenle";
        ViewData["Lead"] = hayvan.Ad;
        return View(EvcilHayvanForm.From(hayvan));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, EvcilHayvanForm form)
    {
        var hayvan = await SahibinHayvani(id, asiDahil: false);
        if (hayvan is null)
        {
            return NotFound();
        }

        ViewData["Title"] = "Hayvanı düzenle";
        ViewData["Lead"] = hayvan.Ad;
        form.MevcutFotografYolu = hayvan.FotografYolu;
        FotografiDogrula(form.Fotograf);
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        form.Uygula(hayvan);
        if (form.Fotograf is not null)
        {
            EskiFotografiSil(hayvan.FotografYolu);
            hayvan.FotografYolu = await FotografKaydetAsync(form.Fotograf);
        }

        await db.SaveChangesAsync();
        TempData["Mesaj"] = $"{hayvan.Ad} güncellendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var hayvan = await SahibinHayvani(id, asiDahil: false);
        if (hayvan is null)
        {
            return NotFound();
        }

        var randevuVar = await db.Randevular.AnyAsync(r => r.EvcilHayvanId == id);
        if (randevuVar)
        {
            TempData["Hata"] = $"{hayvan.Ad} silinemedi. Bu hayvana bağlı randevu kaydı var.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        var asilar = await db.AsiKayitlari.Where(a => a.EvcilHayvanId == id).ToListAsync();
        db.AsiKayitlari.RemoveRange(asilar);
        EskiFotografiSil(hayvan.FotografYolu);
        db.EvcilHayvanlar.Remove(hayvan);
        await db.SaveChangesAsync();

        TempData["Mesaj"] = $"{hayvan.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiEkle(AsiForm asi)
    {
        var hayvan = await SahibinHayvani(asi.EvcilHayvanId, asiDahil: true);
        if (hayvan is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            ViewData["Title"] = hayvan.Ad;
            ViewData["Lead"] = $"{hayvan.Tur} · {hayvan.Irk}";
            return View(nameof(Detay), new HayvanDetayViewModel { Hayvan = hayvan, Asi = asi });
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

        TempData["Mesaj"] = "Aşı kaydı eklendi.";
        return RedirectToAction(nameof(Detay), new { id = hayvan.Id });
    }

    public async Task<IActionResult> AsiDuzenle(int id, int hayvanId)
    {
        var hayvan = await SahibinHayvani(hayvanId, asiDahil: false);
        if (hayvan is null)
        {
            return NotFound();
        }

        var kayit = await db.AsiKayitlari.FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvanId == hayvan.Id);
        if (kayit is null)
        {
            return NotFound();
        }

        ViewData["Title"] = "Aşı kaydını düzenle";
        ViewData["Lead"] = $"{hayvan.Ad} · {kayit.AsiAdi}";
        return View(new AsiForm
        {
            Id = kayit.Id,
            EvcilHayvanId = hayvan.Id,
            AsiAdi = kayit.AsiAdi,
            UygulamaTarihi = kayit.UygulamaTarihi,
            SonrakiDozTarihi = kayit.SonrakiDozTarihi,
            Not = kayit.Not
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiDuzenle(int id, AsiForm form)
    {
        var hayvan = await SahibinHayvani(form.EvcilHayvanId, asiDahil: false);
        if (hayvan is null)
        {
            return NotFound();
        }

        var kayit = await db.AsiKayitlari.FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvanId == hayvan.Id);
        if (kayit is null)
        {
            return NotFound();
        }

        ViewData["Title"] = "Aşı kaydını düzenle";
        ViewData["Lead"] = $"{hayvan.Ad} · {kayit.AsiAdi}";
        if (!ModelState.IsValid)
        {
            form.Id = id;
            return View(form);
        }

        kayit.AsiAdi = form.AsiAdi.Trim();
        kayit.UygulamaTarihi = form.UygulamaTarihi;
        kayit.SonrakiDozTarihi = form.SonrakiDozTarihi;
        kayit.Not = string.IsNullOrWhiteSpace(form.Not) ? null : form.Not.Trim();
        await db.SaveChangesAsync();

        TempData["Mesaj"] = "Aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Detay), new { id = hayvan.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiSil(int id, int hayvanId)
    {
        var hayvan = await SahibinHayvani(hayvanId, asiDahil: false);
        if (hayvan is null)
        {
            return NotFound();
        }

        var kayit = await db.AsiKayitlari.FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvanId == hayvan.Id);
        if (kayit is null)
        {
            return NotFound();
        }

        db.AsiKayitlari.Remove(kayit);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Detay), new { id = hayvan.Id });
    }

    private string KullaniciId => users.GetUserId(User)!;

    private async Task<EvcilHayvan?> SahibinHayvani(int id, bool asiDahil)
    {
        var sorgu = db.EvcilHayvanlar.Where(h => h.Id == id && h.SahipId == KullaniciId);
        if (!asiDahil)
        {
            return await sorgu.FirstOrDefaultAsync();
        }

        var hayvan = await sorgu
            .Include(h => h.AsiKayitlari)
            .Include(h => h.Randevular).ThenInclude(r => r.Hizmet)
            .Include(h => h.Randevular).ThenInclude(r => r.VeterinerHekim).ThenInclude(v => v.Kullanici)
            .FirstOrDefaultAsync();
        if (hayvan is not null)
        {
            hayvan.AsiKayitlari = hayvan.AsiKayitlari
                .OrderByDescending(a => a.UygulamaTarihi)
                .ToList();
            hayvan.Randevular = hayvan.Randevular
                .OrderByDescending(r => r.Baslangic)
                .ToList();
        }

        return hayvan;
    }

    private void FotografiDogrula(IFormFile? dosya)
    {
        if (dosya is null || dosya.Length == 0)
        {
            return;
        }

        if (dosya.Length > MaksimumDosyaBayt)
        {
            ModelState.AddModelError(nameof(EvcilHayvanForm.Fotograf), "Fotoğraf en fazla 2 MB olabilir.");
            return;
        }

        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!IzinliUzantilar.Contains(uzanti))
        {
            ModelState.AddModelError(nameof(EvcilHayvanForm.Fotograf), "Yalnızca JPG, PNG veya WEBP fotoğraf yükleyebilirsiniz.");
        }
    }

    private async Task<string> FotografKaydetAsync(IFormFile dosya)
    {
        var klasor = Path.Combine(env.WebRootPath, "uploads", "hayvanlar");
        Directory.CreateDirectory(klasor);
        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        var dosyaAdi = $"{Guid.NewGuid():N}{uzanti}";
        var tamYol = Path.Combine(klasor, dosyaAdi);
        await using var akis = System.IO.File.Create(tamYol);
        await dosya.CopyToAsync(akis);
        return $"/uploads/hayvanlar/{dosyaAdi}";
    }

    private void EskiFotografiSil(string? yol)
    {
        if (string.IsNullOrWhiteSpace(yol) || !yol.StartsWith("/uploads/hayvanlar/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var tamYol = Path.Combine(env.WebRootPath, yol.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(tamYol))
        {
            System.IO.File.Delete(tamYol);
        }
    }
}
