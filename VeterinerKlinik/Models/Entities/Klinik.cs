using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models.Entities;

// Tek klinik üzerinde çalışılıyor; tabloda tek kayıt bulunur ve Admin düzenler.
public class Klinik
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Ad { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Adres { get; set; }

    [Phone, StringLength(20)]
    public string? Telefon { get; set; }

    public TimeOnly AcilisSaati { get; set; } = new(9, 0);
    public TimeOnly KapanisSaati { get; set; } = new(18, 0);
}
