using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.Dtos;

namespace VeterinerKlinik.Controllers.Api;

[ApiController]
[Route("api/hizmetler")]
[Produces("application/json")]
public class HizmetlerController : ControllerBase
{
    private readonly UygulamaDbContext _db;

    public HizmetlerController(UygulamaDbContext db)
    {
        _db = db;
    }

    /// <summary>Tüm hizmetler. ?maksUcret=1000 ile ücrete göre filtrelenebilir.</summary>
    [HttpGet]
    public async Task<ActionResult<List<HizmetDto>>> Listele(decimal? maksUcret)
    {
        var sorgu = _db.Hizmetler.AsQueryable();

        if (maksUcret.HasValue)
            sorgu = sorgu.Where(h => h.Ucret <= maksUcret.Value);

        var liste = await sorgu
            .OrderBy(h => h.Ad)
            .Select(h => new HizmetDto
            {
                Id = h.Id,
                Ad = h.Ad,
                Aciklama = h.Aciklama,
                SureDakika = h.SureDakika,
                Ucret = h.Ucret
            })
            .ToListAsync();

        return Ok(liste);   // 200
    }

    /// <summary>Tek hizmet. Yoksa 404.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(HizmetDto), 200)]
    [ProducesResponseType(typeof(HataDto), 404)]
    public async Task<ActionResult<HizmetDto>> Getir(int id)
    {
        var hizmet = await _db.Hizmetler
            .Where(h => h.Id == id)
            .Select(h => new HizmetDto
            {
                Id = h.Id,
                Ad = h.Ad,
                Aciklama = h.Aciklama,
                SureDakika = h.SureDakika,
                Ucret = h.Ucret
            })
            .FirstOrDefaultAsync();

        if (hizmet == null)
            return NotFound(new HataDto($"{id} numaralı hizmet bulunamadı."));   // 404

        return Ok(hizmet);
    }
}
