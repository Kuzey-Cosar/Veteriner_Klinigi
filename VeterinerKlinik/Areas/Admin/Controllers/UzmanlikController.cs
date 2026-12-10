using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.Entities;

namespace VeterinerKlinik.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class UzmanlikController : Controller
{
    private readonly UygulamaDbContext _db;

    public UzmanlikController(UygulamaDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var liste = await _db.Uzmanliklar
            .Include(u => u.Veterinerler)
            .OrderBy(u => u.Ad)
            .ToListAsync();
        return View(liste);
    }

    public IActionResult Ekle() => View(new Uzmanlik());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(Uzmanlik uzmanlik)
    {
        if (await _db.Uzmanliklar.AnyAsync(u => u.Ad == uzmanlik.Ad))
            ModelState.AddModelError(nameof(Uzmanlik.Ad), "Bu uzmanlık zaten tanımlı.");

        if (!ModelState.IsValid)
            return View(uzmanlik);

        _db.Uzmanliklar.Add(uzmanlik);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Uzmanlık alanı eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var uzmanlik = await _db.Uzmanliklar.FindAsync(id);
        if (uzmanlik == null)
            return NotFound();
        return View(uzmanlik);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, Uzmanlik uzmanlik)
    {
        if (id != uzmanlik.Id)
            return BadRequest();

        if (await _db.Uzmanliklar.AnyAsync(u => u.Ad == uzmanlik.Ad && u.Id != id))
            ModelState.AddModelError(nameof(Uzmanlik.Ad), "Bu uzmanlık zaten tanımlı.");

        if (!ModelState.IsValid)
            return View(uzmanlik);

        var kayit = await _db.Uzmanliklar.FindAsync(id);
        if (kayit == null)
            return NotFound();

        kayit.Ad = uzmanlik.Ad;
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Uzmanlık alanı güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Sil(int id)
    {
        var uzmanlik = await _db.Uzmanliklar.Include(u => u.Veterinerler).FirstOrDefaultAsync(u => u.Id == id);
        if (uzmanlik == null)
            return NotFound();
        return View(uzmanlik);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var uzmanlik = await _db.Uzmanliklar.FindAsync(id);
        if (uzmanlik == null)
            return NotFound();

        // Hekimlerle olan bağlantıları ara tablodan otomatik silinir
        _db.Uzmanliklar.Remove(uzmanlik);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Uzmanlık alanı silindi.";
        return RedirectToAction(nameof(Index));
    }
}
