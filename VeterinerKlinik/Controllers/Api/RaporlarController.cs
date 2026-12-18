using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.Dtos;
using VeterinerKlinik.Models.Entities;

namespace VeterinerKlinik.Controllers.Api;

[ApiController]
[Route("api/raporlar")]
[Produces("application/json")]
[Authorize(Roles = Roller.Admin)]
public class RaporlarController : ControllerBase
{
    private readonly UygulamaDbContext _db;

    public RaporlarController(UygulamaDbContext db)
    {
        _db = db;
    }

    [HttpGet("hizmet-ciro")]
    [ProducesResponseType(typeof(List<HizmetRaporDto>), 200)]
    [ProducesResponseType(typeof(HataDto), 400)]
    public async Task<ActionResult<List<HizmetRaporDto>>> HizmetCiro(DateOnly? baslangic, DateOnly? bitis)
    {
        if (baslangic.HasValue && bitis.HasValue && bitis < baslangic)
            return BadRequest(new HataDto("bitis tarihi baslangic tarihinden önce olamaz."));

        var sorgu = _db.Randevular.AsQueryable();

        if (baslangic.HasValue)
        {
            var bas = baslangic.Value.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.Baslangic >= bas);
        }
        if (bitis.HasValue)
        {
            var bit = bitis.Value.ToDateTime(TimeOnly.MinValue).AddDays(1);
            sorgu = sorgu.Where(r => r.Baslangic < bit);
        }

        sorgu = sorgu.Where(r => r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi);

        var satirlar = await sorgu
            .Select(r => new { r.HizmetId, HizmetAdi = r.Hizmet!.Ad, r.Durum, r.Ucret })
            .ToListAsync();

        var rapor = satirlar
            .GroupBy(r => new { r.HizmetId, r.HizmetAdi })
            .Select(g => new HizmetRaporDto
            {
                HizmetId = g.Key.HizmetId,
                HizmetAdi = g.Key.HizmetAdi,
                ToplamRandevu = g.Count(),
                TamamlananRandevu = g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                BekleyenVeyaOnayli = g.Count(r => r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi),
                Ciro = g.Where(r => r.Durum == RandevuDurumu.Tamamlandi).Sum(r => r.Ucret),
                BeklenenGelir = g.Where(r => r.Durum == RandevuDurumu.Onaylandi).Sum(r => r.Ucret)
            })
            .OrderByDescending(x => x.Ciro)
            .ThenByDescending(x => x.ToplamRandevu)
            .ToList();

        return Ok(rapor);
    }
}
