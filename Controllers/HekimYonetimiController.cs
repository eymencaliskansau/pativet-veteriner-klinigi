using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Admin)]
public class HekimYonetimiController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> users) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Hekimler";
        ViewData["Lead"] = "Uzmanlık, verdiği hizmet ve müsaitlik bu kayıttan gelir.";
        var hekimler = await db.VeterinerHekimler.AsNoTracking()
            .Include(h => h.Kullanici)
            .Include(h => h.Uzmanliklar)
            .Include(h => h.Hizmetler)
            .OrderBy(h => h.Kullanici.Ad)
            .ToListAsync();

        var satirlar = hekimler.Select(h => new HekimListeSatiri
        {
            Id = h.Id,
            Ad = h.GorunenAd,
            Email = h.Kullanici.Email ?? string.Empty,
            Aktif = h.Aktif,
            Uzmanlik = string.Join(", ", h.Uzmanliklar.Select(u => u.Ad).OrderBy(a => a)),
            Hizmetler = string.Join(", ", h.Hizmetler.OrderBy(x => x.Sira).Select(x => x.Ad))
        }).ToList();

        return View(satirlar);
    }

    public async Task<IActionResult> Olustur()
    {
        ViewData["Title"] = "Hekim ekle";
        ViewData["Lead"] = "Hesap veteriner rolüyle açılır.";
        return View("Form", await Sayfa(new HekimForm { Gunler = BosHafta() }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(HekimForm form)
    {
        ViewData["Title"] = "Hekim ekle";
        ViewData["Lead"] = "Hesap veteriner rolüyle açılır.";
        var klinik = await db.Klinikler.FirstOrDefaultAsync();
        if (klinik is null)
        {
            ModelState.AddModelError(string.Empty, "Önce bir klinik kaydı gerekli.");
        }

        if (!ModelState.IsValid || klinik is null)
        {
            return View("Form", await Sayfa(form));
        }

        var mevcut = await users.FindByEmailAsync(form.Email.Trim());
        if (mevcut is not null && await db.VeterinerHekimler.AnyAsync(h => h.KullaniciId == mevcut.Id))
        {
            ModelState.AddModelError(nameof(form.Email), "Bu e-posta zaten bir hekime bağlı.");
            return View("Form", await Sayfa(form));
        }

        ApplicationUser kullanici;
        if (mevcut is null)
        {
            kullanici = new ApplicationUser
            {
                UserName = form.Email.Trim(),
                Email = form.Email.Trim(),
                EmailConfirmed = true,
                Ad = form.Ad.Trim(),
                Soyad = form.Soyad.Trim()
            };
            var sonuc = await users.CreateAsync(kullanici, form.Sifre!);
            if (!sonuc.Succeeded)
            {
                foreach (var hata in sonuc.Errors)
                {
                    ModelState.AddModelError(nameof(form.Sifre), hata.Description);
                }

                return View("Form", await Sayfa(form));
            }
        }
        else
        {
            kullanici = mevcut;
            kullanici.Ad = form.Ad.Trim();
            kullanici.Soyad = form.Soyad.Trim();
            await users.UpdateAsync(kullanici);
        }

        if (!await users.IsInRoleAsync(kullanici, Roller.Veteriner))
        {
            await users.AddToRoleAsync(kullanici, Roller.Veteriner);
        }

        var hekim = new VeterinerHekim
        {
            KullaniciId = kullanici.Id,
            KlinikId = klinik.Id,
            Unvan = form.Unvan.Trim(),
            Aktif = form.Aktif
        };
        db.VeterinerHekimler.Add(hekim);
        await BaglantilariUygula(hekim, form);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Hekim kaydedildi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var hekim = await Detay(id);
        if (hekim is null)
        {
            return NotFound();
        }

        ViewData["Title"] = "Hekimi düzenle";
        ViewData["Lead"] = hekim.GorunenAd;
        return View("Form", await Sayfa(Form(hekim)));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, HekimForm form)
    {
        var hekim = await Detay(id);
        if (hekim is null)
        {
            return NotFound();
        }

        ViewData["Title"] = "Hekimi düzenle";
        ViewData["Lead"] = hekim.GorunenAd;
        form.Id = id;
        form.Email = hekim.Kullanici.Email ?? form.Email;
        if (!ModelState.IsValid)
        {
            return View("Form", await Sayfa(form));
        }

        hekim.Kullanici.Ad = form.Ad.Trim();
        hekim.Kullanici.Soyad = form.Soyad.Trim();
        hekim.Unvan = form.Unvan.Trim();
        hekim.Aktif = form.Aktif;
        await BaglantilariUygula(hekim, form);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Hekim güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var hekim = await db.VeterinerHekimler.FirstOrDefaultAsync(h => h.Id == id);
        if (hekim is null)
        {
            return NotFound();
        }

        if (await db.Randevular.AnyAsync(r => r.VeterinerHekimId == id))
        {
            hekim.Aktif = false;
            await db.SaveChangesAsync();
            TempData["Mesaj"] = "Randevusu olduğu için hekim silinmedi, pasife alındı.";
            return RedirectToAction(nameof(Index));
        }

        db.VeterinerHekimler.Remove(hekim);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Hekim kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task BaglantilariUygula(VeterinerHekim hekim, HekimForm form)
    {
        var hizmetler = await db.Hizmetler.Where(h => form.HizmetIdleri.Contains(h.Id)).ToListAsync();
        hekim.Hizmetler.Clear();
        foreach (var hizmet in hizmetler)
        {
            hekim.Hizmetler.Add(hizmet);
        }

        var uzmanliklar = await db.UzmanlikAlanlari.Where(u => form.UzmanlikIdleri.Contains(u.Id)).ToListAsync();
        if (!string.IsNullOrWhiteSpace(form.YeniUzmanlik))
        {
            var ad = form.YeniUzmanlik.Trim();
            var alan = await db.UzmanlikAlanlari.FirstOrDefaultAsync(u => u.Ad == ad);
            if (alan is null)
            {
                alan = new UzmanlikAlani { Ad = ad };
                db.UzmanlikAlanlari.Add(alan);
            }

            if (uzmanliklar.All(u => u.Ad != ad))
            {
                uzmanliklar.Add(alan);
            }
        }

        hekim.Uzmanliklar.Clear();
        foreach (var alan in uzmanliklar)
        {
            hekim.Uzmanliklar.Add(alan);
        }

        hekim.Musaitlikler.Clear();
        foreach (var gun in form.Gunler.Where(g => g.Calisiyor && g.Bitis > g.Baslangic))
        {
            hekim.Musaitlikler.Add(new HekimMusaitlik
            {
                Gun = gun.Gun,
                Baslangic = gun.Baslangic,
                Bitis = gun.Bitis
            });
        }
    }

    private Task<VeterinerHekim?> Detay(int id) => db.VeterinerHekimler
        .Include(h => h.Kullanici)
        .Include(h => h.Hizmetler)
        .Include(h => h.Uzmanliklar)
        .Include(h => h.Musaitlikler)
        .FirstOrDefaultAsync(h => h.Id == id);

    private async Task<HekimFormSayfa> Sayfa(HekimForm form)
    {
        var hizmetler = await db.Hizmetler.AsNoTracking().Where(h => h.Aktif).OrderBy(h => h.Sira)
            .Select(h => new HizmetSecenegi { Id = h.Id, Etiket = h.Ad }).ToListAsync();
        var uzmanliklar = await db.UzmanlikAlanlari.AsNoTracking().OrderBy(u => u.Ad)
            .Select(u => new HayvanSecenegi { Id = u.Id, Etiket = u.Ad }).ToListAsync();
        if (form.Gunler.Count == 0)
        {
            form.Gunler = BosHafta();
        }

        return new HekimFormSayfa { Form = form, Hizmetler = hizmetler, Uzmanliklar = uzmanliklar };
    }

    private static HekimForm Form(VeterinerHekim hekim)
    {
        var gunler = BosHafta();
        foreach (var gun in gunler)
        {
            var kayit = hekim.Musaitlikler.FirstOrDefault(m => m.Gun == gun.Gun);
            gun.Calisiyor = kayit is not null;
            if (kayit is not null)
            {
                gun.Baslangic = kayit.Baslangic;
                gun.Bitis = kayit.Bitis;
            }
        }

        return new HekimForm
        {
            Id = hekim.Id,
            Email = hekim.Kullanici.Email ?? string.Empty,
            Ad = hekim.Kullanici.Ad,
            Soyad = hekim.Kullanici.Soyad,
            Unvan = hekim.Unvan,
            Aktif = hekim.Aktif,
            HizmetIdleri = hekim.Hizmetler.Select(h => h.Id).ToList(),
            UzmanlikIdleri = hekim.Uzmanliklar.Select(u => u.Id).ToList(),
            Gunler = gunler
        };
    }

    private static List<GunSaatSatiri> BosHafta() =>
        Enum.GetValues<DayOfWeek>()
            .OrderBy(TarihMetin.HaftaSirasi)
            .Select(gun => new GunSaatSatiri
            {
                Gun = gun,
                Calisiyor = gun is not DayOfWeek.Sunday,
                Baslangic = new TimeOnly(9, 0),
                Bitis = gun == DayOfWeek.Saturday ? new TimeOnly(14, 0) : new TimeOnly(18, 0)
            })
            .ToList();
}
