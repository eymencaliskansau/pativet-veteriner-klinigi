using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.Dtos;

namespace VetKlinik.Services;

public class KlinikSorgulari(ApplicationDbContext db)
{
    public async Task<IReadOnlyList<HizmetDto>> HizmetleriListeleAsync()
    {
        return await db.Hizmetler.AsNoTracking()
            .Where(h => h.Aktif)
            .OrderBy(h => h.Sira)
            .ThenBy(h => h.Ad)
            .Select(h => new HizmetDto(h.Id, h.Ad, h.SureDakika, h.Ucret))
            .ToListAsync();
    }

    public async Task<IReadOnlyList<HayvanOzetDto>> KullanicininHayvanlariAsync(string sahipId)
    {
        return await db.EvcilHayvanlar.AsNoTracking()
            .Where(h => h.SahipId == sahipId)
            .OrderBy(h => h.Ad)
            .Select(h => new HayvanOzetDto(h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Kilo))
            .ToListAsync();
    }

    public async Task<IReadOnlyList<HekimDto>> HekimleriListeleAsync()
    {
        var hekimler = await db.VeterinerHekimler.AsNoTracking()
            .Include(h => h.Kullanici)
            .Include(h => h.Uzmanliklar)
            .Include(h => h.Hizmetler)
            .Where(h => h.Aktif)
            .OrderBy(h => h.Kullanici.Ad)
            .ToListAsync();

        return hekimler.Select(h => new HekimDto(
            h.Id,
            h.GorunenAd,
            h.Unvan,
            h.Uzmanliklar.Select(u => u.Ad).OrderBy(a => a).ToList(),
            h.Hizmetler.OrderBy(x => x.Sira).Select(x => x.Ad).ToList())).ToList();
    }

    public async Task<AsiTakvimCevabi?> AsiTakvimiAsync(string kullaniciId, bool yonetici, bool veteriner, int? hayvanId, string? hayvanAdi)
    {
        var sorgu = db.EvcilHayvanlar.AsNoTracking().AsQueryable();
        if (hayvanId is not null)
        {
            sorgu = sorgu.Where(h => h.Id == hayvanId);
        }
        else if (string.IsNullOrWhiteSpace(hayvanAdi))
        {
            return null;
        }

        if (!yonetici)
        {
            var hekimId = veteriner
                ? await db.VeterinerHekimler.Where(h => h.KullaniciId == kullaniciId).Select(h => (int?)h.Id).FirstOrDefaultAsync()
                : null;
            sorgu = hekimId is null
                ? sorgu.Where(h => h.SahipId == kullaniciId)
                : sorgu.Where(h => h.SahipId == kullaniciId || h.Randevular.Any(r => r.VeterinerHekimId == hekimId));
        }

        var adaylar = await sorgu
            .Select(h => new
            {
                h.Id,
                h.Ad,
                Asilar = h.AsiKayitlari
                    .OrderByDescending(a => a.UygulamaTarihi)
                    .Select(a => new { a.Id, a.AsiAdi, a.UygulamaTarihi, a.SonrakiDozTarihi, a.Not })
                    .ToList()
            })
            .ToListAsync();

        var tr = CultureInfo.GetCultureInfo("tr-TR");
        var aranan = hayvanAdi?.Trim();
        var hayvan = hayvanId is not null
            ? adaylar.FirstOrDefault()
            : adaylar.FirstOrDefault(h => string.Compare(h.Ad.Trim(), aranan, tr, CompareOptions.IgnoreCase) == 0);

        if (hayvan is null)
        {
            return null;
        }

        var sinir = DateOnly.FromDateTime(DateTime.Today).AddDays(30);
        var kayitlar = hayvan.Asilar.Select(a => new AsiDto(
            a.Id,
            a.AsiAdi,
            a.UygulamaTarihi,
            a.SonrakiDozTarihi,
            a.Not,
            a.SonrakiDozTarihi is not null && a.SonrakiDozTarihi <= sinir)).ToList();

        return new AsiTakvimCevabi(hayvan.Id, hayvan.Ad, kayitlar);
    }

    public async Task<IReadOnlyList<HizmetRaporDto>> HizmetRaporuAsync()
    {
        var kayitlar = await db.Randevular.AsNoTracking()
            .Where(r => r.Durum != RandevuDurumu.Iptal && r.Durum != RandevuDurumu.Reddedildi)
            .Select(r => new { r.HizmetId, Hizmet = r.Hizmet.Ad, r.Ucret })
            .ToListAsync();

        return kayitlar
            .GroupBy(r => new { r.HizmetId, r.Hizmet })
            .Select(g => new HizmetRaporDto(g.Key.HizmetId, g.Key.Hizmet, g.Count(), g.Sum(r => r.Ucret)))
            .OrderByDescending(g => g.Ciro)
            .ToList();
    }

    public async Task<RandevuOzetDto?> RandevuOzetAsync(string sahipId, int id)
    {
        return await db.Randevular.AsNoTracking()
            .Where(r => r.Id == id && r.EvcilHayvan.SahipId == sahipId)
            .Select(r => new RandevuOzetDto(
                r.Id,
                r.EvcilHayvan.Ad,
                r.Hizmet.Ad,
                r.VeterinerHekim.Unvan + " " + r.VeterinerHekim.Kullanici.Ad + " " + r.VeterinerHekim.Kullanici.Soyad,
                r.Baslangic,
                r.Bitis,
                r.Ucret,
                r.Durum == RandevuDurumu.Bekliyor ? "Bekliyor"
                    : r.Durum == RandevuDurumu.Onaylandi ? "Onaylandı"
                    : r.Durum == RandevuDurumu.Reddedildi ? "Reddedildi"
                    : r.Durum == RandevuDurumu.Tamamlandi ? "Tamamlandı"
                    : "İptal"))
            .FirstOrDefaultAsync();
    }
}
