using Microsoft.Data.SqlClient;

namespace EmlakProjesi;

/// <summary>Her tablo için VeriFormu ayarları: kolonlar, filtreler, listeleme sorgusu.</summary>
public static class Formlar
{
    private const string MusteriListe = "SELECT MusteriID AS Deger, Ad + N' ' + Soyad AS Metin FROM Musteriler ORDER BY Ad, Soyad";
    private const string DanismanListe = "SELECT DanismanID AS Deger, Ad + N' ' + Soyad AS Metin FROM Danismanlar ORDER BY Ad, Soyad";

    public static VeriFormu Musteri() => new(new VeriAyar
    {
        Baslik = "Müşteriler",
        Tablo = "Musteriler",
        Pk = "MusteriID",
        ListeSql = "SELECT t.* FROM Musteriler t",
        SiralaSql = "ORDER BY t.Ad, t.Soyad",
        Gizli = new[] { "KullaniciID" },
        Alanlar = new[]
        {
            new Alan { Kolon = "Ad", Etiket = "Ad", Zorunlu = true, Filtre = FiltreTipi.Icerir },
            new Alan { Kolon = "Soyad", Etiket = "Soyad", Zorunlu = true, Filtre = FiltreTipi.Icerir },
            new Alan { Kolon = "Telefon", Etiket = "Telefon" },
            new Alan { Kolon = "Email", Etiket = "E-posta" },
            new Alan { Kolon = "MusteriTipi", Etiket = "Tip", Tip = AlanTipi.Secim, Zorunlu = true,
                       Secenekler = new[] { "Alici", "Satici", "Kiraci", "EvSahibi" }, Filtre = FiltreTipi.Esit }
        }
    });

    public static VeriFormu Danisman() => new(new VeriAyar
    {
        Baslik = "Danışmanlar",
        Tablo = "Danismanlar",
        Pk = "DanismanID",
        ListeSql = "SELECT t.* FROM Danismanlar t",
        SiralaSql = "ORDER BY t.Ad, t.Soyad",
        Alanlar = new[]
        {
            new Alan { Kolon = "Ad", Etiket = "Ad", Zorunlu = true, Filtre = FiltreTipi.Icerir },
            new Alan { Kolon = "Soyad", Etiket = "Soyad", Zorunlu = true, Filtre = FiltreTipi.Icerir },
            new Alan { Kolon = "Telefon", Etiket = "Telefon" },
            new Alan { Kolon = "Email", Etiket = "E-posta" },
            new Alan { Kolon = "KomisyonOrani", Etiket = "Komisyon %", Tip = AlanTipi.Ondalik, Varsayilan = 2.00m }
        }
    });

    public static VeriFormu Emlak()
    {
        var ayar = new VeriAyar
        {
            Baslik = "Emlaklar",
            Tablo = "Emlaklar",
            Pk = "EmlakID",
            ListeSql = "SELECT t.*, m.Ad + N' ' + m.Soyad AS Sahip, d.Ad + N' ' + d.Soyad AS Danisman " +
                       "FROM Emlaklar t " +
                       "JOIN Musteriler m ON m.MusteriID = t.SahipMusteriID " +
                       "JOIN Danismanlar d ON d.DanismanID = t.DanismanID",
            SiralaSql = "ORDER BY t.IlanTarihi DESC",
            Gizli = new[] { "SahipMusteriID", "DanismanID" },
            SilSp = "sp_EmlakSil", // silinen kayıt trigger ile SilinmisEmlakKayitlari tablosuna yazılır
            Alanlar = new[]
            {
                new Alan { Kolon = "Baslik", Etiket = "Başlık", Zorunlu = true, Filtre = FiltreTipi.Icerir },
                new Alan { Kolon = "EmlakTipi", Etiket = "Tip", Tip = AlanTipi.Secim, Zorunlu = true,
                           Secenekler = new[] { "Daire", "Villa", "Arsa", "Dukkan", "Ofis" }, Filtre = FiltreTipi.Esit },
                new Alan { Kolon = "IslemTuru", Etiket = "Tür", Tip = AlanTipi.Secim, Zorunlu = true,
                           Secenekler = new[] { "Satilik", "Kiralik" }, Filtre = FiltreTipi.Esit },
                new Alan { Kolon = "Fiyat", Etiket = "Fiyat", Tip = AlanTipi.Ondalik, Zorunlu = true, Filtre = FiltreTipi.Aralik },
                new Alan { Kolon = "Metrekare", Etiket = "m²", Tip = AlanTipi.Tam, Zorunlu = true },
                new Alan { Kolon = "OdaSayisi", Etiket = "Oda sayısı" },
                new Alan { Kolon = "Il", Etiket = "İl", Zorunlu = true },
                new Alan { Kolon = "Ilce", Etiket = "İlçe", Zorunlu = true, Filtre = FiltreTipi.Icerir },
                new Alan { Kolon = "Adres", Etiket = "Adres" },
                new Alan { Kolon = "Durum", Etiket = "Durum", Tip = AlanTipi.Secim, Zorunlu = true,
                           Secenekler = new[] { "Aktif", "Satildi", "Kiralandi", "Pasif" }, Filtre = FiltreTipi.Esit },
                new Alan { Kolon = "SahipMusteriID", Etiket = "Sahip", Tip = AlanTipi.Liste, Zorunlu = true, ListeSql = MusteriListe },
                new Alan { Kolon = "DanismanID", Etiket = "Danışman", Tip = AlanTipi.Liste, Zorunlu = true, ListeSql = DanismanListe }
            }
        };

        // Fiyat güncellenince trg_Emlaklar_FiyatDegisti çalışır; geçmişi buradan görürsün
        ayar.EkDugmeler.Add(("Fiyat Geçmişi", id =>
        {
            var dt = DbHelper.GetTable(
                "SELECT DegisimTarihi AS Tarih, EskiFiyat AS [Eski Fiyat], YeniFiyat AS [Yeni Fiyat] " +
                "FROM FiyatGecmisi WHERE EmlakID = @id ORDER BY DegisimTarihi DESC",
                new SqlParameter("@id", id));
            using var f = new TabloGosterForm("Fiyat Geçmişi", dt);
            f.ShowDialog();
        }));
        return new VeriFormu(ayar);
    }

    public static VeriFormu Islem() => new(new VeriAyar
    {
        Baslik = "İşlemler (Satış / Kiralama)",
        Tablo = "Islemler",
        Pk = "IslemID",
        ListeSql = "SELECT t.*, e.Baslik AS Emlak, m.Ad + N' ' + m.Soyad AS Musteri, d.Ad + N' ' + d.Soyad AS Danisman " +
                   "FROM Islemler t " +
                   "JOIN Emlaklar e ON e.EmlakID = t.EmlakID " +
                   "JOIN Musteriler m ON m.MusteriID = t.MusteriID " +
                   "JOIN Danismanlar d ON d.DanismanID = t.DanismanID",
        SiralaSql = "ORDER BY t.IslemTarihi DESC",
        Gizli = new[] { "EmlakID", "MusteriID", "DanismanID" },
        SilSp = "sp_IslemSil", // işlemi siler, emlağı tekrar Aktif yapar
        Alanlar = new[]
        {
            new Alan { Kolon = "EmlakID", Etiket = "Emlak", Tip = AlanTipi.Liste, Zorunlu = true, SadeceEklemede = true,
                       ListeSql = "SELECT EmlakID AS Deger, Baslik + N' [' + Durum + N']' AS Metin FROM Emlaklar ORDER BY Baslik" },
            new Alan { Kolon = "MusteriID", Etiket = "Alıcı / Kiracı", Tip = AlanTipi.Liste, Zorunlu = true,
                       ListeSql = MusteriListe, Filtre = FiltreTipi.Esit },
            new Alan { Kolon = "DanismanID", Etiket = "Danışman", Tip = AlanTipi.Liste, Zorunlu = true,
                       ListeSql = DanismanListe, Filtre = FiltreTipi.Esit },
            new Alan { Kolon = "IslemTuru", Etiket = "İşlem türü", Tip = AlanTipi.Secim, Zorunlu = true, SadeceEklemede = true,
                       Secenekler = new[] { "Satis", "Kiralama" }, Filtre = FiltreTipi.Esit },
            new Alan { Kolon = "Tutar", Etiket = "Tutar", Tip = AlanTipi.Ondalik, Zorunlu = true },
            new Alan { Kolon = "KomisyonTutari", Etiket = "Komisyon (0 = otomatik)", Tip = AlanTipi.Ondalik, Varsayilan = 0m },
            new Alan { Kolon = "IslemTarihi", Etiket = "Tarih", Tip = AlanTipi.Tarih }
        }
    });
}
