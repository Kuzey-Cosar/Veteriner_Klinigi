namespace VeterinerKlinik.Services;

// Servis metotlarının dönüş tipi. Başarısızsa Mesaj alanında nedeni yazar
// (MVC'de ekrana, API'de 400 cevabına, MCP'de asistana bu mesaj gider).
public class IslemSonucu<T>
{
    public bool Basarili { get; private set; }
    public string Mesaj { get; private set; } = string.Empty;
    public T? Veri { get; private set; }

    public static IslemSonucu<T> Tamam(T veri, string mesaj = "İşlem başarılı.")
        => new() { Basarili = true, Veri = veri, Mesaj = mesaj };

    public static IslemSonucu<T> Hata(string mesaj)
        => new() { Basarili = false, Mesaj = mesaj };
}
