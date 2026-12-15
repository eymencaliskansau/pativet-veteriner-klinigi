using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;
using VetKlinik.Models;
using VetKlinik.Models.Dtos;
using VetKlinik.Models.ViewModels;
using VetKlinik.Services;

namespace VetKlinik.Tools;

[Authorize]
[McpServerToolType]
public static class KlinikAraclari
{
    [McpServerTool(Name = "hizmetleri_listele")]
    [Description("Kliniğin aktif hizmetlerini (numarası, adı, süresi ve ücretiyle) listeler.")]
    public static Task<IReadOnlyList<HizmetDto>> HizmetleriListele(KlinikSorgulari sorgular) =>
        sorgular.HizmetleriListeleAsync();

    [McpServerTool(Name = "hayvanlarim")]
    [Description("Giriş yapan kullanıcının kendi evcil hayvanlarını listeler.")]
    public static Task<IReadOnlyList<HayvanOzetDto>> Hayvanlarim(
        KlinikSorgulari sorgular,
        ClaimsPrincipal kullanici)
    {
        var kullaniciId = kullanici.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        return sorgular.KullanicininHayvanlariAsync(kullaniciId);
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Seçilen hizmet ve gün için boş hekim saatlerini listeler. Hizmet süresi ve mevcut randevular çakışma hesabına dahildir.")]
    public static async Task<UygunSaatCevabi> UygunSaatler(
        RandevuServisi randevular,
        [Description("Hizmet kaydının numarası.")] int hizmetId,
        [Description("Gün, yyyy-MM-dd biçiminde.")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
        {
            return new UygunSaatCevabi("Tarih yyyy-MM-dd biçiminde olmalıdır.", []);
        }

        var sonuc = await randevular.UygunSaatlerAsync(hizmetId, gun);
        var saatler = sonuc.Gruplar
            .SelectMany(g => g.Saatler.Select(s => new UygunSaatDto(g.HekimId, g.HekimAdi, s.Baslangic, s.Bitis)))
            .ToList();
        return new UygunSaatCevabi(sonuc.Engel, saatler);
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Giriş yapan kullanıcının kendi evcil hayvanının geçmiş ve yaklaşan aşılarını döner. Başka bir üyenin hayvanı dönmez.")]
    public static async Task<AsiTakvimCevabi?> AsiTakvimi(
        KlinikSorgulari sorgular,
        ClaimsPrincipal kullanici,
        [Description("Evcil hayvanın adı. Örnek: Derin")] string hayvanAdi)
    {
        if (string.IsNullOrWhiteSpace(hayvanAdi))
        {
            return null;
        }

        return await sorgular.AsiTakvimiAsync(
            kullanici.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty,
            kullanici.IsInRole(Roller.Admin),
            kullanici.IsInRole(Roller.Veteriner),
            null,
            hayvanAdi);
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Üyenin kendi evcil hayvanı için Bekliyor durumunda randevu oluşturur. Saat uygun değilse nedenini açıklar.")]
    public static async Task<RandevuAracSonucu> RandevuOlustur(
        RandevuServisi randevular,
        ClaimsPrincipal kullanici,
        [Description("Üyenin kendi evcil hayvan kaydının numarası.")] int evcilHayvanId,
        [Description("Hizmet kaydının numarası.")] int hizmetId,
        [Description("Hizmeti veren hekimin numarası.")] int veterinerHekimId,
        [Description("Başlangıç, yyyy-MM-ddTHH:mm biçiminde.")] string baslangic)
    {
        if (!kullanici.IsInRole(Roller.Uye))
        {
            return new RandevuAracSonucu(false, "Randevu oluşturmak için hayvan sahibi hesabı gerekir.", null);
        }

        if (!DateTime.TryParseExact(baslangic, "yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var saat))
        {
            return new RandevuAracSonucu(false, "Başlangıç yyyy-MM-ddTHH:mm biçiminde olmalıdır.", null);
        }

        var sonuc = await randevular.OlusturAsync(kullanici.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty, new RandevuTalebi
        {
            EvcilHayvanId = evcilHayvanId,
            HizmetId = hizmetId,
            VeterinerHekimId = veterinerHekimId,
            Baslangic = saat
        });

        return new RandevuAracSonucu(sonuc.Basarili, sonuc.Mesaj, sonuc.RandevuId);
    }
}

public record RandevuAracSonucu(bool Basarili, string Mesaj, int? RandevuId);
