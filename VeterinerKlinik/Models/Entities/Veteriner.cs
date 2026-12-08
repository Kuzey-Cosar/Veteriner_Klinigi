using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models.Entities;

public class Veteriner
{
    public int Id { get; set; }

    [Required, StringLength(50)]
    public string Ad { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Soyad { get; set; } = string.Empty;

    [Phone, StringLength(20)]
    public string? Telefon { get; set; }

    // Hekimin giriş yaptığı Identity hesabı (Veteriner rolünde)
    public string? KullaniciId { get; set; }
    public Kullanici? Kullanici { get; set; }

    public ICollection<Uzmanlik> Uzmanliklar { get; set; } = new List<Uzmanlik>();
    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<MusaitlikSaati> MusaitlikSaatleri { get; set; } = new List<MusaitlikSaati>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();

    public string TamAd => $"{Ad} {Soyad}";
}
