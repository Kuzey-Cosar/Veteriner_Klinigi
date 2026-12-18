using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.Dtos;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api;

[ApiController]
[Route("api/veterinerler")]
[Produces("application/json")]
public class VeterinerlerController : ControllerBase
{
    private readonly UygulamaDbContext _db;
    private readonly RandevuServisi _randevuServisi;

    public VeterinerlerController(UygulamaDbContext db, RandevuServisi randevuServisi)
    {
        _db = db;
        _randevuServisi = randevuServisi;
    }

    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Listele(string? uzmanlik, int? hizmetId, DayOfWeek? gun)
    {
        var sorgu = _db.Veterinerler
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.MusaitlikSaatleri)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(uzmanlik))
        {
            var aranan = uzmanlik.Trim().ToLower();
            sorgu = sorgu.Where(v => v.Uzmanliklar.Any(u => u.Ad.ToLower().Contains(aranan)));
        }

        if (hizmetId.HasValue)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId.Value));

        if (gun.HasValue)
            sorgu = sorgu.Where(v => v.MusaitlikSaatleri.Any(m => m.Gun == gun.Value));

        var hekimler = await sorgu.OrderBy(v => v.Ad).ThenBy(v => v.Soyad).ToListAsync();
        return Ok(hekimler.Select(DtoyaCevir).ToList());
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(VeterinerDto), 200)]
    [ProducesResponseType(typeof(HataDto), 404)]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var hekim = await _db.Veterinerler
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.MusaitlikSaatleri)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (hekim == null)
            return NotFound(new HataDto($"{id} numaralı hekim bulunamadı."));

        return Ok(DtoyaCevir(hekim));
    }

    [HttpGet("uygun")]
    [ProducesResponseType(typeof(List<UygunSaatDto>), 200)]
    [ProducesResponseType(typeof(HataDto), 400)]
    public async Task<ActionResult<List<UygunSaatDto>>> Uygun([FromQuery] int hizmetId, [FromQuery] DateOnly tarih)
    {
        var sonuc = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, tarih);
        if (!sonuc.Basarili)
            return BadRequest(new HataDto(sonuc.Mesaj));

        return Ok(sonuc.Veri);
    }

    private static VeterinerDto DtoyaCevir(Models.Entities.Veteriner v) => new()
    {
        Id = v.Id,
        AdSoyad = v.TamAd,
        Telefon = v.Telefon,
        Uzmanliklar = v.Uzmanliklar.Select(u => u.Ad).OrderBy(a => a).ToList(),
        Hizmetler = v.Hizmetler.Select(h => h.Ad).OrderBy(a => a).ToList(),
        CalismaGunleri = v.MusaitlikSaatleri
            .Select(m => m.Gun).Distinct()
            .OrderBy(GunAdlari.Sira)
            .Select(GunAdlari.Turkce)
            .ToList()
    };
}
