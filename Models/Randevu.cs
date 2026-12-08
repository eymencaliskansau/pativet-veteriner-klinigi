using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Randevu
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan EvcilHayvan { get; set; } = null!;

    public int HizmetId { get; set; }
    public Hizmet Hizmet { get; set; } = null!;

    public int VeterinerHekimId { get; set; }
    public VeterinerHekim VeterinerHekim { get; set; } = null!;

    [Display(Name = "Başlangıç")]
    public DateTime Baslangic { get; set; }

    [Display(Name = "Bitiş")]
    public DateTime Bitis { get; set; }

    [Range(0, 100000)]
    [Display(Name = "Ücret")]
    public decimal Ucret { get; set; }

    [Display(Name = "Durum")]
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(500)]
    [Display(Name = "Red gerekçesi")]
    public string? RedGerekcesi { get; set; }

    [StringLength(2000)]
    [Display(Name = "Muayene notu")]
    public string? MuayeneNotu { get; set; }

    [Display(Name = "Oluşturma")]
    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
}
