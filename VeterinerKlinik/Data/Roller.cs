namespace VeterinerKlinik.Data;

// Rol isimlerini tek yerde tutuyoruz, [Authorize(Roles = Roller.Admin)] şeklinde kullanılıyor
public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";
}
