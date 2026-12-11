using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

public class KlinikController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var klinik = await db.Klinikler
            .AsNoTracking()
            .AsSplitQuery()
            .Include(k => k.CalismaSaatleri)
            .Include(k => k.Hekimler).ThenInclude(h => h.Kullanici)
            .Include(k => k.Hekimler).ThenInclude(h => h.Uzmanliklar)
            .Include(k => k.Hekimler).ThenInclude(h => h.Musaitlikler)
            .FirstOrDefaultAsync(k => k.Aktif);

        if (klinik is not null)
        {
            klinik.CalismaSaatleri = klinik.CalismaSaatleri
                .OrderBy(s => TarihMetin.HaftaSirasi(s.Gun))
                .ToList();

            foreach (var hekim in klinik.Hekimler)
            {
                hekim.Musaitlikler = hekim.Musaitlikler.OrderBy(m => TarihMetin.HaftaSirasi(m.Gun)).ToList();
            }
        }

        return View(klinik);
    }
}
