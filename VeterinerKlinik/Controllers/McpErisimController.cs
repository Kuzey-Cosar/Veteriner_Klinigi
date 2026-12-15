using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Data;
using VeterinerKlinik.Mcp;
using VeterinerKlinik.Models.Entities;

namespace VeterinerKlinik.Controllers;

// Üyenin, yapay zekâ asistanını bağlamak için kişisel MCP token'ı oluşturduğu sayfa
[Authorize(Roles = Roller.Uye)]
public class McpErisimController : Controller
{
    private readonly UserManager<Kullanici> _userManager;

    public McpErisimController(UserManager<Kullanici> userManager)
    {
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var kullanici = await _userManager.GetUserAsync(User);
        var mevcut = await _userManager.GetAuthenticationTokenAsync(kullanici!, McpToken.Saglayici, McpToken.TokenAdi);

        ViewBag.TokenVar = mevcut != null;
        ViewBag.McpAdresi = $"{Request.Scheme}://{Request.Host}/mcp";
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur()
    {
        var kullanici = await _userManager.GetUserAsync(User);
        var token = McpToken.Uret();

        // Veritabanına sadece özet yazılır; eski token varsa geçersiz olur
        await _userManager.SetAuthenticationTokenAsync(kullanici!, McpToken.Saglayici, McpToken.TokenAdi, McpToken.Ozet(token));

        // Token sadece bu sefer gösterilir
        TempData["YeniToken"] = token;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil()
    {
        var kullanici = await _userManager.GetUserAsync(User);
        await _userManager.RemoveAuthenticationTokenAsync(kullanici!, McpToken.Saglayici, McpToken.TokenAdi);
        TempData["Basari"] = "Token iptal edildi. Bu token ile artık bağlanılamaz.";
        return RedirectToAction(nameof(Index));
    }
}
