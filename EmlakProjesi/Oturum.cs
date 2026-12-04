
using System;
using System.Data;

namespace EmlakProjesi;

public static class Oturum
{
    public static int KullaniciID { get; private set; }
    public static string KullaniciAdi { get; private set; } = "";
    public static string Rol { get; private set; } = "";
    public static int? MusteriID { get; private set; }

    public static bool Okuma { get; private set; }
    public static bool Ekleme { get; private set; }
    public static bool Guncelleme { get; private set; }
    public static bool Silme { get; private set; }

    // Yönetici alt türü
    public static string AdminTuru { get; private set; } = "";

    // Geri yükleme sonrasında yeniden giriş gereksinimi
    public static bool YenidenGiris { get; set; }

    public static bool IsAdmin => Rol == "Admin";
    public static bool IsMusteri => Rol == "Musteri";

    // Yönetici türü kontrolleri
    public static bool SuperAdmin =>
        IsAdmin && AdminTuru == "SuperAdmin";

    public static bool KullaniciYonetebilir =>
        SuperAdmin || (IsAdmin && AdminTuru == "KullaniciYoneticisi");

    public static bool DbYonetebilir =>
        SuperAdmin || (IsAdmin && AdminTuru == "VeritabaniYoneticisi");

    public static bool DenetimGorebilir =>
        SuperAdmin || (IsAdmin && AdminTuru == "Denetci");

    public static string AdminTuruMetni => AdminTuru switch
    {
        "SuperAdmin" => "Süper Yönetici",
        "KullaniciYoneticisi" => "Kullanıcı Yöneticisi",
        "VeritabaniYoneticisi" => "Veritabanı Yöneticisi",
        "Denetci" => "Denetçi",
        _ => IsAdmin ? "Yönetici türü tanımlanmamış" : Rol
    };

    public static void Yukle(DataRow r)
    {
        KullaniciID = Convert.ToInt32(r["KullaniciID"]);
        KullaniciAdi = r["KullaniciAdi"]?.ToString() ?? "";
        Rol = r["Rol"]?.ToString() ?? "";

        MusteriID = r["MusteriID"] == DBNull.Value
            ? null
            : Convert.ToInt32(r["MusteriID"]);

        Okuma = IsAdmin || Convert.ToBoolean(r["Okuma"]);
        Ekleme = IsAdmin || Convert.ToBoolean(r["Ekleme"]);
        Guncelleme = IsAdmin || Convert.ToBoolean(r["Guncelleme"]);
        Silme = IsAdmin || Convert.ToBoolean(r["Silme"]);

        // AdminTuru sütunu sorguda mevcutsa oku.
        // Sütun yoksa yetki yükseltmesi yapılmaz.
        AdminTuru = r.Table.Columns.Contains("AdminTuru")
            ? r["AdminTuru"] == DBNull.Value
                ? ""
                : r["AdminTuru"]?.ToString() ?? ""
            : "";

        YenidenGiris = false;
    }

    public static void Temizle()
    {
        KullaniciID = 0;
        KullaniciAdi = "";
        Rol = "";
        MusteriID = null;

        Okuma = false;
        Ekleme = false;
        Guncelleme = false;
        Silme = false;

        AdminTuru = "";
        YenidenGiris = false;
    }
}
