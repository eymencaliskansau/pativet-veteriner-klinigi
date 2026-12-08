namespace VetKlinik.Models;

public enum RandevuDurumu
{
    Bekliyor = 0,
    Onaylandi = 1,
    Reddedildi = 2,
    Tamamlandi = 3,
    Iptal = 4
}

public static class RandevuDurumuMetin
{
    public static string Etiket(this RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "Bekliyor",
        RandevuDurumu.Onaylandi => "Onaylandı",
        RandevuDurumu.Reddedildi => "Reddedildi",
        RandevuDurumu.Tamamlandi => "Tamamlandı",
        RandevuDurumu.Iptal => "İptal",
        _ => durum.ToString()
    };
}
