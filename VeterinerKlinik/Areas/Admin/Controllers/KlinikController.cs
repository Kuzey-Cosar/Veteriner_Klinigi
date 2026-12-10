using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.Entities;

namespace VeterinerKlinik.Areas.Admin.Controllers;

// Tek klinik olduğu için sadece görüntüleme ve düzenleme var
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class KlinikController : Controller
{
    private readonly UygulamaDbContext _db;

    public KlinikController(UygulamaDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var klinik = await _db.Klinikler.FirstOrDefaultAsync();
        if (klinik == null)
            return NotFound();
        return View(klinik);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(Klinik model)
    {
        if (model.KapanisSaati <= model.AcilisSaati)
            ModelState.AddModelError(nameof(Klinik.KapanisSaati), "Kapanış saati açılış saatinden sonra olmalıdır.");

        if (!ModelState.IsValid)
            return View(model);

        var klinik = await _db.Klinikler.FirstOrDefaultAsync();
        if (klinik == null)
            return NotFound();

        klinik.Ad = model.Ad;
        klinik.Adres = model.Adres;
        klinik.Telefon = model.Telefon;
        klinik.AcilisSaati = model.AcilisSaati;
        klinik.KapanisSaati = model.KapanisSaati;

        await _db.SaveChangesAsync();
        TempData["Basari"] = "Klinik bilgileri kaydedildi.";
        return RedirectToAction(nameof(Index));
    }
}
