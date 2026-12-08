using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class HekimMusaitlik
{
    public int Id { get; set; }

    public int VeterinerHekimId { get; set; }
    public VeterinerHekim VeterinerHekim { get; set; } = null!;

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Başlangıç")]
    public TimeOnly Baslangic { get; set; }

    [Display(Name = "Bitiş")]
    public TimeOnly Bitis { get; set; }
}
