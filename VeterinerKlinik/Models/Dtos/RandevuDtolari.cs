namespace VeterinerKlinik.Models.Dtos;

// Bir hekimin belirli bir gündeki boş başlangıç saatleri
public class UygunSaatDto
{
    public int VeterinerId { get; set; }
    public string VeterinerAdi { get; set; } = string.Empty;
    public List<string> Saatler { get; set; } = new();   // "09:00", "09:15" ...
}

public class RandevuOlusturDto
{
    public int EvcilHayvanId { get; set; }
    public int HizmetId { get; set; }
    public int VeterinerId { get; set; }
    public DateTime Baslangic { get; set; }
}

public class RandevuDto
{
    public int Id { get; set; }
    public string EvcilHayvan { get; set; } = string.Empty;
    public string Hizmet { get; set; } = string.Empty;
    public string Veteriner { get; set; } = string.Empty;
    public DateTime Baslangic { get; set; }
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public string Durum { get; set; } = string.Empty;
    public string? RedNedeni { get; set; }
    public string? MuayeneNotu { get; set; }
}
