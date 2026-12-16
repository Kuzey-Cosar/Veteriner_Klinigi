using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers;

public class HomeController : Controller
{
    private readonly UygulamaDbContext _db;

    public HomeController(UygulamaDbContext db)
    {
        _db = db;
    }

    // Ana sayfa: klinik bilgisi, hizmetler ve hekimler herkese açık
    public async Task<IActionResult> Index()
    {
        ViewBag.Klinik = await _db.Klinikler.FirstOrDefaultAsync();
        ViewBag.Hizmetler = await _db.Hizmetler.OrderBy(h => h.Ucret).ToListAsync();
        ViewBag.Hekimler = await _db.Veterinerler
            .Include(v => v.Uzmanliklar)
            .OrderBy(v => v.Ad)
            .ToListAsync();
        return View();
    }

    // 404, 403 gibi durum kodları için Türkçe sayfa
    public IActionResult Durum(int kod)
    {
        Response.StatusCode = kod;
        ViewBag.Kod = kod;
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
