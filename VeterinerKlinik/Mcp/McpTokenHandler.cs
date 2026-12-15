using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models.Entities;

namespace VeterinerKlinik.Mcp;

// "Authorization: Bearer vk_..." başlığını okuyup kullanıcıyı bulan kimlik doğrulama sınıfı
public class McpTokenHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly UygulamaDbContext _db;
    private readonly UserManager<Kullanici> _userManager;

    public McpTokenHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
        UrlEncoder encoder, UygulamaDbContext db, UserManager<Kullanici> userManager)
        : base(options, logger, encoder)
    {
        _db = db;
        _userManager = userManager;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var baslik = Request.Headers.Authorization.ToString();
        if (!baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var token = baslik["Bearer ".Length..].Trim();
        if (string.IsNullOrEmpty(token))
            return AuthenticateResult.Fail("Token boş.");

        // Gelen token'ın özeti veritabanındaki özetle karşılaştırılıyor
        var ozet = McpToken.Ozet(token);
        var kayit = await _db.UserTokens.FirstOrDefaultAsync(t =>
            t.LoginProvider == McpToken.Saglayici && t.Name == McpToken.TokenAdi && t.Value == ozet);
        if (kayit == null)
            return AuthenticateResult.Fail("Geçersiz token.");

        var kullanici = await _userManager.FindByIdAsync(kayit.UserId);
        if (kullanici == null)
            return AuthenticateResult.Fail("Kullanıcı bulunamadı.");

        var claimler = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, kullanici.Id),
            new(ClaimTypes.Name, kullanici.Email ?? kullanici.Id)
        };
        foreach (var rol in await _userManager.GetRolesAsync(kullanici))
            claimler.Add(new Claim(ClaimTypes.Role, rol));

        var kimlik = new ClaimsIdentity(claimler, Scheme.Name);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(kimlik), Scheme.Name));
    }
}
