using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.Dtos;

namespace VeterinerKlinik.Services;

// Aşı takvimi: yapılan aşılar ve yaklaşan dozlar.
// Sadece hayvanın sahibi kendi hayvanının takvimini görebilir.
public class AsiServisi
{
    private readonly UygulamaDbContext _db;

    public AsiServisi(UygulamaDbContext db)
    {
        _db = db;
    }

    public async Task<IslemSonucu<AsiTakvimiDto>> AsiTakvimiGetirAsync(int evcilHayvanId, string kullaniciId)
    {
        var hayvan = await _db.EvcilHayvanlar
            .Include(e => e.AsiKayitlari)
            .FirstOrDefaultAsync(e => e.Id == evcilHayvanId && e.SahipId == kullaniciId);

        if (hayvan == null)
            return IslemSonucu<AsiTakvimiDto>.Hata("Evcil hayvan bulunamadı.");

        return IslemSonucu<AsiTakvimiDto>.Tamam(TakvimOlustur(hayvan));
    }

    // MCP aracı hayvanın adıyla çağırır ("Pamuk'un aşısı ne zaman?")
    public async Task<IslemSonucu<AsiTakvimiDto>> AsiTakvimiGetirAsync(string hayvanAdi, string kullaniciId)
    {
        var ad = hayvanAdi.Trim().ToLowerInvariant();

        var hayvan = await _db.EvcilHayvanlar
            .Include(e => e.AsiKayitlari)
            .FirstOrDefaultAsync(e => e.SahipId == kullaniciId && e.Ad.ToLower() == ad);

        if (hayvan == null)
            return IslemSonucu<AsiTakvimiDto>.Hata($"'{hayvanAdi}' adında bir evcil hayvanınız bulunamadı.");

        return IslemSonucu<AsiTakvimiDto>.Tamam(TakvimOlustur(hayvan));
    }

    private static AsiTakvimiDto TakvimOlustur(Models.Entities.EvcilHayvan hayvan)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Now);

        var kayitlar = hayvan.AsiKayitlari
            .Select(a => new AsiKaydiDto
            {
                Id = a.Id,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih,
                SonrakiDozTarihi = a.SonrakiDozTarihi
            })
            .ToList();

        return new AsiTakvimiDto
        {
            EvcilHayvanId = hayvan.Id,
            EvcilHayvanAdi = hayvan.Ad,
            YapilanAsilar = kayitlar.OrderByDescending(a => a.YapildigiTarih).ToList(),
            // Sonraki doz tarihi bugünden sonra olanlar, en yakını başta
            YaklasanAsilar = kayitlar
                .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value >= bugun)
                .OrderBy(a => a.SonrakiDozTarihi)
                .ToList()
        };
    }
}
