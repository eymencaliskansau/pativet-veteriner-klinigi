using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class KlinikCalismaSaati
{
    public int Id { get; set; }

    public int KlinikId { get; set; }
    public Klinik Klinik { get; set; } = null!;

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Açılış")]
    public TimeOnly Acilis { get; set; }

    [Display(Name = "Kapanış")]
    public TimeOnly Kapanis { get; set; }

    [Display(Name = "Kapalı")]
    public bool Kapali { get; set; }
}
