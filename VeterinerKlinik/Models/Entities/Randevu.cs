using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models.Entities;

public enum RandevuDurumu
{
    Bekliyor = 0,
    Onaylandi = 1,
    Reddedildi = 2,
    Tamamlandi = 3,
    IptalEdildi = 4
}

public class Randevu
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    public DateTime Baslangic { get; set; }

    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }

    public DateTime Bitis => Baslangic.AddMinutes(SureDakika);

    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(250)]
    public string? RedNedeni { get; set; }

    [StringLength(2000)]
    public string? MuayeneNotu { get; set; }

    public DateTime OlusturulmaZamani { get; set; } = DateTime.Now;
}
