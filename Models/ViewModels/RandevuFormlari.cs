namespace VetKlinik.Models.ViewModels;

public sealed record KararVeren(bool Yonetici, int? HekimId);

public class RandevuTalebi
{
    public int EvcilHayvanId { get; set; }
    public int HizmetId { get; set; }
    public int VeterinerHekimId { get; set; }
    public DateTime Baslangic { get; set; }
}

public class RandevuIslemSonucu
{
    public bool Basarili { get; init; }
    public bool KayitYok { get; init; }
    public string Mesaj { get; init; } = string.Empty;
    public int? RandevuId { get; init; }

    public static RandevuIslemSonucu Tamam(string mesaj, int? randevuId = null) =>
        new() { Basarili = true, Mesaj = mesaj, RandevuId = randevuId };

    public static RandevuIslemSonucu Hata(string mesaj) => new() { Mesaj = mesaj };

    public static RandevuIslemSonucu Bulunamadi() => new() { KayitYok = true };
}

public class UygunSaat
{
    public DateTime Baslangic { get; set; }
    public DateTime Bitis { get; set; }
}

public class UygunHekimGrubu
{
    public int HekimId { get; set; }
    public string HekimAdi { get; set; } = string.Empty;
    public string Uzmanlik { get; set; } = string.Empty;
    public IReadOnlyList<UygunSaat> Saatler { get; set; } = [];
}

public class UygunlukSonucu(string? engel, IReadOnlyList<UygunHekimGrubu> gruplar, bool hizmetYok = false)
{
    public string? Engel { get; } = engel;
    public IReadOnlyList<UygunHekimGrubu> Gruplar { get; } = gruplar;
    public bool HizmetYok { get; } = hizmetYok;

    public static UygunlukSonucu Kapali(string mesaj) => new(mesaj, []);

    public static UygunlukSonucu HizmetBulunamadi() => new("Seçilen hizmet bulunamadı.", [], true);
}

public class RandevuOlusturSayfa
{
    public int? EvcilHayvanId { get; set; }
    public int? HizmetId { get; set; }
    public DateOnly? Tarih { get; set; }
    public bool Arandi { get; set; }
    public string? Uyari { get; set; }
    public IReadOnlyList<HayvanSecenegi> Hayvanlar { get; set; } = [];
    public IReadOnlyList<HizmetSecenegi> Hizmetler { get; set; } = [];
    public IReadOnlyList<UygunHekimGrubu> Gruplar { get; set; } = [];
}

public class HayvanSecenegi
{
    public int Id { get; set; }
    public string Etiket { get; set; } = string.Empty;
}

public class HizmetSecenegi
{
    public int Id { get; set; }
    public string Etiket { get; set; } = string.Empty;
}
