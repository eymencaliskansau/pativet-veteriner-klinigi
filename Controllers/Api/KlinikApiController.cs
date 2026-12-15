using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Models.Dtos;
using VetKlinik.Models.ViewModels;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api")]
public class KlinikApiController(KlinikSorgulari sorgular, RandevuServisi randevular) : ControllerBase
{
    [HttpGet("hekimler")]
    public async Task<ActionResult<IReadOnlyList<HekimDto>>> Hekimler()
    {
        return Ok(await sorgular.HekimleriListeleAsync());
    }

    [HttpGet("hekimler/uygun")]
    public async Task<ActionResult<UygunSaatCevabi>> UygunHekimler([FromQuery] int hizmetId, [FromQuery] DateOnly tarih)
    {
        if (hizmetId <= 0 || tarih == default)
        {
            return BadRequest(new { mesaj = "hizmetId ve tarih zorunludur. Tarih biçimi yyyy-MM-dd olmalıdır." });
        }

        var sonuc = await randevular.UygunSaatlerAsync(hizmetId, tarih);
        if (sonuc.HizmetYok)
        {
            return NotFound(new { mesaj = sonuc.Engel });
        }

        var saatler = sonuc.Gruplar
            .SelectMany(g => g.Saatler.Select(s => new UygunSaatDto(g.HekimId, g.HekimAdi, s.Baslangic, s.Bitis)))
            .ToList();
        return Ok(new UygunSaatCevabi(sonuc.Engel, saatler));
    }

    [Authorize]
    [HttpGet("hayvanlar/{id:int}/asilar")]
    public async Task<ActionResult<AsiTakvimCevabi>> Asilar(int id)
    {
        var cevap = await sorgular.AsiTakvimiAsync(KullaniciId(), Yonetici(), User.IsInRole(Roller.Veteriner), id, null);
        return cevap is null ? NotFound(new { mesaj = "Hayvan kaydı bulunamadı." }) : Ok(cevap);
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpGet("rapor/hizmetler")]
    public async Task<ActionResult<IReadOnlyList<HizmetRaporDto>>> Rapor()
    {
        return Ok(await sorgular.HizmetRaporuAsync());
    }

    [Authorize(Roles = Roller.Uye)]
    [HttpPost("randevular")]
    public async Task<ActionResult<RandevuOzetDto>> RandevuOlustur(RandevuOlusturDto talep)
    {
        var sonuc = await randevular.OlusturAsync(KullaniciId(), new RandevuTalebi
        {
            EvcilHayvanId = talep.EvcilHayvanId,
            HizmetId = talep.HizmetId,
            VeterinerHekimId = talep.VeterinerHekimId,
            Baslangic = talep.Baslangic
        });

        if (sonuc.KayitYok)
        {
            return NotFound(new { mesaj = "Kayıt bulunamadı." });
        }

        if (!sonuc.Basarili || sonuc.RandevuId is null)
        {
            return BadRequest(new { mesaj = sonuc.Mesaj });
        }

        var ozet = await sorgular.RandevuOzetAsync(KullaniciId(), sonuc.RandevuId.Value);
        return CreatedAtAction(nameof(Randevu), new { id = sonuc.RandevuId }, ozet);
    }

    [Authorize(Roles = Roller.Uye)]
    [HttpGet("randevular/{id:int}")]
    public async Task<ActionResult<RandevuOzetDto>> Randevu(int id)
    {
        var ozet = await sorgular.RandevuOzetAsync(KullaniciId(), id);
        return ozet is null ? NotFound(new { mesaj = "Randevu bulunamadı." }) : Ok(ozet);
    }

    private string KullaniciId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    private bool Yonetici() => User.IsInRole(Roller.Admin);
}
