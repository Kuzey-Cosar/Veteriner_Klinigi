using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models.Entities;

public class EvcilHayvan
{
    public int Id { get; set; }

    [Required, StringLength(50)]
    public string Ad { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Tur { get; set; } = string.Empty;   // Kedi, Köpek, Kuş...

    [StringLength(50)]
    public string? Irk { get; set; }

    public DateOnly DogumTarihi { get; set; }

    [Range(0.01, 200)]
    public decimal Kilo { get; set; }

    public string? FotografYolu { get; set; }

    // Hayvanın sahibi. Yetki kontrolleri bu alan üzerinden yapılır.
    [Required]
    public string SahipId { get; set; } = string.Empty;
    public Kullanici? Sahip { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
