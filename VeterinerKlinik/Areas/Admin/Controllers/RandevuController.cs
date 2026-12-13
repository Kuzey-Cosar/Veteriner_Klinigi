using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.Entities;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Areas.Admin.Controllers;

// Admin tüm randevuları görür, filtreler, onaylar/reddeder ve silebilir
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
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

    // Filtreler: durum, tarih, hekim (hepsi isteğe bağlı)
    public async Task<IActionResult> Index(RandevuDurumu? durum, DateOnly? tarih, int? veterinerId)
    {
        ViewBag.Durum = durum;
        ViewBag.Tarih = tarih;
        ViewBag.VeterinerId = veterinerId;
        ViewBag.Veterinerler = await _db.Veterinerler.OrderBy(v => v.Ad).ToListAsync();

        var randevular = await _randevuServisi.RandevulariFiltreleAsync(durum, tarih, veterinerId);
        return View(randevular);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id, string? returnUrl)
    {
        var sonuc = await _randevuServisi.OnaylaAsync(id, KullaniciId, adminMi: true);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return GeriDon(returnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id, string? neden, string? returnUrl)
    {
        var sonuc = await _randevuServisi.ReddetAsync(id, KullaniciId, adminMi: true, Kisalt(neden));
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return GeriDon(returnUrl);
    }

    public async Task<IActionResult> Sil(int id)
    {
        var randevu = await _db.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(e => e!.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
            return NotFound();
        return View(randevu);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var randevu = await _db.Randevular.FindAsync(id);
        if (randevu == null)
            return NotFound();

        _db.Randevular.Remove(randevu);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Randevu kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Filtreli listeye geri dönmek için (sadece site içi adres kabul edilir)
    private IActionResult GeriDon(string? returnUrl)
        => !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Index));

    private static string? Kisalt(string? metin)
        => string.IsNullOrWhiteSpace(metin) ? null : metin.Trim()[..Math.Min(metin.Trim().Length, 250)];
}
