using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.Dtos;
using VeterinerKlinik.Models.Entities;
using VeterinerKlinik.Models.ViewModels;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers;

// Üyenin randevu alması, randevularını görmesi ve iptal etmesi.
// Kuralların hepsi RandevuServisi'nde; controller sadece servisi çağırıyor.
[Authorize(Roles = Roller.Uye)]
public class RandevuController : Controller
{
    private readonly UygulamaDbContext _db;
    private readonly UserManager<Kullanici> _userManager;
    private readonly RandevuServisi _randevuServisi;

    public RandevuController(UygulamaDbContext db, UserManager<Kullanici> userManager, RandevuServisi randevuServisi)
    {
        _db = db;
        _userManager = userManager;
        _randevuServisi = randevuServisi;
    }

    private string KullaniciId => _userManager.GetUserId(User)!;

    // Randevularım
    public async Task<IActionResult> Index()
    {
        var randevular = await _randevuServisi.UyeRandevulariAsync(KullaniciId);
        return View(randevular);
    }

    // ---------------- Randevu al ----------------

    public async Task<IActionResult> Al(int? hayvanId)
    {
        var model = new RandevuAlViewModel
        {
            EvcilHayvanId = hayvanId,
            Tarih = DateOnly.FromDateTime(DateTime.Today.AddDays(1))
        };
        await ListeleriDoldur(model);

        if (!model.Hayvanlarim.Any())
        {
            TempData["Hata"] = "Randevu alabilmek için önce evcil hayvanınızı eklemelisiniz.";
            return RedirectToAction("Ekle", "EvcilHayvan");
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Al(RandevuAlViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await ListeleriDoldur(model);
            return View(model);
        }

        var saat = TimeOnly.ParseExact(model.Saat!, "HH:mm");
        var istek = new RandevuOlusturDto
        {
            EvcilHayvanId = model.EvcilHayvanId!.Value,
            HizmetId = model.HizmetId!.Value,
            VeterinerId = model.VeterinerId!.Value,
            Baslangic = model.Tarih!.Value.ToDateTime(saat)
        };

        // Çakışma, müsaitlik, sahiplik kontrollerinin hepsi serviste
        var sonuc = await _randevuServisi.RandevuOlusturAsync(istek, KullaniciId);
        if (!sonuc.Basarili)
        {
            // Örn: "Ayşe Yılmaz bu saatte dolu (10:00 - 10:20 arası başka bir randevusu var)."
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            model.VeterinerId = null;
            model.Saat = null;
            await ListeleriDoldur(model);
            return View(model);
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    // jQuery ile çağrılıyor: seçilen hizmet ve tarih için boş hekim/saatleri JSON döner
    [HttpGet]
    public async Task<IActionResult> UygunSaatler(int hizmetId, DateOnly tarih)
    {
        var sonuc = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, tarih);
        if (!sonuc.Basarili)
            return BadRequest(new { mesaj = sonuc.Mesaj });

        return Json(sonuc.Veri);
    }

    // ---------------- İptal ----------------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await _randevuServisi.IptalEtAsync(id, KullaniciId);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    private async Task ListeleriDoldur(RandevuAlViewModel model)
    {
        model.Hayvanlarim = await _db.EvcilHayvanlar
            .Where(e => e.SahipId == KullaniciId)
            .OrderBy(e => e.Ad)
            .ToListAsync();

        // Sadece en az bir hekimin verdiği hizmetler listelensin
        model.Hizmetler = await _db.Hizmetler
            .Where(h => h.Veterinerler.Any())
            .OrderBy(h => h.Ad)
            .ToListAsync();
    }
}
