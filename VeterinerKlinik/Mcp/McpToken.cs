using System.Security.Cryptography;
using System.Text;

namespace VeterinerKlinik.Mcp;

public static class McpToken
{
    public const string Saglayici = "VeterinerKlinik";
    public const string TokenAdi = "McpToken";
    public const string Sema = "McpToken";

    public static string Uret()
    {
        var baytlar = RandomNumberGenerator.GetBytes(32);
        return "vk_" + Convert.ToBase64String(baytlar).Replace("+", "-").Replace("/", "_").TrimEnd('=');
    }

    public static string Ozet(string token)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
