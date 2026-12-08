using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetKlinik.Models;

public class VeterinerHekim
{
    public int Id { get; set; }

    public string KullaniciId { get; set; } = string.Empty;
    public ApplicationUser Kullanici { get; set; } = null!;

    public int KlinikId { get; set; }
    public Klinik Klinik { get; set; } = null!;

    [Required]
    [StringLength(80)]
    [Display(Name = "Ünvan")]
    public string Unvan { get; set; } = "Veteriner Hekim";

    [Display(Name = "Aktif")]
    public bool Aktif { get; set; } = true;

    public ICollection<UzmanlikAlani> Uzmanliklar { get; set; } = new List<UzmanlikAlani>();
    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<HekimMusaitlik> Musaitlikler { get; set; } = new List<HekimMusaitlik>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();

    [NotMapped]
    public string GorunenAd => Kullanici is null
        ? Unvan
        : $"{Unvan} {Kullanici.Ad} {Kullanici.Soyad}".Trim();
}
