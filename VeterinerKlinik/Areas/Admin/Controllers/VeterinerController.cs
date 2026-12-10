using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.Entities;
using VeterinerKlinik.Models.ViewModels;

namespace VeterinerKlinik.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class VeterinerController : Controller
{
    private readonly UygulamaDbContext _db;
    private readonly UserManager<Kullanici> _userManager;

    public VeterinerController(UygulamaDbContext db, UserManager<Kullanici> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var hekimler = await _db.Veterinerler
            .Include(v => v.Kullanici)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.MusaitlikSaatleri)
            .OrderBy(v => v.Ad).ThenBy(v => v.Soyad)
            .ToListAsync();
        return View(hekimler);
    }

    // ---------------- Ekle ----------------

    public async Task<IActionResult> Ekle()
    {
        var model = new VeterinerFormViewModel();
        await ListeleriDoldur(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(VeterinerFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Sifre))
            ModelState.AddModelError(nameof(model.Sifre), "Yeni hekim için şifre zorunludur.");

        if (await _userManager.FindByEmailAsync(model.Email) != null)
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta ile kayıtlı bir hesap zaten var.");

        if (!ModelState.IsValid)
        {
            await ListeleriDoldur(model);
            return View(model);
        }

        // 1) Hekimin giriş yapacağı hesap
        var hesap = new Kullanici
        {
            UserName = model.Email,
            Email = model.Email,
            EmailConfirmed = true,
            AdSoyad = $"{model.Ad} {model.Soyad}",
            PhoneNumber = model.Telefon
        };

        var sonuc = await _userManager.CreateAsync(hesap, model.Sifre!);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);
            await ListeleriDoldur(model);
            return View(model);
        }
        await _userManager.AddToRoleAsync(hesap, Roller.Veteriner);

        // 2) Hekim kaydı ve seçilen uzmanlık/hizmetler
        var hekim = new Veteriner
        {
            Ad = model.Ad,
            Soyad = model.Soyad,
            Telefon = model.Telefon,
            KullaniciId = hesap.Id,
            Uzmanliklar = await _db.Uzmanliklar.Where(u => model.SeciliUzmanliklar.Contains(u.Id)).ToListAsync(),
            Hizmetler = await _db.Hizmetler.Where(h => model.SeciliHizmetler.Contains(h.Id)).ToListAsync()
        };

        _db.Veterinerler.Add(hekim);
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"{hekim.TamAd} eklendi. Şimdi çalışma saatlerini tanımlayın.";
        return RedirectToAction(nameof(Musaitlik), new { id = hekim.Id });
    }

    // ---------------- Düzenle ----------------

    public async Task<IActionResult> Duzenle(int id)
    {
        var hekim = await _db.Veterinerler
            .Include(v => v.Kullanici)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (hekim == null)
            return NotFound();

        var model = new VeterinerFormViewModel
        {
            Id = hekim.Id,
            Ad = hekim.Ad,
            Soyad = hekim.Soyad,
            Telefon = hekim.Telefon,
            Email = hekim.Kullanici?.Email ?? string.Empty,
            SeciliUzmanliklar = hekim.Uzmanliklar.Select(u => u.Id).ToList(),
            SeciliHizmetler = hekim.Hizmetler.Select(h => h.Id).ToList()
        };
        await ListeleriDoldur(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, VeterinerFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        var hekim = await _db.Veterinerler
            .Include(v => v.Kullanici)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (hekim == null)
            return NotFound();

        var ayniEmail = await _userManager.FindByEmailAsync(model.Email);
        if (ayniEmail != null && ayniEmail.Id != hekim.KullaniciId)
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta başka bir hesapta kullanılıyor.");

        if (!ModelState.IsValid)
        {
            await ListeleriDoldur(model);
            return View(model);
        }

        hekim.Ad = model.Ad;
        hekim.Soyad = model.Soyad;
        hekim.Telefon = model.Telefon;

        // Çoka çok ilişkileri baştan kuruyoruz: eski seçimler silinir, yeniler eklenir
        hekim.Uzmanliklar.Clear();
        foreach (var u in await _db.Uzmanliklar.Where(u => model.SeciliUzmanliklar.Contains(u.Id)).ToListAsync())
            hekim.Uzmanliklar.Add(u);

        hekim.Hizmetler.Clear();
        foreach (var h in await _db.Hizmetler.Where(h => model.SeciliHizmetler.Contains(h.Id)).ToListAsync())
            hekim.Hizmetler.Add(h);

        // Giriş hesabı: e-posta, ad ve (doluysa) şifre
        if (hekim.Kullanici != null)
        {
            var hesap = hekim.Kullanici;
            hesap.AdSoyad = $"{model.Ad} {model.Soyad}";
            hesap.PhoneNumber = model.Telefon;

            if (hesap.Email != model.Email)
            {
                await _userManager.SetEmailAsync(hesap, model.Email);
                await _userManager.SetUserNameAsync(hesap, model.Email);
            }

            if (!string.IsNullOrWhiteSpace(model.Sifre))
            {
                await _userManager.RemovePasswordAsync(hesap);
                await _userManager.AddPasswordAsync(hesap, model.Sifre);
            }

            await _userManager.UpdateAsync(hesap);
        }

        await _db.SaveChangesAsync();
        TempData["Basari"] = $"{hekim.TamAd} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------- Sil ----------------

    public async Task<IActionResult> Sil(int id)
    {
        var hekim = await _db.Veterinerler.Include(v => v.Kullanici).FirstOrDefaultAsync(v => v.Id == id);
        if (hekim == null)
            return NotFound();

        ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.VeterinerId == id);
        return View(hekim);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var hekim = await _db.Veterinerler.Include(v => v.Kullanici).FirstOrDefaultAsync(v => v.Id == id);
        if (hekim == null)
            return NotFound();

        if (await _db.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = "Randevusu bulunan hekim silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var hesap = hekim.Kullanici;

        // Müsaitlik saatleri ve ara tablo kayıtları cascade ile silinir
        _db.Veterinerler.Remove(hekim);
        await _db.SaveChangesAsync();

        // Hekimin giriş hesabını da kaldır
        if (hesap != null)
            await _userManager.DeleteAsync(hesap);

        TempData["Basari"] = $"{hekim.TamAd} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------- Müsaitlik saatleri ----------------

    public async Task<IActionResult> Musaitlik(int id)
    {
        var model = await MusaitlikModeliGetir(id);
        if (model == null)
            return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle(int id, [Bind(Prefix = "Yeni")] YeniMusaitlik yeni)
    {
        var model = await MusaitlikModeliGetir(id);
        if (model == null)
            return NotFound();

        if (yeni.Bitis <= yeni.Baslangic)
            ModelState.AddModelError("Yeni.Bitis", "Bitiş saati başlangıçtan sonra olmalıdır.");

        // Klinik çalışma saatleri dışına çıkılamaz
        if (model.Klinik != null && (yeni.Baslangic < model.Klinik.AcilisSaati || yeni.Bitis > model.Klinik.KapanisSaati))
            ModelState.AddModelError("Yeni.Baslangic",
                $"Saatler klinik çalışma saatleri ({model.Klinik.AcilisSaati:HH:mm} - {model.Klinik.KapanisSaati:HH:mm}) içinde olmalıdır.");

        // Aynı gün içinde başka bir aralıkla çakışmasın
        var cakisan = model.Saatler.FirstOrDefault(s => s.Gun == yeni.Gun && s.Baslangic < yeni.Bitis && yeni.Baslangic < s.Bitis);
        if (cakisan != null)
            ModelState.AddModelError("Yeni.Baslangic",
                $"{GunAdlari.Turkce(yeni.Gun)} günü {cakisan.Baslangic:HH:mm} - {cakisan.Bitis:HH:mm} aralığıyla çakışıyor.");

        if (!ModelState.IsValid)
        {
            model.Yeni = yeni;
            return View(nameof(Musaitlik), model);
        }

        _db.MusaitlikSaatleri.Add(new MusaitlikSaati
        {
            VeterinerId = id,
            Gun = yeni.Gun,
            Baslangic = yeni.Baslangic,
            Bitis = yeni.Bitis
        });
        await _db.SaveChangesAsync();

        TempData["Basari"] = "Çalışma aralığı eklendi.";
        return RedirectToAction(nameof(Musaitlik), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id, int saatId)
    {
        var saat = await _db.MusaitlikSaatleri.FirstOrDefaultAsync(m => m.Id == saatId && m.VeterinerId == id);
        if (saat == null)
            return NotFound();

        _db.MusaitlikSaatleri.Remove(saat);
        await _db.SaveChangesAsync();

        TempData["Basari"] = "Çalışma aralığı silindi. (Alınmış randevular etkilenmez.)";
        return RedirectToAction(nameof(Musaitlik), new { id });
    }

    // ---------------- Yardımcılar ----------------

    private async Task ListeleriDoldur(VeterinerFormViewModel model)
    {
        model.TumUzmanliklar = await _db.Uzmanliklar.OrderBy(u => u.Ad).ToListAsync();
        model.TumHizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
    }

    private async Task<MusaitlikViewModel?> MusaitlikModeliGetir(int id)
    {
        var hekim = await _db.Veterinerler.FindAsync(id);
        if (hekim == null)
            return null;

        var saatler = await _db.MusaitlikSaatleri.Where(m => m.VeterinerId == id).ToListAsync();

        return new MusaitlikViewModel
        {
            Veteriner = hekim,
            Klinik = await _db.Klinikler.FirstOrDefaultAsync(),
            Saatler = saatler.OrderBy(s => GunAdlari.Sira(s.Gun)).ThenBy(s => s.Baslangic).ToList()
        };
    }
}
