using System.Security.Cryptography;
using System.Text;

namespace EmlakProjesi;

public static class Guvenlik
{
    /// <summary>Şifreyi SHA256 ile hash'ler, büyük harfli hex döndürür (veritabanındakiyle aynı biçim).</summary>
    public static string Sha256(string metin)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(metin)));
}
