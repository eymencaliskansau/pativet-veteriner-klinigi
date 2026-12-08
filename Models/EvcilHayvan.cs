using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class EvcilHayvan
{
    public int Id { get; set; }

    public string SahipId { get; set; } = string.Empty;
    public ApplicationUser Sahip { get; set; } = null!;

    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [StringLength(60)]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(40)]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk zorunludur.")]
    [StringLength(60)]
    [Display(Name = "Irk")]
    public string Irk { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Doğum tarihi")]
    public DateOnly DogumTarihi { get; set; }

    [Range(typeof(decimal), "0", "200", ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Kilo")]
    public decimal Kilo { get; set; }

    [StringLength(260)]
    [Display(Name = "Fotoğraf")]
    public string? FotografYolu { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();

    public int YasHesapla()
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var yas = bugun.Year - DogumTarihi.Year;
        if (DogumTarihi > bugun.AddYears(-yas))
        {
            yas--;
        }

        return Math.Max(yas, 0);
    }
}
