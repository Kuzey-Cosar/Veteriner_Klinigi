using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models.Entities;

// Muayene, aşı, kısırlaştırma gibi klinik hizmetleri.
public class Hizmet
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Ad { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Aciklama { get; set; }

    [Range(5, 480)]
    public int SureDakika { get; set; }

    [Range(0, 100000)]
    public decimal Ucret { get; set; }

    // Bu hizmeti verebilen hekimler (çoka çok)
    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}
