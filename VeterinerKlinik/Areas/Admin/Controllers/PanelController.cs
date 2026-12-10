using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.Entities;

namespace VeterinerKlinik.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class PanelController : Controller
{
    private readonly UygulamaDbContext _db;
    private readonly UserManager<Kullanici> _userManager;

    public PanelController(UygulamaDbContext db, UserManager<Kullanici> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    // Admin ana sayfası: özet sayılar
    public async Task<IActionResult> Index()
    {
        var bugun = DateTime.Today;
        var yarin = bugun.AddDays(1);

        ViewBag.HizmetSayisi = await _db.Hizmetler.CountAsync();
        ViewBag.VeterinerSayisi = await _db.Veterinerler.CountAsync();
        ViewBag.UyeSayisi = (await _userManager.GetUsersInRoleAsync(Roller.Uye)).Count;
        ViewBag.HayvanSayisi = await _db.EvcilHayvanlar.CountAsync();
        ViewBag.BekleyenRandevu = await _db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor);
        ViewBag.BugunkuRandevu = await _db.Randevular.CountAsync(r => r.Baslangic >= bugun && r.Baslangic < yarin
                                                                       && r.Durum == RandevuDurumu.Onaylandi);
        return View();
    }
}
