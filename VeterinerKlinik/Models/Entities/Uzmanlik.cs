using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models.Entities;

// Küçük hayvan, egzotik hayvan, cerrahi, dermatoloji vb.
public class Uzmanlik
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Ad { get; set; } = string.Empty;

    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}
