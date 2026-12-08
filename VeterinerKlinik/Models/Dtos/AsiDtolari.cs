namespace VeterinerKlinik.Models.Dtos;

public class AsiKaydiDto
{
    public int Id { get; set; }
    public string AsiAdi { get; set; } = string.Empty;
    public DateOnly YapildigiTarih { get; set; }
    public DateOnly? SonrakiDozTarihi { get; set; }
}

public class AsiTakvimiDto
{
    public int EvcilHayvanId { get; set; }
    public string EvcilHayvanAdi { get; set; } = string.Empty;
    public List<AsiKaydiDto> YapilanAsilar { get; set; } = new();
    public List<AsiKaydiDto> YaklasanAsilar { get; set; } = new();
}
