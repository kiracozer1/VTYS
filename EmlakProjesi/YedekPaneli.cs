using System.Data;
using Microsoft.Data.SqlClient;

namespace EmlakProjesi;

/// <summary>Yedekle / Yedekten Dön / Yedeği Doğrula / Yedek dosyası sil + yedek geçmişi.
/// Not: yedek klasörü SQL Server'ın yazabildiği bir klasör olmalıdır (varsayılan klasör bunu sağlar).</summary>
public class YedekPaneli : UserControl
{
    private readonly TextBox txtKlasor = new() { Left = 130, Top = 14, Width = 560 };
    private readonly TextBox txtDosya = new() { Left = 130, Top = 52, Width = 560 };
    private readonly Button btnYedekle = new() { Text = "Yedekle" };
    private readonly Button btnDosyaSec = new() { Text = "Dosya Seç..." };
    private readonly Button btnDogrula = new() { Text = "Yedeği Doğrula" };
    private readonly Button btnGeriDon = new() { Text = "Yedekten Dön" };
    private readonly Button btnDosyaSil = new() { Text = "Dosyayı Sil" };
    private readonly Button btnYenile = new() { Text = "Listeyi Yenile" };
    private readonly CheckBox chkOnce = new() { Text = "Geri yüklemeden önce mevcut durumun güvenlik yedeğini al", Left = 130, Top = 124, AutoSize = true, Checked = true };
    private readonly DataGridView grid = new() { Dock = DockStyle.Fill };
    private readonly Label lblDurum = new() { Dock = DockStyle.Bottom, Height = 26, ForeColor = Tema.Ikincil, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 0, 0) };

    public YedekPaneli()
    {
        Tema.Grid(grid);

        var pnl = new Panel { Dock = DockStyle.Top, Height = 160, BackColor = Color.White };
        void Lbl(string m, int x, int y) => pnl.Controls.Add(new Label { Text = m, Left = x, Top = y + 3, AutoSize = true, ForeColor = Tema.Yazi });
        Lbl("Yedek klasörü:", 15, 14);
        Lbl("Seçili yedek:", 15, 52);

        Tema.Buton(btnYedekle); btnYedekle.Left = 705; btnYedekle.Top = 10;
        Tema.Buton(btnDosyaSec, 1); btnDosyaSec.Left = 705; btnDosyaSec.Top = 48;
        Tema.Buton(btnDogrula, 1); btnDogrula.Width = 130; btnDogrula.Left = 130; btnDogrula.Top = 86;
        Tema.Buton(btnGeriDon, 2); btnGeriDon.Width = 130; btnGeriDon.Left = 268; btnGeriDon.Top = 86;
        Tema.Buton(btnDosyaSil, 1); btnDosyaSil.Left = 406; btnDosyaSil.Top = 86;
        Tema.Buton(btnYenile, 1); btnYenile.Width = 120; btnYenile.Left = 514; btnYenile.Top = 86;
        pnl.Controls.AddRange(new Control[] { txtKlasor, txtDosya, btnYedekle, btnDosyaSec, btnDogrula, btnGeriDon, btnDosyaSil, btnYenile, chkOnce });

        Controls.Add(grid);
        Controls.Add(lblDurum);
        Controls.Add(pnl);

        btnYedekle.Click += (s, e) => Calistir("Yedek alınıyor...", () => YedekAl(""));
        btnGeriDon.Click += (s, e) => GeriDon();
        btnDogrula.Click += (s, e) => Dogrula();
        btnDosyaSec.Click += (s, e) =>
        {
            using var ofd = new OpenFileDialog { Filter = "SQL Server yedeği (*.bak)|*.bak|Tüm dosyalar|*.*" };
            if (ofd.ShowDialog(FindForm()) == DialogResult.OK) txtDosya.Text = ofd.FileName;
        };
        btnDosyaSil.Click += DosyaSil;
        btnYenile.Click += (s, e) => Listele();
        grid.SelectionChanged += (s, e) =>
        {
            if (grid.SelectedRows.Count > 0)
                txtDosya.Text = grid.SelectedRows[0].Cells["Dosya"].Value?.ToString() ?? "";
        };

        Load += (s, e) =>
        {
            try { txtKlasor.Text = VarsayilanKlasor(); } catch (Exception ex) { lblDurum.Text = "Varsayılan klasör okunamadı: " + ex.Message; }
            Listele();
        };
    }

    private static string VarsayilanKlasor()
    {
        // SQL Server'ın kendi yedek klasörü (servis hesabının yazma izni vardır)
        var o = DbHelper.Scalar("SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS NVARCHAR(500))") as string;
        if (!string.IsNullOrWhiteSpace(o)) return o.TrimEnd('\\');

        var dt = DbHelper.GetTableMaster(
            "DECLARE @p NVARCHAR(500); " +
            @"EXEC master.dbo.xp_instance_regread N'HKEY_LOCAL_MACHINE', N'Software\Microsoft\MSSQLServer\MSSQLServer', N'BackupDirectory', @p OUTPUT; " +
            "SELECT @p AS Klasor;");
        return dt.Rows.Count > 0 && dt.Rows[0][0] != DBNull.Value ? dt.Rows[0][0].ToString()!.TrimEnd('\\') : @"C:\Yedekler";
    }

    private void Listele()
    {
        try
        {
            grid.DataSource = DbHelper.GetTableMaster(
                "SELECT TOP 50 bs.backup_finish_date AS Tarih, " +
                "CAST(bs.backup_size / 1048576.0 AS DECIMAL(10,2)) AS [Boyut (MB)], " +
                "bmf.physical_device_name AS Dosya " +
                "FROM msdb.dbo.backupset bs " +
                "JOIN msdb.dbo.backupmediafamily bmf ON bmf.media_set_id = bs.media_set_id " +
                "WHERE bs.database_name = @db AND bs.type = 'D' " +
                "ORDER BY bs.backup_finish_date DESC",
                new SqlParameter("@db", DbHelper.VeritabaniAdi));
            lblDurum.Text = $"{grid.Rows.Count} yedek kaydı (SQL Server yedek geçmişinden)";
        }
        catch (Exception ex) { lblDurum.Text = "Yedek geçmişi okunamadı: " + ex.Message; }
    }

    /// <summary>İş sürerken imleci bekleme durumuna alır, hatayı gösterir.</summary>
    private void Calistir(string mesaj, Action is_)
    {
        var f = FindForm();
        try
        {
            lblDurum.Text = mesaj;
            Cursor = Cursors.WaitCursor;
            if (f != null) f.Enabled = false;
            Application.DoEvents();
            is_();
        }
        catch (Exception ex) { Tema.Hata(ex); lblDurum.Text = "Hata: " + ex.Message; }
        finally
        {
            Cursor = Cursors.Default;
            if (f != null) f.Enabled = true;
        }
    }

    private string YedekAl(string onEk)
    {
        string klasor = txtKlasor.Text.Trim();
        if (klasor == "") throw new InvalidOperationException("Yedek klasörünü yaz.");
        string dosya = Path.Combine(klasor, $"{onEk}{DbHelper.VeritabaniAdi}_{DateTime.Now:yyyyMMdd_HHmmss}.bak");

        DbHelper.ExecuteMaster(
            $"BACKUP DATABASE [{DbHelper.VeritabaniAdi}] TO DISK = @p WITH INIT, CHECKSUM, NAME = N'{DbHelper.VeritabaniAdi} tam yedek'",
            600, new SqlParameter("@p", dosya));

        SistemLog.Yaz("Yedekleme", DbHelper.VeritabaniAdi, dosya);
        txtDosya.Text = dosya;
        lblDurum.Text = "Yedek alındı: " + dosya;
        Listele();
        if (onEk == "") Tema.Bilgi("Yedek alındı:\n" + dosya);
        return dosya;
    }

    private void Dogrula()
    {
        string dosya = txtDosya.Text.Trim();
        if (dosya == "") { Tema.Uyari("Önce bir yedek dosyası seç."); return; }
        Calistir("Yedek doğrulanıyor...", () =>
        {
            DbHelper.ExecuteMaster("RESTORE VERIFYONLY FROM DISK = @p WITH CHECKSUM", 600, new SqlParameter("@p", dosya));
            SistemLog.Yaz("Yedek doğrulama", DbHelper.VeritabaniAdi, dosya);
            lblDurum.Text = "Yedek sağlam: " + dosya;
            Tema.Bilgi("Yedek dosyası sağlam ve geri yüklenebilir.");
        });
    }

    private void GeriDon()
    {
        string dosya = txtDosya.Text.Trim();
        if (dosya == "") { Tema.Uyari("Önce listeden bir yedek seç ya da dosya seç."); return; }

        var onay = MessageBox.Show(
            "DİKKAT: Veritabanı bu yedeğin alındığı ana döndürülecek.\n" +
            "Yedekten sonra yapılan TÜM değişiklikler (kayıtlar, hesaplar, loglar) kaybolacak.\n" +
            "İşlem sırasında bağlı herkes sistemden atılır ve uygulama giriş ekranına döner.\n\n" +
            dosya + "\n\nDevam edilsin mi?",
            "Yedekten Dön", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
        if (onay != DialogResult.Yes) return;

        bool basarili = false;
        Calistir("Veritabanı geri yükleniyor...", () =>
        {
            if (chkOnce.Checked) YedekAl("oncesi_");   // geri alınabilir olsun diye güvenlik yedeği

            try
            {
                DbHelper.ExecuteMaster(
                    $"ALTER DATABASE [{DbHelper.VeritabaniAdi}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; " +
                    $"RESTORE DATABASE [{DbHelper.VeritabaniAdi}] FROM DISK = @p WITH REPLACE, RECOVERY;",
                    900, new SqlParameter("@p", dosya));
                basarili = true;
            }
            finally
            {
                try { DbHelper.ExecuteMaster($"ALTER DATABASE [{DbHelper.VeritabaniAdi}] SET MULTI_USER", 60); } catch { }
                SqlConnection.ClearAllPools();
            }
        });

        if (!basarili) return;
        SistemLog.Yaz("Geri yükleme", DbHelper.VeritabaniAdi, dosya); // geri yüklenen veritabanına yazılır
        Tema.Bilgi("Veritabanı geri yüklendi. Güvenlik için yeniden giriş yapman gerekiyor.");
        Oturum.YenidenGiris = true;
        FindForm()?.Close();
    }

    private void DosyaSil(object? sender, EventArgs e)
    {
        string dosya = txtDosya.Text.Trim();
        if (dosya == "") { Tema.Uyari("Önce bir yedek dosyası seç."); return; }
        if (!Tema.Onay("Yedek dosyası diskten silinsin mi?\n" + dosya)) return;
        try
        {
            if (!File.Exists(dosya)) { Tema.Uyari("Dosya bu bilgisayarda bulunamadı (zaten silinmiş olabilir)."); return; }
            File.Delete(dosya);
            SistemLog.Yaz("Yedek dosyası silme", DbHelper.VeritabaniAdi, dosya);
            txtDosya.Clear();
            lblDurum.Text = "Dosya silindi (yedek geçmişi kaydı SQL Server'da kalır).";
        }
        catch (Exception ex) { Tema.Hata(ex); }
    }
}
