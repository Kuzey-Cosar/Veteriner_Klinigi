using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.Dtos;
using VeterinerKlinik.Models.Entities;

namespace VeterinerKlinik.Services;

// Randevu ile ilgili bütün iş kuralları burada.
// MVC controller'ları, REST API ve MCP araçları hep bu sınıfı kullanır.
public class RandevuServisi
{
    // Randevu başlangıçları 15 dakikalık adımlarla önerilir
    private const int SaatAdimiDakika = 15;

    private readonly UygulamaDbContext _db;

    public RandevuServisi(UygulamaDbContext db)
    {
        _db = db;
    }

    // Çakışma kontrolünde sadece bu durumdaki randevular dolu sayılır
    private static readonly RandevuDurumu[] AktifDurumlar = { RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi };

    // ---------------------------------------------------------------
    // Uygun saatler: seçilen gün, seçilen hizmeti verebilen hekimlerin boş saatleri
    // ---------------------------------------------------------------
    public async Task<IslemSonucu<List<UygunSaatDto>>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih, int? veterinerId = null)
    {
        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null)
            return IslemSonucu<List<UygunSaatDto>>.Hata("Hizmet bulunamadı.");

        if (tarih < DateOnly.FromDateTime(DateTime.Now))
            return IslemSonucu<List<UygunSaatDto>>.Hata("Geçmiş bir tarih için randevu alınamaz.");

        // Bu hizmeti veren hekimler ve o güne ait müsaitlik aralıkları
        var sorgu = _db.Veterinerler
            .Include(v => v.MusaitlikSaatleri)
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));

        if (veterinerId.HasValue)
            sorgu = sorgu.Where(v => v.Id == veterinerId.Value);

        var hekimler = await sorgu.ToListAsync();

        // O günkü dolu randevuları tek sorguda çekiyoruz
        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBasi.AddDays(1);
        var hekimIdleri = hekimler.Select(h => h.Id).ToList();

        var doluRandevular = await _db.Randevular
            .Where(r => hekimIdleri.Contains(r.VeterinerId)
                        && r.Baslangic >= gunBasi && r.Baslangic < gunSonu
                        && AktifDurumlar.Contains(r.Durum))
            .ToListAsync();

        var sonuc = new List<UygunSaatDto>();

        foreach (var hekim in hekimler)
        {
            var dto = new UygunSaatDto { VeterinerId = hekim.Id, VeterinerAdi = hekim.TamAd };
            var hekiminRandevulari = doluRandevular.Where(r => r.VeterinerId == hekim.Id).ToList();

            foreach (var aralik in hekim.MusaitlikSaatleri.Where(m => m.Gun == tarih.DayOfWeek).OrderBy(m => m.Baslangic))
            {
                var baslangic = tarih.ToDateTime(aralik.Baslangic);
                var aralikSonu = tarih.ToDateTime(aralik.Bitis);

                // Hizmet süresi aralığın dışına taşmayacak şekilde 15'er dakika ilerle
                while (baslangic.AddMinutes(hizmet.SureDakika) <= aralikSonu)
                {
                    var bitis = baslangic.AddMinutes(hizmet.SureDakika);

                    if (baslangic > DateTime.Now && !CakisiyorMu(hekiminRandevulari, baslangic, bitis))
                        dto.Saatler.Add(baslangic.ToString("HH:mm"));

                    baslangic = baslangic.AddMinutes(SaatAdimiDakika);
                }
            }

            if (dto.Saatler.Count > 0)
                sonuc.Add(dto);
        }

        return IslemSonucu<List<UygunSaatDto>>.Tamam(sonuc);
    }

    // ---------------------------------------------------------------
    // Randevu oluşturma (üye). Randevu "Bekliyor" durumunda oluşur.
    // ---------------------------------------------------------------
    public async Task<IslemSonucu<Randevu>> RandevuOlusturAsync(RandevuOlusturDto istek, string kullaniciId)
    {
        // Hayvan bu kullanıcıya ait olmalı (başkasının hayvanına randevu alınamaz)
        var hayvan = await _db.EvcilHayvanlar
            .FirstOrDefaultAsync(e => e.Id == istek.EvcilHayvanId && e.SahipId == kullaniciId);
        if (hayvan == null)
            return IslemSonucu<Randevu>.Hata("Evcil hayvan bulunamadı.");

        var hizmet = await _db.Hizmetler.FindAsync(istek.HizmetId);
        if (hizmet == null)
            return IslemSonucu<Randevu>.Hata("Hizmet bulunamadı.");

        var hekim = await _db.Veterinerler
            .Include(v => v.MusaitlikSaatleri)
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == istek.VeterinerId);
        if (hekim == null)
            return IslemSonucu<Randevu>.Hata("Veteriner bulunamadı.");

        if (!hekim.Hizmetler.Any(h => h.Id == hizmet.Id))
            return IslemSonucu<Randevu>.Hata($"{hekim.TamAd} '{hizmet.Ad}' hizmetini vermiyor.");

        var hata = await UygunlukKontrolEtAsync(hekim, istek.Baslangic, hizmet.SureDakika);
        if (hata != null)
            return IslemSonucu<Randevu>.Hata(hata);

        var randevu = new Randevu
        {
            EvcilHayvanId = hayvan.Id,
            HizmetId = hizmet.Id,
            VeterinerId = hekim.Id,
            Baslangic = istek.Baslangic,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            OlusturulmaZamani = DateTime.Now
        };

        _db.Randevular.Add(randevu);
        await _db.SaveChangesAsync();

        return IslemSonucu<Randevu>.Tamam(randevu, "Randevu talebiniz alındı, onay bekliyor.");
    }

    // Hekim o saatte çalışıyor mu ve başka randevusu var mı?
    // Sorun varsa nedenini döndürür, yoksa null döner.
    private async Task<string?> UygunlukKontrolEtAsync(Veteriner hekim, DateTime baslangic, int sureDakika)
    {
        var bitis = baslangic.AddMinutes(sureDakika);

        if (baslangic <= DateTime.Now)
            return "Geçmiş bir saate randevu alınamaz.";

        var tarih = DateOnly.FromDateTime(baslangic);
        var basSaat = TimeOnly.FromDateTime(baslangic);
        var bitSaat = TimeOnly.FromDateTime(bitis);

        // Hizmetin tamamı tek bir müsaitlik aralığına sığmalı
        var musait = hekim.MusaitlikSaatleri.Any(m =>
            m.Gun == tarih.DayOfWeek && m.Baslangic <= basSaat && bitSaat <= m.Bitis && bitis.Date == baslangic.Date);
        if (!musait)
            return $"{hekim.TamAd} {baslangic:dd.MM.yyyy HH:mm} - {bitis:HH:mm} arasında çalışmıyor.";

        var gunBasi = baslangic.Date;
        var gunSonu = gunBasi.AddDays(1);
        var oGunkuRandevular = await _db.Randevular
            .Where(r => r.VeterinerId == hekim.Id
                        && r.Baslangic >= gunBasi && r.Baslangic < gunSonu
                        && AktifDurumlar.Contains(r.Durum))
            .ToListAsync();

        var cakisan = oGunkuRandevular.FirstOrDefault(r => r.Baslangic < bitis && baslangic < r.Bitis);
        if (cakisan != null)
            return $"{hekim.TamAd} bu saatte dolu ({cakisan.Baslangic:HH:mm} - {cakisan.Bitis:HH:mm} arası başka bir randevusu var).";

        return null;
    }

    // İki zaman aralığı çakışıyor mu? [a, b) ile [c, d) çakışır <=> a < d ve c < b
    private static bool CakisiyorMu(List<Randevu> randevular, DateTime baslangic, DateTime bitis)
        => randevular.Any(r => r.Baslangic < bitis && baslangic < r.Bitis);

    // ---------------------------------------------------------------
    // Onay / Red / Tamamlama / İptal
    // ---------------------------------------------------------------

    // Admin her randevuyu, veteriner sadece kendi randevusunu yönetebilir
    private async Task<Randevu?> YonetilebilirRandevuGetirAsync(int randevuId, string kullaniciId, bool adminMi)
    {
        var randevu = await _db.Randevular
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        if (randevu == null)
            return null;

        if (!adminMi && randevu.Veteriner?.KullaniciId != kullaniciId)
            return null;

        return randevu;
    }

    public async Task<IslemSonucu<Randevu>> OnaylaAsync(int randevuId, string kullaniciId, bool adminMi)
    {
        var randevu = await YonetilebilirRandevuGetirAsync(randevuId, kullaniciId, adminMi);
        if (randevu == null)
            return IslemSonucu<Randevu>.Hata("Randevu bulunamadı.");

        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return IslemSonucu<Randevu>.Hata("Sadece bekleyen randevular onaylanabilir.");

        randevu.Durum = RandevuDurumu.Onaylandi;
        await _db.SaveChangesAsync();
        return IslemSonucu<Randevu>.Tamam(randevu, "Randevu onaylandı.");
    }

    public async Task<IslemSonucu<Randevu>> ReddetAsync(int randevuId, string kullaniciId, bool adminMi, string? neden)
    {
        var randevu = await YonetilebilirRandevuGetirAsync(randevuId, kullaniciId, adminMi);
        if (randevu == null)
            return IslemSonucu<Randevu>.Hata("Randevu bulunamadı.");

        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return IslemSonucu<Randevu>.Hata("Sadece bekleyen randevular reddedilebilir.");

        randevu.Durum = RandevuDurumu.Reddedildi;
        randevu.RedNedeni = neden;
        await _db.SaveChangesAsync();
        return IslemSonucu<Randevu>.Tamam(randevu, "Randevu reddedildi.");
    }

    // Muayene bitince hekim notunu girer ve randevu "Tamamlandı" olur
    public async Task<IslemSonucu<Randevu>> TamamlaAsync(int randevuId, string kullaniciId, bool adminMi, string muayeneNotu)
    {
        var randevu = await YonetilebilirRandevuGetirAsync(randevuId, kullaniciId, adminMi);
        if (randevu == null)
            return IslemSonucu<Randevu>.Hata("Randevu bulunamadı.");

        if (randevu.Durum != RandevuDurumu.Onaylandi && randevu.Durum != RandevuDurumu.Tamamlandi)
            return IslemSonucu<Randevu>.Hata("Muayene notu sadece onaylanmış randevulara girilebilir.");

        // Henüz günü gelmemiş randevuya muayene notu girilemez
        if (randevu.Baslangic.Date > DateTime.Today)
            return IslemSonucu<Randevu>.Hata("Muayene notu randevu günü veya sonrasında girilebilir.");

        if (string.IsNullOrWhiteSpace(muayeneNotu))
            return IslemSonucu<Randevu>.Hata("Muayene notu boş olamaz.");

        randevu.MuayeneNotu = muayeneNotu.Trim();
        randevu.Durum = RandevuDurumu.Tamamlandi;
        await _db.SaveChangesAsync();
        return IslemSonucu<Randevu>.Tamam(randevu, "Muayene notu kaydedildi.");
    }

    // Üye kendi randevusunu, başlamadan önce iptal edebilir
    public async Task<IslemSonucu<Randevu>> IptalEtAsync(int randevuId, string kullaniciId)
    {
        var randevu = await _db.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == randevuId && r.EvcilHayvan!.SahipId == kullaniciId);

        if (randevu == null)
            return IslemSonucu<Randevu>.Hata("Randevu bulunamadı.");

        if (!AktifDurumlar.Contains(randevu.Durum))
            return IslemSonucu<Randevu>.Hata("Bu randevu iptal edilemez.");

        if (randevu.Baslangic <= DateTime.Now)
            return IslemSonucu<Randevu>.Hata("Geçmiş randevu iptal edilemez.");

        randevu.Durum = RandevuDurumu.IptalEdildi;
        await _db.SaveChangesAsync();
        return IslemSonucu<Randevu>.Tamam(randevu, "Randevu iptal edildi.");
    }

    // ---------------------------------------------------------------
    // Listeleme
    // ---------------------------------------------------------------

    // Admin ve veteriner panelleri için filtreli randevu listesi (LINQ ile).
    // veterinerKullaniciId doluysa sadece o hekimin randevuları gelir.
    public async Task<List<Randevu>> RandevulariFiltreleAsync(RandevuDurumu? durum, DateOnly? tarih,
        int? veterinerId, string? veterinerKullaniciId = null)
    {
        var sorgu = _db.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(e => e!.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .AsQueryable();

        if (veterinerKullaniciId != null)
            sorgu = sorgu.Where(r => r.Veteriner!.KullaniciId == veterinerKullaniciId);

        if (durum.HasValue)
            sorgu = sorgu.Where(r => r.Durum == durum.Value);

        if (tarih.HasValue)
        {
            var gunBasi = tarih.Value.ToDateTime(TimeOnly.MinValue);
            var gunSonu = gunBasi.AddDays(1);
            sorgu = sorgu.Where(r => r.Baslangic >= gunBasi && r.Baslangic < gunSonu);
        }

        if (veterinerId.HasValue)
            sorgu = sorgu.Where(r => r.VeterinerId == veterinerId.Value);

        return await sorgu.OrderBy(r => r.Baslangic).ToListAsync();
    }

    // Üyenin tüm hayvanlarının randevuları (en yeni üstte)
    public async Task<List<RandevuDto>> UyeRandevulariAsync(string kullaniciId)
    {
        return await _db.Randevular
            .Where(r => r.EvcilHayvan!.SahipId == kullaniciId)
            .OrderByDescending(r => r.Baslangic)
            .Select(r => new RandevuDto
            {
                Id = r.Id,
                EvcilHayvan = r.EvcilHayvan!.Ad,
                Hizmet = r.Hizmet!.Ad,
                Veteriner = r.Veteriner!.Ad + " " + r.Veteriner.Soyad,
                Baslangic = r.Baslangic,
                SureDakika = r.SureDakika,
                Ucret = r.Ucret,
                Durum = r.Durum.ToString(),
                RedNedeni = r.RedNedeni,
                MuayeneNotu = r.MuayeneNotu
            })
            .ToListAsync();
    }
}
