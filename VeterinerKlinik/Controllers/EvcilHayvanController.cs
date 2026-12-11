using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.Entities;
using VeterinerKlinik.Models.ViewModels;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers;

// Üyenin kendi evcil hayvanları ve aşı kayıtları.
// ÖNEMLİ: Her sorguda SahipId == giriş yapan kullanıcı kontrolü var.
// Adres çubuğunda id değiştirilse bile başkasının hayvanı bulunamaz (404 döner).
[Authorize(Roles = Roller.Uye)]
public class EvcilHayvanController : Controller
{
    private const long MaksFotografBoyutu = 2 * 1024 * 1024; // 2 MB
    private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };

    private readonly UygulamaDbContext _db;
    private readonly UserManager<Kullanici> _userManager;
    private readonly AsiServisi _asiServisi;
    private readonly IWebHostEnvironment _env;

    public EvcilHayvanController(UygulamaDbContext db, UserManager<Kullanici> userManager,
        AsiServisi asiServisi, IWebHostEnvironment env)
    {
        _db = db;
        _userManager = userManager;
        _asiServisi = asiServisi;
        _env = env;
    }

    private string KullaniciId => _userManager.GetUserId(User)!;

    // Sadece giriş yapan üyenin hayvanını getirir, başkasınınkini getirmez
    private Task<EvcilHayvan?> BenimHayvanimAsync(int id)
        => _db.EvcilHayvanlar.FirstOrDefaultAsync(e => e.Id == id && e.SahipId == KullaniciId);

    // ---------------- Hayvanlar ----------------

    public async Task<IActionResult> Index()
    {
        var hayvanlar = await _db.EvcilHayvanlar
            .Where(e => e.SahipId == KullaniciId)
            .Include(e => e.AsiKayitlari)
            .OrderBy(e => e.Ad)
            .ToListAsync();
        return View(hayvanlar);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var hayvan = await BenimHayvanimAsync(id);
        if (hayvan == null)
            return NotFound();

        // Aşı takvimi servis katmanından geliyor (API ve MCP de aynı metodu kullanacak)
        var takvim = await _asiServisi.AsiTakvimiGetirAsync(id, KullaniciId);
        ViewBag.Takvim = takvim.Veri;

        ViewBag.Randevular = await _db.Randevular
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .Where(r => r.EvcilHayvanId == id)
            .OrderByDescending(r => r.Baslangic)
            .ToListAsync();

        return View(hayvan);
    }

    public IActionResult Ekle() => View(new EvcilHayvanFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(EvcilHayvanFormViewModel model)
    {
        FormKontrol(model);
        if (!ModelState.IsValid)
            return View(model);

        var hayvan = new EvcilHayvan
        {
            Ad = model.Ad.Trim(),
            Tur = model.Tur,
            Irk = model.Irk,
            DogumTarihi = model.DogumTarihi!.Value,
            Kilo = model.Kilo!.Value,
            SahipId = KullaniciId   // sahibi formdan değil, oturumdan alınır
        };

        if (model.Fotograf != null)
            hayvan.FotografYolu = await FotografKaydetAsync(model.Fotograf);

        _db.EvcilHayvanlar.Add(hayvan);
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"{hayvan.Ad} kaydedildi.";
        return RedirectToAction(nameof(Detay), new { id = hayvan.Id });
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var hayvan = await BenimHayvanimAsync(id);
        if (hayvan == null)
            return NotFound();

        return View(new EvcilHayvanFormViewModel
        {
            Id = hayvan.Id,
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo,
            MevcutFotograf = hayvan.FotografYolu
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, EvcilHayvanFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        var hayvan = await BenimHayvanimAsync(id);
        if (hayvan == null)
            return NotFound();

        FormKontrol(model);
        if (!ModelState.IsValid)
        {
            model.MevcutFotograf = hayvan.FotografYolu;
            return View(model);
        }

        hayvan.Ad = model.Ad.Trim();
        hayvan.Tur = model.Tur;
        hayvan.Irk = model.Irk;
        hayvan.DogumTarihi = model.DogumTarihi!.Value;
        hayvan.Kilo = model.Kilo!.Value;

        if (model.Fotograf != null)
        {
            FotografSil(hayvan.FotografYolu);
            hayvan.FotografYolu = await FotografKaydetAsync(model.Fotograf);
        }

        await _db.SaveChangesAsync();
        TempData["Basari"] = $"{hayvan.Ad} güncellendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    public async Task<IActionResult> Sil(int id)
    {
        var hayvan = await BenimHayvanimAsync(id);
        if (hayvan == null)
            return NotFound();

        ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.EvcilHayvanId == id);
        return View(hayvan);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var hayvan = await BenimHayvanimAsync(id);
        if (hayvan == null)
            return NotFound();

        if (await _db.Randevular.AnyAsync(r => r.EvcilHayvanId == id))
        {
            TempData["Hata"] = "Randevu geçmişi olan hayvan silinemez.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        FotografSil(hayvan.FotografYolu);
        _db.EvcilHayvanlar.Remove(hayvan);   // aşı kayıtları cascade ile silinir
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"{hayvan.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------- Aşı kayıtları ----------------

    public async Task<IActionResult> AsiEkle(int id)
    {
        var hayvan = await BenimHayvanimAsync(id);
        if (hayvan == null)
            return NotFound();

        ViewBag.Hayvan = hayvan;
        return View("AsiForm", new AsiKaydi
        {
            EvcilHayvanId = id,
            YapildigiTarih = DateOnly.FromDateTime(DateTime.Today)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiEkle(int id, AsiKaydi asi)
    {
        var hayvan = await BenimHayvanimAsync(id);
        if (hayvan == null)
            return NotFound();

        AsiKontrol(asi, hayvan);
        if (!ModelState.IsValid)
        {
            ViewBag.Hayvan = hayvan;
            return View("AsiForm", asi);
        }

        _db.AsiKayitlari.Add(new AsiKaydi
        {
            EvcilHayvanId = hayvan.Id,   // formdaki değere güvenmiyoruz
            AsiAdi = asi.AsiAdi.Trim(),
            YapildigiTarih = asi.YapildigiTarih,
            SonrakiDozTarihi = asi.SonrakiDozTarihi
        });
        await _db.SaveChangesAsync();

        TempData["Basari"] = "Aşı kaydı eklendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    public async Task<IActionResult> AsiDuzenle(int id)
    {
        var asi = await BenimAsimAsync(id);
        if (asi == null)
            return NotFound();

        ViewBag.Hayvan = asi.EvcilHayvan;
        return View("AsiForm", asi);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiDuzenle(int id, AsiKaydi form)
    {
        var asi = await BenimAsimAsync(id);
        if (asi == null)
            return NotFound();

        AsiKontrol(form, asi.EvcilHayvan!);
        if (!ModelState.IsValid)
        {
            ViewBag.Hayvan = asi.EvcilHayvan;
            form.Id = id;
            form.EvcilHayvanId = asi.EvcilHayvanId;
            return View("AsiForm", form);
        }

        asi.AsiAdi = form.AsiAdi.Trim();
        asi.YapildigiTarih = form.YapildigiTarih;
        asi.SonrakiDozTarihi = form.SonrakiDozTarihi;
        await _db.SaveChangesAsync();

        TempData["Basari"] = "Aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Detay), new { id = asi.EvcilHayvanId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiSil(int id)
    {
        var asi = await BenimAsimAsync(id);
        if (asi == null)
            return NotFound();

        var hayvanId = asi.EvcilHayvanId;
        _db.AsiKayitlari.Remove(asi);
        await _db.SaveChangesAsync();

        TempData["Basari"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Detay), new { id = hayvanId });
    }

    // Aşı kaydı da hayvan üzerinden sahibine bağlı
    private Task<AsiKaydi?> BenimAsimAsync(int id)
        => _db.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvan!.SahipId == KullaniciId);

    // ---------------- Kontroller ----------------

    private void FormKontrol(EvcilHayvanFormViewModel model)
    {
        if (model.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(model.DogumTarihi), "Doğum tarihi gelecekte olamaz.");

        if (!EvcilHayvanFormViewModel.Turler.Contains(model.Tur))
            ModelState.AddModelError(nameof(model.Tur), "Geçerli bir tür seçiniz.");

        if (model.Fotograf != null)
        {
            var uzanti = Path.GetExtension(model.Fotograf.FileName).ToLowerInvariant();
            if (!IzinliUzantilar.Contains(uzanti))
                ModelState.AddModelError(nameof(model.Fotograf), "Sadece JPG, PNG veya WEBP yüklenebilir.");
            else if (model.Fotograf.Length > MaksFotografBoyutu)
                ModelState.AddModelError(nameof(model.Fotograf), "Fotoğraf en fazla 2 MB olabilir.");
        }
    }

    private void AsiKontrol(AsiKaydi asi, EvcilHayvan hayvan)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);

        if (asi.YapildigiTarih > bugun)
            ModelState.AddModelError(nameof(asi.YapildigiTarih), "Yapıldığı tarih gelecekte olamaz.");

        if (asi.YapildigiTarih < hayvan.DogumTarihi)
            ModelState.AddModelError(nameof(asi.YapildigiTarih), "Aşı tarihi hayvanın doğum tarihinden önce olamaz.");

        if (asi.SonrakiDozTarihi.HasValue && asi.SonrakiDozTarihi <= asi.YapildigiTarih)
            ModelState.AddModelError(nameof(asi.SonrakiDozTarihi), "Sonraki doz, yapıldığı tarihten sonra olmalıdır.");
    }

    // ---------------- Fotoğraf işlemleri ----------------

    // wwwroot/uploads/hayvanlar klasörüne rastgele isimle kaydeder
    private async Task<string> FotografKaydetAsync(IFormFile dosya)
    {
        var klasor = Path.Combine(_env.WebRootPath, "uploads", "hayvanlar");
        Directory.CreateDirectory(klasor);

        // Kullanıcının verdiği dosya adı kullanılmaz (güvenlik için)
        var dosyaAdi = $"{Guid.NewGuid()}{Path.GetExtension(dosya.FileName).ToLowerInvariant()}";
        using (var akis = new FileStream(Path.Combine(klasor, dosyaAdi), FileMode.Create))
        {
            await dosya.CopyToAsync(akis);
        }
        return $"/uploads/hayvanlar/{dosyaAdi}";
    }

    private void FotografSil(string? yol)
    {
        if (string.IsNullOrEmpty(yol))
            return;

        var tamYol = Path.Combine(_env.WebRootPath, yol.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(tamYol))
            System.IO.File.Delete(tamYol);
    }
}
