using Microsoft.Data.SqlClient;

namespace EmlakProjesi;

/// <summary>Denetim kaydı: kim, ne zaman, hangi işlemi yaptı (SistemLoglari tablosu).</summary>
public static class SistemLog
{
    public static void Yaz(string islem, string? tablo = null, string? detay = null)
        => Yaz(Oturum.KullaniciAdi, islem, tablo, detay);

    public static void Yaz(string kullanici, string islem, string? tablo, string? detay)
    {
        try
        {
            if (detay != null && detay.Length > 400) detay = detay[..400];
            DbHelper.ExecuteSP("sp_LogYaz",
                new SqlParameter("@Kullanici", string.IsNullOrEmpty(kullanici) ? DBNull.Value : kullanici),
                new SqlParameter("@Islem", islem),
                new SqlParameter("@Tablo", (object?)tablo ?? DBNull.Value),
                new SqlParameter("@Detay", (object?)detay ?? DBNull.Value));
        }
        catch
        {
            // Log yazılamaması asıl işlemi durdurmamalı
        }
    }
}
