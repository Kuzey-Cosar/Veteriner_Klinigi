using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.Entities;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers;

[Authorize(Roles = Roller.Veteriner)]
public class VeterinerPaneliController : Controller
{
    private readonly UygulamaDbContext _db;
    private readonly UserManager<Kullanici> _userManager;
    private readonly RandevuServisi _randevuServisi;

    public VeterinerPaneliController(UygulamaDbContext db, UserManager<Kullanici> userManager,
        RandevuServisi randevuServisi)
    {
        _db = db;
        _userManager = userManager;
        _randevuServisi = randevuServisi;
    }

    private string KullaniciId => _userManager.GetUserId(User)!;

    public async Task<IActionResult> Index()
    {
        var hekim = await _db.Veterinerler.FirstOrDefaultAsync(v => v.KullaniciId == KullaniciId);
        if (hekim == null)
        {
            TempData["Hata"] = "Hesabınıza bağlı bir hekim kaydı bulunamadı. Lütfen yönetici ile görüşün.";
            return RedirectToAction("Index", "Home");
        }
        ViewBag.Hekim = hekim;

        var hepsi = await _randevuServisi.RandevulariFiltreleAsync(null, null, null, KullaniciId);
        return View(hepsi);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id)
    {
        var sonuc = await _randevuServisi.OnaylaAsync(id, KullaniciId, adminMi: false);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id, string? neden)
    {
        neden = string.IsNullOrWhiteSpace(neden) ? null : neden.Trim()[..Math.Min(neden.Trim().Length, 250)];
        var sonuc = await _randevuServisi.ReddetAsync(id, KullaniciId, adminMi: false, neden);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Muayene(int id)
    {
        var randevu = await BenimRandevumAsync(id);
        if (randevu == null)
            return NotFound();

        await HastaBilgileriniDoldur(randevu);
        return View(randevu);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Muayene(int id, string? muayeneNotu)
    {
        var sonuc = await _randevuServisi.TamamlaAsync(id, KullaniciId, adminMi: false, muayeneNotu ?? string.Empty);
        if (!sonuc.Basarili)
        {
            var randevu = await BenimRandevumAsync(id);
            if (randevu == null)
                return NotFound();

            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            randevu.MuayeneNotu = muayeneNotu;
            await HastaBilgileriniDoldur(randevu);
            return View(randevu);
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    private Task<Randevu?> BenimRandevumAsync(int id)
        => _db.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(e => e!.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == id && r.Veteriner!.KullaniciId == KullaniciId);

    private async Task HastaBilgileriniDoldur(Randevu randevu)
    {
        ViewBag.Asilar = await _db.AsiKayitlari
            .Where(a => a.EvcilHayvanId == randevu.EvcilHayvanId)
            .OrderByDescending(a => a.YapildigiTarih)
            .ToListAsync();

        ViewBag.OncekiMuayeneler = await _db.Randevular
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .Where(r => r.EvcilHayvanId == randevu.EvcilHayvanId && r.Id != randevu.Id
                        && r.Durum == RandevuDurumu.Tamamlandi)
            .OrderByDescending(r => r.Baslangic)
            .ToListAsync();
    }
}
