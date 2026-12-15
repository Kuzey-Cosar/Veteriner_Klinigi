using System.Security.Cryptography;
using System.Text;

namespace VeterinerKlinik.Mcp;

// MCP istemcileri (Claude Desktop, VS Code, MCP Inspector) tarayıcı çerezi kullanamaz.
// Bu yüzden her üye kendine kişisel bir erişim anahtarı (token) oluşturur.
// Token'ın kendisi değil, SHA-256 özeti veritabanında saklanır (şifre gibi).
public static class McpToken
{
    // Identity'nin AspNetUserTokens tablosunda kullandığımız anahtar adları
    public const string Saglayici = "VeterinerKlinik";
    public const string TokenAdi = "McpToken";
    public const string Sema = "McpToken";   // kimlik doğrulama şeması adı

    public static string Uret()
    {
        var baytlar = RandomNumberGenerator.GetBytes(32);
        return "vk_" + Convert.ToBase64String(baytlar).Replace("+", "-").Replace("/", "_").TrimEnd('=');
    }

    public static string Ozet(string token)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
