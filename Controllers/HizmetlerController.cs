using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;

namespace VetKlinik.Controllers;

public class HizmetlerController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var hizmetler = await db.Hizmetler
            .AsNoTracking()
            .Include(h => h.Klinik)
            .Where(h => h.Aktif)
            .OrderBy(h => h.Sira)
            .ToListAsync();

        return View(hizmetler);
    }
}
