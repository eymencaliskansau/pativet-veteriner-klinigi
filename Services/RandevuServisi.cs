using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Services;

public class RandevuServisi(ApplicationDbContext db)
{
    public const int AdimDakika = 15;

    public async Task<UygunlukSonucu> UygunSaatlerAsync(int hizmetId, DateOnly tarih, int? evcilHayvanId = null)
    {
        if (tarih < DateOnly.FromDateTime(DateTime.Today))
        {
            return UygunlukSonucu.Kapali("Geçmiş bir gün seçilemez.");
        }

        var hizmet = await db.Hizmetler.AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hizmetId && h.Aktif);
        if (hizmet is null)
        {
            return UygunlukSonucu.HizmetBulunamadi();
        }

        var klinikSaat = await db.KlinikCalismaSaatleri.AsNoTracking()
            .FirstOrDefaultAsync(s => s.KlinikId == hizmet.KlinikId && s.Gun == tarih.DayOfWeek);
        if (klinikSaat is null || klinikSaat.Kapali)
        {
            return UygunlukSonucu.Kapali("Klinik bu gün kapalı. Başka bir tarih seçin.");
        }

        var hekimler = await db.VeterinerHekimler.AsNoTracking()
            .Include(h => h.Kullanici)
            .Include(h => h.Uzmanliklar)
            .Include(h => h.Musaitlikler)
            .Where(h => h.Aktif && h.KlinikId == hizmet.KlinikId && h.Hizmetler.Any(x => x.Id == hizmetId))
            .OrderBy(h => h.Kullanici.Ad)
            .ToListAsync();

        if (hekimler.Count == 0)
        {
            return UygunlukSonucu.Kapali("Bu hizmeti veren aktif hekim yok.");
        }

        var gunBaslangic = tarih.ToDateTime(TimeOnly.MinValue);
        var gunBitis = gunBaslangic.AddDays(1);
        var mesgul = await db.Randevular.AsNoTracking()
            .Where(r => r.Durum != RandevuDurumu.Iptal && r.Durum != RandevuDurumu.Reddedildi)
            .Where(r => r.Baslangic < gunBitis && r.Bitis > gunBaslangic)
            .Select(r => new Aralık(r.VeterinerHekimId, r.EvcilHayvanId, r.Baslangic, r.Bitis))
            .ToListAsync();

        var simdi = DateTime.Now;
        var sure = TimeSpan.FromMinutes(hizmet.SureDakika);
        var gruplar = new List<UygunHekimGrubu>();

        foreach (var hekim in hekimler)
        {
            var musait = hekim.Musaitlikler.FirstOrDefault(m => m.Gun == tarih.DayOfWeek);
            if (musait is null)
            {
                continue;
            }

            var pencereBas = musait.Baslangic > klinikSaat.Acilis ? musait.Baslangic : klinikSaat.Acilis;
            var pencereBit = musait.Bitis < klinikSaat.Kapanis ? musait.Bitis : klinikSaat.Kapanis;
            if (pencereBit <= pencereBas)
            {
                continue;
            }

            var saatler = new List<UygunSaat>();
            for (var saat = pencereBas; saat.Add(sure) <= pencereBit; saat = saat.AddMinutes(AdimDakika))
            {
                var baslangic = tarih.ToDateTime(saat);
                var bitis = baslangic.Add(sure);
                if (baslangic <= simdi)
                {
                    continue;
                }

                var hekimDolu = mesgul.Any(a => a.HekimId == hekim.Id && a.Cakisiyor(baslangic, bitis));
                var hayvanDolu = evcilHayvanId is not null && mesgul.Any(a => a.HayvanId == evcilHayvanId && a.Cakisiyor(baslangic, bitis));
                if (hekimDolu || hayvanDolu)
                {
                    continue;
                }

                saatler.Add(new UygunSaat { Baslangic = baslangic, Bitis = bitis });
            }

            if (saatler.Count == 0)
            {
                continue;
            }

            gruplar.Add(new UygunHekimGrubu
            {
                HekimId = hekim.Id,
                HekimAdi = hekim.GorunenAd,
                Uzmanlik = string.Join(", ", hekim.Uzmanliklar.Select(u => u.Ad).OrderBy(a => a)),
                Saatler = saatler
            });
        }

        return new UygunlukSonucu(null, gruplar);
    }

    public async Task<RandevuIslemSonucu> OlusturAsync(string sahipId, RandevuTalebi talep)
    {
        var hayvan = await db.EvcilHayvanlar
            .FirstOrDefaultAsync(h => h.Id == talep.EvcilHayvanId && h.SahipId == sahipId);
        if (hayvan is null)
        {
            return RandevuIslemSonucu.Hata("Bu hayvan kaydı size ait değil.");
        }

        var hizmet = await db.Hizmetler.FirstOrDefaultAsync(h => h.Id == talep.HizmetId && h.Aktif);
        if (hizmet is null)
        {
            return RandevuIslemSonucu.Hata("Seçilen hizmet bulunamadı.");
        }

        if (talep.Baslangic <= DateTime.Now)
        {
            return RandevuIslemSonucu.Hata("Geçmiş bir saate randevu alınamaz.");
        }

        if (talep.Baslangic.Minute % AdimDakika != 0 || talep.Baslangic.Second != 0)
        {
            return RandevuIslemSonucu.Hata("Randevu saatleri 15 dakikalık aralıklarla açılır.");
        }

        var hekim = await db.VeterinerHekimler
            .Include(h => h.Musaitlikler)
            .Include(h => h.Hizmetler)
            .FirstOrDefaultAsync(h => h.Id == talep.VeterinerHekimId && h.Aktif && h.KlinikId == hizmet.KlinikId);
        if (hekim is null || hekim.Hizmetler.All(h => h.Id != hizmet.Id))
        {
            return RandevuIslemSonucu.Hata("Seçilen hekim bu hizmeti vermiyor.");
        }

        var tarih = DateOnly.FromDateTime(talep.Baslangic);
        var bitis = talep.Baslangic.AddMinutes(hizmet.SureDakika);
        if (bitis.Date != talep.Baslangic.Date)
        {
            return RandevuIslemSonucu.Hata("Hizmet süresi seçilen günün içine sığmıyor.");
        }

        var klinikSaat = await db.KlinikCalismaSaatleri
            .FirstOrDefaultAsync(s => s.KlinikId == hizmet.KlinikId && s.Gun == tarih.DayOfWeek);
        var musait = hekim.Musaitlikler.FirstOrDefault(m => m.Gun == tarih.DayOfWeek);
        if (klinikSaat is null || klinikSaat.Kapali || musait is null)
        {
            return RandevuIslemSonucu.Hata("Klinik veya hekim bu gün müsait değil.");
        }

        var pencereBas = musait.Baslangic > klinikSaat.Acilis ? musait.Baslangic : klinikSaat.Acilis;
        var pencereBit = musait.Bitis < klinikSaat.Kapanis ? musait.Bitis : klinikSaat.Kapanis;
        var baslangicSaat = TimeOnly.FromDateTime(talep.Baslangic);
        var bitisSaat = TimeOnly.FromDateTime(bitis);
        if (baslangicSaat < pencereBas || bitisSaat > pencereBit)
        {
            return RandevuIslemSonucu.Hata("Seçilen saat, hizmet süresiyle birlikte hekimin ve kliniğin çalışma aralığına sığmıyor.");
        }

        var cakisanHekim = await AktifCakismaVar(talep.Baslangic, bitis, hekimId: hekim.Id, hayvanId: null);
        if (cakisanHekim)
        {
            return RandevuIslemSonucu.Hata("Bu saatte hekimin başka bir randevusu var. Hizmet süresi çakışma hesabına dahildir.");
        }

        var cakisanHayvan = await AktifCakismaVar(talep.Baslangic, bitis, hekimId: null, hayvanId: hayvan.Id);
        if (cakisanHayvan)
        {
            return RandevuIslemSonucu.Hata("Bu hayvanın aynı saat aralığında başka bir randevusu var.");
        }

        var randevu = new Randevu
        {
            EvcilHayvanId = hayvan.Id,
            HizmetId = hizmet.Id,
            VeterinerHekimId = hekim.Id,
            Baslangic = talep.Baslangic,
            Bitis = bitis,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            OlusturmaTarihi = DateTime.Now
        };

        db.Randevular.Add(randevu);
        await db.SaveChangesAsync();
        return RandevuIslemSonucu.Tamam($"{hayvan.Ad} için randevu alındı. Durum: bekliyor.", randevu.Id);
    }

    public async Task<RandevuIslemSonucu> IptalAsync(string sahipId, int randevuId)
    {
        var randevu = await db.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == randevuId && r.EvcilHayvan.SahipId == sahipId);
        if (randevu is null)
        {
            return RandevuIslemSonucu.Bulunamadi();
        }

        if (randevu.Durum is not (RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi))
        {
            return RandevuIslemSonucu.Hata("Yalnızca bekleyen veya onaylı randevular iptal edilebilir.");
        }

        randevu.Durum = RandevuDurumu.Iptal;
        await db.SaveChangesAsync();
        return RandevuIslemSonucu.Tamam("Randevu iptal edildi.");
    }

    public Task<RandevuIslemSonucu> OnaylaAsync(KararVeren veren, int randevuId) =>
        KararAsync(veren, randevuId, RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi, null, "Randevu onaylandı.");

    public Task<RandevuIslemSonucu> ReddetAsync(KararVeren veren, int randevuId, string gerekce)
    {
        var metin = gerekce.Trim();
        if (string.IsNullOrWhiteSpace(metin) || metin.Length > 500)
        {
            return Task.FromResult(RandevuIslemSonucu.Hata("Red gerekçesi zorunludur ve en fazla 500 karakter olabilir."));
        }

        return KararAsync(veren, randevuId, RandevuDurumu.Bekliyor, RandevuDurumu.Reddedildi, metin, "Randevu reddedildi.");
    }

    public Task<RandevuIslemSonucu> TamamlaAsync(KararVeren veren, int randevuId, string muayeneNotu)
    {
        var metin = muayeneNotu.Trim();
        if (string.IsNullOrWhiteSpace(metin) || metin.Length > 2000)
        {
            return Task.FromResult(RandevuIslemSonucu.Hata("Muayene notu zorunludur ve en fazla 2000 karakter olabilir."));
        }

        return KararAsync(veren, randevuId, RandevuDurumu.Onaylandi, RandevuDurumu.Tamamlandi, metin, "Muayene notu kaydedildi.");
    }

    private async Task<RandevuIslemSonucu> KararAsync(
        KararVeren veren,
        int randevuId,
        RandevuDurumu beklenen,
        RandevuDurumu yeni,
        string? metin,
        string mesaj)
    {
        var randevu = await db.Randevular.FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu is null || (!veren.Yonetici && randevu.VeterinerHekimId != veren.HekimId))
        {
            return RandevuIslemSonucu.Bulunamadi();
        }

        if (randevu.Durum != beklenen)
        {
            return RandevuIslemSonucu.Hata($"Bu işlem yalnızca {beklenen.Etiket().ToLower(new System.Globalization.CultureInfo("tr-TR"))} randevularda yapılabilir.");
        }

        randevu.Durum = yeni;
        if (yeni == RandevuDurumu.Reddedildi)
        {
            randevu.RedGerekcesi = metin;
        }

        if (yeni == RandevuDurumu.Tamamlandi)
        {
            randevu.MuayeneNotu = metin;
        }

        await db.SaveChangesAsync();
        return RandevuIslemSonucu.Tamam(mesaj, randevu.Id);
    }

    private Task<bool> AktifCakismaVar(DateTime baslangic, DateTime bitis, int? hekimId, int? hayvanId)
    {
        return db.Randevular.AnyAsync(r =>
            (hekimId == null || r.VeterinerHekimId == hekimId) &&
            (hayvanId == null || r.EvcilHayvanId == hayvanId) &&
            r.Durum != RandevuDurumu.Iptal &&
            r.Durum != RandevuDurumu.Reddedildi &&
            r.Baslangic < bitis &&
            baslangic < r.Bitis);
    }

    private readonly record struct Aralık(int HekimId, int HayvanId, DateTime Baslangic, DateTime Bitis)
    {
        public bool Cakisiyor(DateTime baslangic, DateTime bitis) => Baslangic < bitis && baslangic < Bitis;
    }
}
