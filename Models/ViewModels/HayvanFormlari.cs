using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models.ViewModels;

public class EvcilHayvanForm : IValidatableObject
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [StringLength(60, ErrorMessage = "Ad en fazla 60 karakter olabilir.")]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(40, ErrorMessage = "Tür en fazla 40 karakter olabilir.")]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk zorunludur.")]
    [StringLength(60, ErrorMessage = "Irk en fazla 60 karakter olabilir.")]
    [Display(Name = "Irk")]
    public string Irk { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum tarihi")]
    public DateOnly DogumTarihi { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Required(ErrorMessage = "Kilo zorunludur.")]
    [Range(typeof(decimal), "0.1", "200", ParseLimitsInInvariantCulture = true, ErrorMessage = "Kilo 0,1 ile 200 arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; }

    public string? MevcutFotografYolu { get; set; }

    [Display(Name = "Fotoğraf (isteğe bağlı)")]
    public IFormFile? Fotograf { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult("Doğum tarihi bugünden sonra olamaz.", [nameof(DogumTarihi)]);
        }

        if (DogumTarihi.Year < 1990)
        {
            yield return new ValidationResult("Doğum tarihi 1990’dan önce olamaz.", [nameof(DogumTarihi)]);
        }
    }

    public static EvcilHayvanForm From(EvcilHayvan hayvan) => new()
    {
        Id = hayvan.Id,
        Ad = hayvan.Ad,
        Tur = hayvan.Tur,
        Irk = hayvan.Irk,
        DogumTarihi = hayvan.DogumTarihi,
        Kilo = hayvan.Kilo,
        MevcutFotografYolu = hayvan.FotografYolu
    };

    public void Uygula(EvcilHayvan hayvan)
    {
        hayvan.Ad = Ad.Trim();
        hayvan.Tur = Tur.Trim();
        hayvan.Irk = Irk.Trim();
        hayvan.DogumTarihi = DogumTarihi;
        hayvan.Kilo = Kilo;
    }
}

public class HayvanDetayViewModel
{
    public EvcilHayvan Hayvan { get; set; } = null!;
    public AsiForm Asi { get; set; } = new();
}

public class AsiForm : IValidatableObject
{
    public int? Id { get; set; }
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(80, ErrorMessage = "Aşı adı en fazla 80 karakter olabilir.")]
    [Display(Name = "Aşı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uygulama tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Uygulama tarihi")]
    public DateOnly UygulamaTarihi { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki doz")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    [StringLength(400, ErrorMessage = "Not en fazla 400 karakter olabilir.")]
    [Display(Name = "Not")]
    public string? Not { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        if (UygulamaTarihi > bugun)
        {
            yield return new ValidationResult("Uygulama tarihi bugünden sonra olamaz.", [nameof(UygulamaTarihi)]);
        }

        if (SonrakiDozTarihi is not null && SonrakiDozTarihi < UygulamaTarihi)
        {
            yield return new ValidationResult("Sonraki doz, uygulama tarihinden önce olamaz.", [nameof(SonrakiDozTarihi)]);
        }
    }
}
