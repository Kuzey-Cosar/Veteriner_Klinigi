using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.Dtos;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Mcp;

// Yapay zekâ asistanının çağırabileceği araçlar.
// - İş kuralları MVC ve REST API ile aynı servislerde (RandevuServisi, AsiServisi).
// - ClaimsPrincipal parametresini MCP SDK'sı doldurur (token sahibi kullanıcı).
//   Bu parametre asistana gösterilmez; asistan başka birinin verisini isteyemez.
[McpServerToolType]
public class KlinikAraclari
{
    private static readonly JsonSerializerOptions JsonAyarlari = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping   // Türkçe karakterler bozulmasın
    };

    private readonly UygulamaDbContext _db;
    private readonly RandevuServisi _randevuServisi;
    private readonly AsiServisi _asiServisi;

    public KlinikAraclari(UygulamaDbContext db, RandevuServisi randevuServisi, AsiServisi asiServisi)
    {
        _db = db;
        _randevuServisi = randevuServisi;
        _asiServisi = asiServisi;
    }

    private static string KullaniciId(ClaimsPrincipal? kullanici)
        => kullanici?.FindFirstValue(ClaimTypes.NameIdentifier)
           ?? throw new UnauthorizedAccessException("Kimlik doğrulanamadı.");

    private static string Json(object nesne) => JsonSerializer.Serialize(nesne, JsonAyarlari);

    // ------------------------------------------------------------------
    // 1) uygun_saatler (okuma)
    // ------------------------------------------------------------------
    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Belirtilen gün, seçilen hizmet için boş olan veteriner hekimleri ve başlangıç saatlerini listeler. " +
                 "Hizmet numarasını bilmiyorsan önce hizmetleri_listele aracını çağır.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet numarası (hizmetleri_listele aracından)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde. Örn: 2026-12-21")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return "Tarih yyyy-MM-dd biçiminde olmalı (örn: 2026-12-21).";

        var sonuc = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, gun);
        if (!sonuc.Basarili)
            return sonuc.Mesaj;

        if (sonuc.Veri!.Count == 0)
            return $"{gun:dd.MM.yyyy} tarihinde bu hizmet için boş saat yok.";

        return Json(new { tarih = gun.ToString("yyyy-MM-dd"), hekimler = sonuc.Veri });
    }

    // ------------------------------------------------------------------
    // 2) asi_takvimi (okuma)
    // ------------------------------------------------------------------
    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Kullanıcının evcil hayvanının yapılmış ve yaklaşan aşılarını döner. " +
                 "Örn: 'Pamuk'un bir sonraki aşısı ne zaman?' sorusu için kullanılır.")]
    public async Task<string> AsiTakvimi(
        ClaimsPrincipal? kullanici,
        [Description("Evcil hayvanın adı, örn: Pamuk")] string hayvanAdi)
    {
        // Sadece token sahibinin hayvanları arasında arama yapılır
        var sonuc = await _asiServisi.AsiTakvimiGetirAsync(hayvanAdi, KullaniciId(kullanici));
        if (!sonuc.Basarili)
            return sonuc.Mesaj;

        return Json(sonuc.Veri!);
    }

    // ------------------------------------------------------------------
    // 3) randevu_olustur (YAZMA)
    // ------------------------------------------------------------------
    [McpServerTool(Name = "randevu_olustur", Destructive = false)]
    [Description("Kullanıcının evcil hayvanı için 'Bekliyor' durumunda randevu talebi oluşturur. " +
                 "Saat dolu, hekim o saatte çalışmıyor veya hizmeti vermiyorsa nedenini açıklar. " +
                 "Önce uygun_saatler ile boş saatleri kontrol etmen önerilir.")]
    public async Task<string> RandevuOlustur(
        ClaimsPrincipal? kullanici,
        [Description("Evcil hayvanın adı, örn: Pamuk")] string hayvanAdi,
        [Description("Hizmet numarası")] int hizmetId,
        [Description("Veteriner hekim numarası (uygun_saatler sonucundaki veterinerId)")] int veterinerId,
        [Description("Tarih, yyyy-MM-dd biçiminde")] string tarih,
        [Description("Başlangıç saati, HH:mm biçiminde. Örn: 10:15")] string saat)
    {
        var kullaniciId = KullaniciId(kullanici);

        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return "Randevu oluşturulamadı: tarih yyyy-MM-dd biçiminde olmalı.";
        if (!TimeOnly.TryParseExact(saat, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var baslangicSaati))
            return "Randevu oluşturulamadı: saat HH:mm biçiminde olmalı.";

        var ad = hayvanAdi.Trim().ToLowerInvariant();
        var hayvan = await _db.EvcilHayvanlar
            .FirstOrDefaultAsync(e => e.SahipId == kullaniciId && e.Ad.ToLower() == ad);
        if (hayvan == null)
            return $"Randevu oluşturulamadı: '{hayvanAdi}' adında bir evcil hayvanınız yok.";

        // Çakışma, müsaitlik ve hizmet kontrolleri MVC ile aynı servis metodunda
        var sonuc = await _randevuServisi.RandevuOlusturAsync(new RandevuOlusturDto
        {
            EvcilHayvanId = hayvan.Id,
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            Baslangic = gun.ToDateTime(baslangicSaati)
        }, kullaniciId);

        if (!sonuc.Basarili)
            return "Randevu oluşturulamadı: " + sonuc.Mesaj;

        var r = sonuc.Veri!;
        return Json(new
        {
            mesaj = sonuc.Mesaj,
            randevuId = r.Id,
            hayvan = hayvan.Ad,
            baslangic = r.Baslangic.ToString("yyyy-MM-dd HH:mm"),
            bitis = r.Bitis.ToString("HH:mm"),
            ucret = r.Ucret,
            durum = "Bekliyor"
        });
    }

    // ------------------------------------------------------------------
    // Yardımcı araçlar (asistanın id'leri bulabilmesi için)
    // ------------------------------------------------------------------
    [McpServerTool(Name = "hizmetleri_listele", ReadOnly = true)]
    [Description("Klinikteki hizmetleri numarası, süresi ve ücretiyle listeler.")]
    public async Task<string> HizmetleriListele()
    {
        var hizmetler = await _db.Hizmetler
            .OrderBy(h => h.Ad)
            .Select(h => new { hizmetId = h.Id, h.Ad, sureDakika = h.SureDakika, ucret = h.Ucret })
            .ToListAsync();
        return Json(hizmetler);
    }

    [McpServerTool(Name = "hayvanlarim", ReadOnly = true)]
    [Description("Kullanıcının kayıtlı evcil hayvanlarını listeler.")]
    public async Task<string> Hayvanlarim(ClaimsPrincipal? kullanici)
    {
        var kullaniciId = KullaniciId(kullanici);
        var hayvanlar = await _db.EvcilHayvanlar
            .Where(e => e.SahipId == kullaniciId)
            .OrderBy(e => e.Ad)
            .Select(e => new { e.Ad, e.Tur, e.Irk, dogumTarihi = e.DogumTarihi.ToString(), kilo = e.Kilo })
            .ToListAsync();
        return Json(hayvanlar);
    }

    [McpServerTool(Name = "randevularim", ReadOnly = true)]
    [Description("Kullanıcının tüm randevularını durumlarıyla birlikte listeler.")]
    public async Task<string> Randevularim(ClaimsPrincipal? kullanici)
    {
        var liste = await _randevuServisi.UyeRandevulariAsync(KullaniciId(kullanici));
        return Json(liste.Select(r => new
        {
            r.Id,
            r.EvcilHayvan,
            r.Hizmet,
            r.Veteriner,
            baslangic = r.Baslangic.ToString("yyyy-MM-dd HH:mm"),
            durum = DurumGorunumu.Metin(DurumGorunumu.Coz(r.Durum)),
            r.RedNedeni,
            r.MuayeneNotu
        }));
    }
}
