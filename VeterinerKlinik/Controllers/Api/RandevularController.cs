using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.Dtos;
using VeterinerKlinik.Models.Entities;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api;

[ApiController]
[Route("api/randevular")]
[Produces("application/json")]
[Authorize(Roles = Roller.Uye)]
public class RandevularController : ControllerBase
{
    private readonly UserManager<Kullanici> _userManager;
    private readonly RandevuServisi _randevuServisi;

    public RandevularController(UserManager<Kullanici> userManager, RandevuServisi randevuServisi)
    {
        _userManager = userManager;
        _randevuServisi = randevuServisi;
    }

    private string KullaniciId => _userManager.GetUserId(User)!;

    /// <summary>Giriş yapan üyenin randevuları. ?durum=Bekliyor ile filtrelenebilir.</summary>
    [HttpGet]
    public async Task<ActionResult<List<RandevuDto>>> Listele(RandevuDurumu? durum)
    {
        var liste = await _randevuServisi.UyeRandevulariAsync(KullaniciId);

        if (durum.HasValue)
            liste = liste.Where(r => r.Durum == durum.Value.ToString()).ToList();

        return Ok(liste);
    }

    /// <summary>Tek randevu (sadece kendi randevusu). Yoksa 404.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(RandevuDto), 200)]
    [ProducesResponseType(typeof(HataDto), 404)]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var randevu = (await _randevuServisi.UyeRandevulariAsync(KullaniciId)).FirstOrDefault(r => r.Id == id);
        if (randevu == null)
            return NotFound(new HataDto($"{id} numaralı randevu bulunamadı."));

        return Ok(randevu);
    }

    /// <summary>
    /// Yeni randevu talebi ("Bekliyor" durumunda oluşur).
    /// Başarılıysa 201 + Location başlığı, çakışma/müsaitlik sorunu varsa 400 ve nedeni döner.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(RandevuDto), 201)]
    [ProducesResponseType(typeof(HataDto), 400)]
    public async Task<ActionResult<RandevuDto>> Olustur([FromBody] RandevuIstekDto istek)
    {
        // [ApiController] sayesinde eksik/hatalı alan varsa buraya gelmeden otomatik 400 döner

        var sonuc = await _randevuServisi.RandevuOlusturAsync(new RandevuOlusturDto
        {
            EvcilHayvanId = istek.EvcilHayvanId,
            HizmetId = istek.HizmetId,
            VeterinerId = istek.VeterinerId,
            Baslangic = istek.Baslangic!.Value
        }, KullaniciId);

        if (!sonuc.Basarili)
            return BadRequest(new HataDto(sonuc.Mesaj));   // 400

        var dto = (await _randevuServisi.UyeRandevulariAsync(KullaniciId)).First(r => r.Id == sonuc.Veri!.Id);
        return CreatedAtAction(nameof(Getir), new { id = dto.Id }, dto);   // 201
    }

    /// <summary>Randevuyu iptal eder. Başarılıysa 204, iptal edilemiyorsa 400.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(HataDto), 400)]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await _randevuServisi.IptalEtAsync(id, KullaniciId);
        if (!sonuc.Basarili)
            return BadRequest(new HataDto(sonuc.Mesaj));

        return NoContent();   // 204
    }
}
