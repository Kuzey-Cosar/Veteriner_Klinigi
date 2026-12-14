using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models.Dtos;

// API entity değil DTO döndürüyor: sadece gereken alanlar, döngüsel ilişki yok,
// şifre/kullanıcı id gibi bilgiler dışarı sızmıyor.

public class HizmetDto
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string? Aciklama { get; set; }
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
}

public class VeterinerDto
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string? Telefon { get; set; }
    public List<string> Uzmanliklar { get; set; } = new();
    public List<string> Hizmetler { get; set; } = new();
    public List<string> CalismaGunleri { get; set; } = new();
}

public class EvcilHayvanDto
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string Tur { get; set; } = string.Empty;
    public string? Irk { get; set; }
    public DateOnly DogumTarihi { get; set; }
    public decimal Kilo { get; set; }
}

// Rapor: hizmet türüne göre randevu sayısı ve ciro
public class HizmetRaporDto
{
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = string.Empty;
    public int ToplamRandevu { get; set; }
    public int TamamlananRandevu { get; set; }
    public int BekleyenVeyaOnayli { get; set; }
    public decimal Ciro { get; set; }            // tamamlanan randevuların ücret toplamı
    public decimal BeklenenGelir { get; set; }   // onaylı ama henüz tamamlanmamış randevular
}

// POST /api/randevular gövdesi
public class RandevuIstekDto
{
    [Range(1, int.MaxValue, ErrorMessage = "evcilHayvanId zorunludur.")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "hizmetId zorunludur.")]
    public int HizmetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "veterinerId zorunludur.")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "baslangic zorunludur. Örn: 2026-12-21T10:00")]
    public DateTime? Baslangic { get; set; }
}

public class HataDto
{
    public string Hata { get; set; } = string.Empty;

    public HataDto(string hata) => Hata = hata;
}
