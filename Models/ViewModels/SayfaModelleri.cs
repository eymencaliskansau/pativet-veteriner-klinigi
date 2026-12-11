using VetKlinik.Models;

namespace VetKlinik.Models.ViewModels;

public class HomeIndexViewModel
{
    public Klinik? Klinik { get; set; }
    public IReadOnlyList<Hizmet> Hizmetler { get; set; } = [];
    public bool SimdiAcik { get; set; }
    public int HekimSayisi { get; set; }
    public KlinikCalismaSaati? BugununSaati { get; set; }
}

public class YonetimOzetViewModel
{
    public int HizmetSayisi { get; set; }
    public int HekimSayisi { get; set; }
    public int HayvanSayisi { get; set; }
    public int BekleyenRandevu { get; set; }
    public RandevuTabloViewModel Randevular { get; set; } = new();
}

public class RandevuTabloViewModel
{
    public bool SahipGoster { get; set; }
    public bool IptalGoster { get; set; }
    public bool HastaKartLink { get; set; }
    public string? KararController { get; set; }
    public string BosBaslik { get; set; } = "Kayıt yok";
    public string BosMesaj { get; set; } = "Bu listede gösterilecek randevu bulunmuyor.";
    public IReadOnlyList<Randevu> Kayitlar { get; set; } = [];
}

public class HekimPanelViewModel
{
    public VeterinerHekim? Hekim { get; set; }
    public RandevuDurumu? SeciliDurum { get; set; }
    public int BekleyenSayisi { get; set; }
    public int OnayliSayisi { get; set; }
    public int TamamlananSayisi { get; set; }
    public RandevuTabloViewModel Randevular { get; set; } = new();
}

public class HekimHastaViewModel
{
    public EvcilHayvan Hayvan { get; set; } = null!;
    public AsiForm Asi { get; set; } = new();
}
