using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.Dtos;
using VeterinerKlinik.Models.Entities;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api;

// Üyenin kendi hayvanları. Giriş yapılmamışsa 401, başkasının hayvanıysa 404.
[ApiController]
[Route("api/hayvanlar")]
[Produces("application/json")]
[Authorize(Roles = Roller.Uye)]
public class HayvanlarController : ControllerBase
{
    private readonly UygulamaDbContext _db;
    private readonly UserManager<Kullanici> _userManager;
    private readonly AsiServisi _asiServisi;

    public HayvanlarController(UygulamaDbContext db, UserManager<Kullanici> userManager, AsiServisi asiServisi)
    {
        _db = db;
        _userManager = userManager;
        _asiServisi = asiServisi;
    }

    private string KullaniciId => _userManager.GetUserId(User)!;

    /// <summary>Giriş yapan üyenin hayvanları. ?tur=Kedi ile filtrelenebilir.</summary>
    [HttpGet]
    public async Task<ActionResult<List<EvcilHayvanDto>>> Listele(string? tur)
    {
        var sorgu = _db.EvcilHayvanlar.Where(e => e.SahipId == KullaniciId);

        if (!string.IsNullOrWhiteSpace(tur))
            sorgu = sorgu.Where(e => e.Tur == tur);

        var liste = await sorgu
            .OrderBy(e => e.Ad)
            .Select(e => new EvcilHayvanDto
            {
                Id = e.Id,
                Ad = e.Ad,
                Tur = e.Tur,
                Irk = e.Irk,
                DogumTarihi = e.DogumTarihi,
                Kilo = e.Kilo
            })
            .ToListAsync();

        return Ok(liste);
    }

    /// <summary>Bir evcil hayvanın aşı geçmişi ve yaklaşan aşıları.</summary>
    [HttpGet("{id:int}/asilar")]
    [ProducesResponseType(typeof(AsiTakvimiDto), 200)]
    [ProducesResponseType(typeof(HataDto), 404)]
    public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id)
    {
        var sonuc = await _asiServisi.AsiTakvimiGetirAsync(id, KullaniciId);
        if (!sonuc.Basarili)
            return NotFound(new HataDto(sonuc.Mesaj));

        return Ok(sonuc.Veri);
    }
}
