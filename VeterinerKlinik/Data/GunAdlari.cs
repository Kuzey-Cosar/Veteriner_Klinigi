namespace VeterinerKlinik.Data;

public static class GunAdlari
{
    public static string Turkce(DayOfWeek gun) => gun switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        _ => "Pazar"
    };

    public static int Sira(DayOfWeek gun) => gun == DayOfWeek.Sunday ? 7 : (int)gun;

    public static IEnumerable<DayOfWeek> HaftaGunleri =>
        Enum.GetValues<DayOfWeek>().OrderBy(Sira);
}
