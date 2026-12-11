using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Controllers;

public class HomeController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var klinik = await db.Klinikler
            .AsSplitQuery()
            .Include(k => k.CalismaSaatleri)
            .Include(k => k.Hizmetler)
            .Include(k => k.Hekimler)
            .FirstOrDefaultAsync(k => k.Aktif);

        var bugun = DateTime.Now.DayOfWeek;
        var bugununSaati = klinik?.CalismaSaatleri.FirstOrDefault(s => s.Gun == bugun);
        var simdi = TimeOnly.FromDateTime(DateTime.Now);
        var acik = bugununSaati is not null
            && !bugununSaati.Kapali
            && simdi >= bugununSaati.Acilis
            && simdi < bugununSaati.Kapanis;

        var model = new HomeIndexViewModel
        {
            Klinik = klinik,
            Hizmetler = klinik?.Hizmetler.Where(h => h.Aktif).OrderBy(h => h.Sira).ToList() ?? [],
            SimdiAcik = acik,
            HekimSayisi = klinik?.Hekimler.Count(h => h.Aktif) ?? 0,
            BugununSaati = bugununSaati
        };

        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
