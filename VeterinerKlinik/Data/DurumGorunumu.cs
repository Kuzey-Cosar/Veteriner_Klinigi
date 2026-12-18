using VeterinerKlinik.Models.Entities;

namespace VeterinerKlinik.Data;

public static class DurumGorunumu
{
    public static string Metin(RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "Onay Bekliyor",
        RandevuDurumu.Onaylandi => "Onaylandı",
        RandevuDurumu.Reddedildi => "Reddedildi",
        RandevuDurumu.Tamamlandi => "Tamamlandı",
        RandevuDurumu.IptalEdildi => "İptal Edildi",
        _ => durum.ToString()
    };

    public static string Renk(RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "text-bg-warning",
        RandevuDurumu.Onaylandi => "text-bg-success",
        RandevuDurumu.Reddedildi => "text-bg-danger",
        RandevuDurumu.Tamamlandi => "text-bg-primary",
        _ => "text-bg-secondary"
    };

    public static RandevuDurumu Coz(string durum)
        => Enum.TryParse<RandevuDurumu>(durum, out var d) ? d : RandevuDurumu.Bekliyor;
}
