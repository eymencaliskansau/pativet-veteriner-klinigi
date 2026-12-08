using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class UzmanlikAlani
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Uzmanlık alanı")]
    public string Ad { get; set; } = string.Empty;

    public ICollection<VeterinerHekim> Hekimler { get; set; } = new List<VeterinerHekim>();
}
