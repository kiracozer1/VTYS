using System.Data;
using Microsoft.Data.SqlClient;

namespace EmlakProjesi;

/// <summary>Veritabanı sağlığı: boyut, durum, tablo satır sayıları, bütünlük kontrolü, index yenileme, istatistik.</summary>
public class BakimPaneli : UserControl
{
    private readonly Label lblBilgi = new() { Left = 15, Top = 12, Width = 1000, Height = 44, ForeColor = Tema.Yazi, Font = new Font("Segoe UI", 10F) };
    private readonly Button btnYenile = new() { Text = "Yenile" };
    private readonly Button btnKontrol = new() { Text = "Bütünlük Kontrolü (CHECKDB)" };
    private readonly Button btnIndex = new() { Text = "Index'leri Yeniden Oluştur" };
    private readonly Button btnIstatistik = new() { Text = "İstatistikleri Güncelle" };
    private readonly DataGridView grid = new() { Dock = DockStyle.Fill };
    private readonly Label lblSonuc = new() { Dock = DockStyle.Bottom, Height = 28, ForeColor = Tema.Ikincil, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 0, 0) };

    public BakimPaneli()
    {
        Tema.Grid(grid);
        var pnl = new Panel { Dock = DockStyle.Top, Height = 110, BackColor = Color.White };
        Tema.Buton(btnYenile, 1); btnYenile.Left = 15; btnYenile.Top = 65;
        Tema.Buton(btnKontrol); btnKontrol.Width = 230; btnKontrol.Left = 125; btnKontrol.Top = 65;
        Tema.Buton(btnIndex, 1); btnIndex.Width = 210; btnIndex.Left = 363; btnIndex.Top = 65;
        Tema.Buton(btnIstatistik, 1); btnIstatistik.Width = 190; btnIstatistik.Left = 581; btnIstatistik.Top = 65;
        pnl.Controls.AddRange(new Control[] { lblBilgi, btnYenile, btnKontrol, btnIndex, btnIstatistik });

        Controls.Add(grid);
        Controls.Add(lblSonuc);
        Controls.Add(pnl);

        btnYenile.Click += (s, e) => Yenile();
        btnKontrol.Click += (s, e) => Calistir("Bütünlük kontrolü", () =>
        {
            DbHelper.ExecuteUzun($"DBCC CHECKDB (N'{DbHelper.VeritabaniAdi}') WITH NO_INFOMSGS", 300);
            return "Bütünlük kontrolü tamamlandı: hata bulunmadı.";
        });
        btnIndex.Click += (s, e) => Calistir("Index yenileme", () =>
        {
            var tablolar = DbHelper.GetTable("SELECT name FROM sys.tables ORDER BY name");
            foreach (DataRow r in tablolar.Rows)
                DbHelper.ExecuteUzun($"ALTER INDEX ALL ON [dbo].[{r["name"]}] REBUILD", 300);
            return $"{tablolar.Rows.Count} tablonun index'leri yeniden oluşturuldu.";
        });
        btnIstatistik.Click += (s, e) => Calistir("İstatistik güncelleme", () =>
        {
            DbHelper.ExecuteUzun("EXEC sp_updatestats", 300);
            return "İstatistikler güncellendi.";
        });

        Load += (s, e) => Yenile();
    }

    private void Yenile()
    {
        try
        {
            var d = DbHelper.GetTable(
                "SELECT d.name AS Ad, d.state_desc AS Durum, d.recovery_model_desc AS Model, d.collation_name AS Siralama, " +
                "CAST((SELECT SUM(size) FROM sys.database_files) * 8 / 1024.0 AS DECIMAL(10,2)) AS BoyutMB " +
                "FROM sys.databases d WHERE d.name = DB_NAME()");
            string oturum = "?";
            try
            {
                oturum = Convert.ToString(DbHelper.Scalar(
                    "SELECT COUNT(*) FROM sys.dm_exec_sessions WHERE database_id = DB_ID() AND is_user_process = 1")) ?? "?";
            }
            catch { /* yetki yoksa gösterme */ }

            if (d.Rows.Count > 0)
            {
                var r = d.Rows[0];
                lblBilgi.Text = $"Veritabanı: {r["Ad"]}   |   Durum: {r["Durum"]}   |   Boyut: {r["BoyutMB"]} MB   |   " +
                                $"Kurtarma modeli: {r["Model"]}   |   Aktif oturum: {oturum}";
            }

            grid.DataSource = DbHelper.GetTable(
                "SELECT t.name AS Tablo, SUM(p.rows) AS [Satır sayısı] " +
                "FROM sys.tables t JOIN sys.partitions p ON p.object_id = t.object_id AND p.index_id IN (0, 1) " +
                "GROUP BY t.name ORDER BY t.name");
            lblSonuc.Text = "Güncellendi: " + DateTime.Now.ToString("HH:mm:ss");
        }
        catch (Exception ex) { Tema.Hata(ex); }
    }

    private void Calistir(string ad, Func<string> is_)
    {
        var f = FindForm();
        try
        {
            lblSonuc.Text = ad + " çalışıyor...";
            Cursor = Cursors.WaitCursor;
            if (f != null) f.Enabled = false;
            Application.DoEvents();
            string sonuc = is_();
            SistemLog.Yaz("Bakım", DbHelper.VeritabaniAdi, ad);
            lblSonuc.Text = sonuc;
            Tema.Bilgi(sonuc);
            Yenile();
        }
        catch (Exception ex) { Tema.Hata(ex); lblSonuc.Text = "Hata: " + ex.Message; }
        finally
        {
            Cursor = Cursors.Default;
            if (f != null) f.Enabled = true;
        }
    }
}
