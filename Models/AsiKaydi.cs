using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class AsiKaydi
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan EvcilHayvan { get; set; } = null!;

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Aşı")]
    public string AsiAdi { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Uygulama tarihi")]
    public DateOnly UygulamaTarihi { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki doz")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    [StringLength(400)]
    [Display(Name = "Not")]
    public string? Not { get; set; }
}
