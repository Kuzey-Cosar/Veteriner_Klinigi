using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models.Entities;

// Küçük hayvan, egzotik hayvan, cerrahi, dermatoloji vb.
public class Uzmanlik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Uzmanlık adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Uzmanlık adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanı")]
    public string Ad { get; set; } = string.Empty;

    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}
