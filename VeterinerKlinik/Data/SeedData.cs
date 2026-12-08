using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models.Entities;

namespace VeterinerKlinik.Data;

// Uygulama ilk açıldığında roller, admin hesabı ve örnek veriler ekleniyor
public static class SeedData
{
    public static async Task VerileriEkleAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<UygulamaDbContext>();
        var userManager = services.GetRequiredService<UserManager<Kullanici>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        await db.Database.MigrateAsync();

        // 1) Roller
        foreach (var rol in new[] { Roller.Admin, Roller.Veteriner, Roller.Uye })
        {
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole(rol));
        }

        // 2) Admin (ödevde istenen bilgiler)
        await KullaniciOlustur(userManager, "g231210087@sakarya.edu.tr", "sau", "Admin", Roller.Admin);

        // 3) Klinik bilgisi
        if (!await db.Klinikler.AnyAsync())
        {
            db.Klinikler.Add(new Klinik
            {
                Ad = "Pati Veteriner Kliniği",
                Adres = "Serdivan / Sakarya",
                Telefon = "02642950000",
                AcilisSaati = new TimeOnly(9, 0),
                KapanisSaati = new TimeOnly(18, 0)
            });
        }

        // 4) Hizmetler ve uzmanlıklar
        if (!await db.Hizmetler.AnyAsync())
        {
            db.Hizmetler.AddRange(
                new Hizmet { Ad = "Genel Muayene", SureDakika = 20, Ucret = 500 },
                new Hizmet { Ad = "Aşı", SureDakika = 15, Ucret = 350 },
                new Hizmet { Ad = "Kısırlaştırma", SureDakika = 90, Ucret = 3500 },
                new Hizmet { Ad = "Diş Temizliği", SureDakika = 45, Ucret = 1200 },
                new Hizmet { Ad = "Tıraş ve Bakım", SureDakika = 60, Ucret = 800 });
        }

        if (!await db.Uzmanliklar.AnyAsync())
        {
            db.Uzmanliklar.AddRange(
                new Uzmanlik { Ad = "Küçük Hayvan" },
                new Uzmanlik { Ad = "Egzotik Hayvan" },
                new Uzmanlik { Ad = "Cerrahi" },
                new Uzmanlik { Ad = "Dermatoloji" });
        }
        await db.SaveChangesAsync();

        // 5) Örnek veteriner (giriş: veteriner@klinik.com / 123)
        if (!await db.Veterinerler.AnyAsync())
        {
            var vetHesap = await KullaniciOlustur(userManager, "veteriner@klinik.com", "123", "Ayşe Yılmaz", Roller.Veteriner);

            var vet = new Veteriner
            {
                Ad = "Ayşe",
                Soyad = "Yılmaz",
                Telefon = "05551112233",
                KullaniciId = vetHesap.Id,
                Hizmetler = await db.Hizmetler.Where(h => h.Ad != "Tıraş ve Bakım").ToListAsync(),
                Uzmanliklar = await db.Uzmanliklar.Where(u => u.Ad == "Küçük Hayvan" || u.Ad == "Cerrahi").ToListAsync()
            };

            // Hafta içi her gün 09:00-12:00 ve 13:00-17:00
            for (var gun = DayOfWeek.Monday; gun <= DayOfWeek.Friday; gun++)
            {
                vet.MusaitlikSaatleri.Add(new MusaitlikSaati { Gun = gun, Baslangic = new TimeOnly(9, 0), Bitis = new TimeOnly(12, 0) });
                vet.MusaitlikSaatleri.Add(new MusaitlikSaati { Gun = gun, Baslangic = new TimeOnly(13, 0), Bitis = new TimeOnly(17, 0) });
            }
            db.Veterinerler.Add(vet);
        }

        // 6) Örnek üye ve hayvanı (giriş: uye@test.com / 123)
        var uye = await KullaniciOlustur(userManager, "uye@test.com", "123", "Mehmet Demir", Roller.Uye);
        if (!await db.EvcilHayvanlar.AnyAsync())
        {
            var pamuk = new EvcilHayvan
            {
                Ad = "Pamuk",
                Tur = "Kedi",
                Irk = "Van Kedisi",
                DogumTarihi = new DateOnly(2023, 4, 12),
                Kilo = 4.2m,
                SahipId = uye.Id
            };
            pamuk.AsiKayitlari.Add(new AsiKaydi { AsiAdi = "Karma Aşı", YapildigiTarih = new DateOnly(2026, 6, 1), SonrakiDozTarihi = new DateOnly(2027, 6, 1) });
            pamuk.AsiKayitlari.Add(new AsiKaydi { AsiAdi = "Kuduz", YapildigiTarih = new DateOnly(2026, 1, 15), SonrakiDozTarihi = new DateOnly(2027, 1, 15) });
            db.EvcilHayvanlar.Add(pamuk);
        }

        await db.SaveChangesAsync();
    }

    // Kullanıcı yoksa oluşturur ve role ekler, varsa olanı döndürür
    private static async Task<Kullanici> KullaniciOlustur(UserManager<Kullanici> userManager,
        string email, string sifre, string adSoyad, string rol)
    {
        var kullanici = await userManager.FindByEmailAsync(email);
        if (kullanici != null)
            return kullanici;

        kullanici = new Kullanici
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            AdSoyad = adSoyad
        };

        var sonuc = await userManager.CreateAsync(kullanici, sifre);
        if (!sonuc.Succeeded)
            throw new Exception("Seed kullanıcısı oluşturulamadı: " + string.Join(", ", sonuc.Errors.Select(e => e.Description)));

        await userManager.AddToRoleAsync(kullanici, rol);
        return kullanici;
    }
}
