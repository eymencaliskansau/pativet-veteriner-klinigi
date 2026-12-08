using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Hizmet
{
    public int Id { get; set; }

    public int KlinikId { get; set; }
    public Klinik Klinik { get; set; } = null!;

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Hizmet")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(400)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Range(10, 480, ErrorMessage = "Süre 10 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dakika)")]
    public int SureDakika { get; set; }

    [Range(0, 100000)]
    [Display(Name = "Ücret")]
    public decimal Ucret { get; set; }

    [Display(Name = "Sıra")]
    public int Sira { get; set; }

    [Display(Name = "Aktif")]
    public bool Aktif { get; set; } = true;

    public ICollection<VeterinerHekim> Hekimler { get; set; } = new List<VeterinerHekim>();
}
