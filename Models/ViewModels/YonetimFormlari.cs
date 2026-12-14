using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models.ViewModels;

public class GunSaatSatiri
{
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Çalışıyor")]
    public bool Calisiyor { get; set; }

    [Display(Name = "Başlangıç")]
    public TimeOnly Baslangic { get; set; } = new(9, 0);

    [Display(Name = "Bitiş")]
    public TimeOnly Bitis { get; set; } = new(18, 0);

    public string GunAdi => TarihMetin.GunAdi(Gun);
}

public class KlinikDuzenleForm
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(120)]
    [Display(Name = "Klinik adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(250)]
    [Display(Name = "Adres")]
    public string Adres { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon zorunludur.")]
    [StringLength(30)]
    [Display(Name = "Telefon")]
    public string Telefon { get; set; } = string.Empty;

    [StringLength(1000)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    public List<GunSaatSatiri> Gunler { get; set; } = [];
}

public class HizmetForm
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(80, ErrorMessage = "Hizmet adı en fazla 80 karakter olabilir.")]
    [Display(Name = "Hizmet")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(400)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Range(10, 480, ErrorMessage = "Süre 10 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dakika)")]
    public int SureDakika { get; set; } = 30;

    [Range(typeof(decimal), "0", "100000", ParseLimitsInInvariantCulture = true, ErrorMessage = "Ücret 0 ile 100000 arasında olmalıdır.")]
    [Display(Name = "Ücret")]
    public decimal Ucret { get; set; }

    [Display(Name = "Sıra")]
    public int Sira { get; set; }

    [Display(Name = "Aktif")]
    public bool Aktif { get; set; } = true;
}

public class HekimForm : IValidatableObject
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string? Sifre { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Soyad")]
    public string Soyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ünvan zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Ünvan")]
    public string Unvan { get; set; } = "Veteriner Hekim";

    [Display(Name = "Aktif")]
    public bool Aktif { get; set; } = true;

    public List<int> HizmetIdleri { get; set; } = [];
    public List<int> UzmanlikIdleri { get; set; } = [];

    [StringLength(80)]
    [Display(Name = "Yeni uzmanlık")]
    public string? YeniUzmanlik { get; set; }

    public List<GunSaatSatiri> Gunler { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Id is null && string.IsNullOrWhiteSpace(Sifre))
        {
            yield return new ValidationResult("Yeni hekim için şifre zorunludur.", [nameof(Sifre)]);
        }

        if (HizmetIdleri.Count == 0)
        {
            yield return new ValidationResult("En az bir hizmet seçin.", [nameof(HizmetIdleri)]);
        }

        if (UzmanlikIdleri.Count == 0 && string.IsNullOrWhiteSpace(YeniUzmanlik))
        {
            yield return new ValidationResult("En az bir uzmanlık alanı seçin.", [nameof(UzmanlikIdleri)]);
        }

        foreach (var gun in Gunler.Where(g => g.Calisiyor && g.Bitis <= g.Baslangic))
        {
            yield return new ValidationResult($"{gun.GunAdi} için bitiş saati başlangıçtan sonra olmalıdır.", [nameof(Gunler)]);
        }
    }
}

public class HekimListeSatiri
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool Aktif { get; set; }
    public string Uzmanlik { get; set; } = string.Empty;
    public string Hizmetler { get; set; } = string.Empty;
}

public class HekimFormSayfa
{
    public HekimForm Form { get; set; } = new();
    public IReadOnlyList<HizmetSecenegi> Hizmetler { get; set; } = [];
    public IReadOnlyList<HayvanSecenegi> Uzmanliklar { get; set; } = [];
}
