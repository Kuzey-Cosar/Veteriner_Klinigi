using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Mcp;
using VeterinerKlinik.Models.Entities;
using VeterinerKlinik.Services;

var builder = WebApplication.CreateBuilder(args);

// Veritabanı (SQLite). Bağlantı dizesi appsettings.json'da; parola içermez.
builder.Services.AddDbContext<UygulamaDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Identity: ödevde Admin şifresi "sau" istendiği için şifre kuralları gevşetildi.
builder.Services.AddIdentity<Kullanici, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<UygulamaDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.AccessDeniedPath = "/Hesap/YetkisizErisim";

    // /api isteklerinde giriş sayfasına yönlendirme yerine 401/403 kodu dönsün
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// MCP sunucusu: araçlar KlinikAraclari sınıfında, kimlik "Bearer token" ile doğrulanıyor
builder.Services.AddAuthentication()
    .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, McpTokenHandler>(McpToken.Sema, null);

builder.Services.AddAuthorization(options =>
{
    // /mcp ucu sadece geçerli token'ı olan Üyelere açık (çerez değil, token şeması)
    options.AddPolicy("McpErisimi", policy => policy
        .AddAuthenticationSchemes(McpToken.Sema)
        .RequireAuthenticatedUser()
        .RequireRole(Roller.Uye));
});

builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<KlinikAraclari>();

// REST API dokümantasyonu (OpenAPI) - /scalar adresinden test edilebilir
builder.Services.AddOpenApi();

// İş kuralları servis katmanında (MVC, API ve MCP aynı servisleri kullanır)
builder.Services.AddScoped<RandevuServisi>();
builder.Services.AddScoped<AsiServisi>();

builder.Services.AddControllersWithViews()
    // API cevaplarında Türkçe karakterler "\u015F" gibi kaçış koduna dönüşmesin
    .AddJsonOptions(o => o.JsonSerializerOptions.Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping);

var app = builder.Build();

// Veritabanını güncelle ve başlangıç verilerini ekle
using (var scope = app.Services.CreateScope())
{
    await SeedData.VerileriEkleAsync(scope.ServiceProvider);
}

// Geliştirme dışında beklenmeyen hatalar Türkçe hata sayfasına gider
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// 404/403 gibi durumlarda sayfalar için Türkçe durum sayfası.
// /api ve /mcp istekleri hariç: onlar JSON/durum kodu dönmeye devam etsin.
app.UseWhen(
    context => !context.Request.Path.StartsWithSegments("/api") && !context.Request.Path.StartsWithSegments("/mcp"),
    dal => dal.UseStatusCodePagesWithReExecute("/Home/Durum", "?kod={0}"));

// Tarih, saat ve para birimi Türkçe gösterilsin (₺, 10.12.2026 gibi)
var turkce = new CultureInfo("tr-TR");
CultureInfo.DefaultThreadCurrentCulture = turkce;
CultureInfo.DefaultThreadCurrentUICulture = turkce;
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(turkce),
    SupportedCultures = new[] { turkce },
    SupportedUICultures = new[] { turkce }
});

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// MCP ucu: http://localhost:5283/mcp (token zorunlu)
app.MapMcp("/mcp").RequireAuthorization("McpErisimi");

// API dokümanı ve test arayüzü sadece geliştirme ortamında açık
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                 // /openapi/v1.json
    app.MapScalarApiReference();      // /scalar
}

// Admin paneli Areas/Admin altında
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Panel}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
