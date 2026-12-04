using System.Data;
using Microsoft.Data.SqlClient;

namespace EmlakProjesi;

/// <summary>Hesap açma, yetki verme, pasifleştirme, şifre sıfırlama, silme.
/// Süper Yönetici ve Kullanıcı Yöneticisi görür. Yönetici hesaplarını sadece Süper Yönetici değiştirebilir.</summary>
public class KullaniciYonetimiPaneli : UserControl
{
    private readonly DataGridView grid = new() { Dock = DockStyle.Fill };
    private readonly TextBox txtFiltre = new() { Width = 180 };
    private readonly Button btnAra = new() { Text = "Ara" };

    private readonly TextBox txtKullanici = new() { Left = 130, Top = 14, Width = 190 };
    private readonly TextBox txtSifre = new() { Left = 440, Top = 14, Width = 190, UseSystemPasswordChar = true };
    private readonly ComboBox cmbRol = new() { Left = 130, Top = 50, Width = 190, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox cmbAdminTuru = new() { Left = 440, Top = 50, Width = 190, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly CheckBox chkOkuma = new() { Text = "Okuma", Left = 130, Top = 90, AutoSize = true, Checked = true };
    private readonly CheckBox chkEkleme = new() { Text = "Ekleme", Left = 230, Top = 90, AutoSize = true };
    private readonly CheckBox chkGuncelleme = new() { Text = "Güncelleme", Left = 330, Top = 90, AutoSize = true };
    private readonly CheckBox chkSilme = new() { Text = "Silme", Left = 450, Top = 90, AutoSize = true };
    private readonly CheckBox chkAktif = new() { Text = "Hesap aktif", Left = 540, Top = 90, AutoSize = true, Checked = true };

    private readonly Button btnOlustur = new() { Text = "Yeni Hesap Oluştur" };
    private readonly Button btnGuncelle = new() { Text = "Yetkileri Kaydet" };
    private readonly Button btnSifre = new() { Text = "Şifre Sıfırla" };
    private readonly Button btnSil = new() { Text = "Hesabı Sil" };
    private readonly Button btnTemizle = new() { Text = "Temizle" };

    private int seciliID;
    private string seciliRol = "";
    private string seciliAdminTuru = "";

    private static readonly string[] AdminTurleri = { "SuperAdmin", "KullaniciYoneticisi", "VeritabaniYoneticisi", "Denetci" };

    public KullaniciYonetimiPaneli()
    {
        Tema.Grid(grid);
        cmbRol.Items.AddRange(new object[] { "Kullanici", "Admin", "Musteri" });
        cmbRol.SelectedIndex = 0;
        cmbAdminTuru.Items.AddRange(AdminTurleri);
        cmbAdminTuru.SelectedIndex = 1;

        var pnlUst = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(8, 8, 0, 0), BackColor = Color.White };
        Tema.Buton(btnAra, 1);
        pnlUst.Controls.Add(Tema.Etiket("Ara (ad / rol):", true));
        pnlUst.Controls.Add(txtFiltre);
        pnlUst.Controls.Add(btnAra);

        var pnlAlt = new Panel { Dock = DockStyle.Bottom, Height = 200, BackColor = Color.White };
        void Lbl(string m, int x, int y) => pnlAlt.Controls.Add(new Label { Text = m, Left = x, Top = y + 3, AutoSize = true, ForeColor = Tema.Yazi });
        Lbl("Kullanıcı adı:", 15, 14); Lbl("Şifre:", 345, 14);
        Lbl("Rol:", 15, 50); Lbl("Yönetici türü:", 345, 50);
        Lbl("Yetkiler:", 15, 90);
        pnlAlt.Controls.AddRange(new Control[] { txtKullanici, txtSifre, cmbRol, cmbAdminTuru, chkOkuma, chkEkleme, chkGuncelleme, chkSilme, chkAktif });

        Tema.Buton(btnOlustur); btnOlustur.Width = 150;
        Tema.Buton(btnGuncelle); btnGuncelle.Width = 140;
        Tema.Buton(btnSifre, 1);
        Tema.Buton(btnSil, 2);
        Tema.Buton(btnTemizle, 1);
        int x = 15;
        foreach (var b in new[] { btnOlustur, btnGuncelle, btnSifre, btnSil, btnTemizle })
        {
            b.Left = x; b.Top = 135;
            pnlAlt.Controls.Add(b);
            x += b.Width + 8;
        }

        Controls.Add(grid);
        Controls.Add(pnlAlt);
        Controls.Add(pnlUst);

        cmbRol.SelectedIndexChanged += (s, e) => cmbAdminTuru.Enabled = cmbRol.Text == "Admin" && seciliID == 0 || cmbRol.Text == "Admin" && Oturum.SuperAdmin;
        btnAra.Click += (s, e) => Listele();
        btnTemizle.Click += (s, e) => Temizle();
        btnOlustur.Click += Olustur;
        btnGuncelle.Click += Guncelle;
        btnSifre.Click += SifreSifirla;
        btnSil.Click += Sil;
        grid.SelectionChanged += Grid_SelectionChanged;

        Load += (s, e) => Listele();
    }

  
private void Listele()
{
    try
    {
        string q = txtFiltre.Text.Trim();

        grid.DataSource = DbHelper.GetTable(
            @"SELECT
                k.KullaniciID,
                k.KullaniciAdi AS [Kullanıcı],
                k.Rol,
                k.AdminTuru AS [Yönetici türü],
                k.AktifMi AS Aktif,
                ISNULL(y.Okuma, 0) AS Okuma,
                ISNULL(y.Ekleme, 0) AS Ekleme,
                ISNULL(y.Guncelleme, 0) AS [Güncelleme],
                ISNULL(y.Silme, 0) AS Silme,
                LTRIM(RTRIM(
                    ISNULL(m.Ad, '') + ' ' + ISNULL(m.Soyad, '')
                )) AS [Bağlı müşteri],
                k.KayitTarihi AS [Kayıt tarihi]
            FROM dbo.Kullanicilar AS k
            LEFT JOIN dbo.KullaniciYetkileri AS y
                ON y.KullaniciID = k.KullaniciID
            LEFT JOIN dbo.Musteriler AS m
                ON m.KullaniciID = k.KullaniciID
            WHERE
                @q = N''
                OR k.KullaniciAdi LIKE N'%' + @q + N'%'
                OR k.Rol LIKE N'%' + @q + N'%'
                OR ISNULL(k.AdminTuru, '') LIKE N'%' + @q + N'%'
            ORDER BY
                CASE k.Rol
                    WHEN 'Admin' THEN 1
                    WHEN 'Kullanici' THEN 2
                    WHEN 'Musteri' THEN 3
                    ELSE 4
                END,
                k.KullaniciAdi;",
            new SqlParameter("@q", SqlDbType.NVarChar, 100)
            {
                Value = q
            }
        );

        if (grid.Columns["KullaniciID"] != null)
            grid.Columns["KullaniciID"]!.Visible = false;

        if (grid.Columns["Kullanıcı"] != null)
            grid.Columns["Kullanıcı"]!.HeaderText = "Kullanıcı Adı";

        if (grid.Columns["Yönetici türü"] != null)
            grid.Columns["Yönetici türü"]!.HeaderText = "Yönetici Türü";

        if (grid.Columns["Kayıt tarihi"] != null)
            grid.Columns["Kayıt tarihi"]!.DefaultCellStyle.Format = "dd.MM.yyyy HH:mm";

        grid.ClearSelection();
        Temizle();
    }
    catch (Exception ex)
    {
        Tema.Hata(ex);
    }
}


    private void Grid_SelectionChanged(object? sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) return;
        var r = grid.SelectedRows[0];
        seciliID = Convert.ToInt32(r.Cells["KullaniciID"].Value);
        seciliRol = r.Cells["Rol"].Value?.ToString() ?? "";
        seciliAdminTuru = r.Cells["Yönetici türü"].Value?.ToString() ?? "";

        txtKullanici.Text = r.Cells["Kullanıcı"].Value?.ToString() ?? "";
        txtKullanici.Enabled = false;
        txtSifre.Clear();
        cmbRol.SelectedItem = seciliRol;
        cmbRol.Enabled = false;                         // rol hesap açıldıktan sonra değiştirilemez
        cmbAdminTuru.SelectedItem = seciliAdminTuru == "" ? null : seciliAdminTuru;
        cmbAdminTuru.Enabled = seciliRol == "Admin" && Oturum.SuperAdmin;
        chkOkuma.Checked = Convert.ToBoolean(r.Cells["Okuma"].Value);
        chkEkleme.Checked = Convert.ToBoolean(r.Cells["Ekleme"].Value);
        chkGuncelleme.Checked = Convert.ToBoolean(r.Cells["Güncelleme"].Value);
        chkSilme.Checked = Convert.ToBoolean(r.Cells["Silme"].Value);
        chkAktif.Checked = Convert.ToBoolean(r.Cells["Aktif"].Value);
    }

    private void Temizle()
    {
        seciliID = 0; seciliRol = ""; seciliAdminTuru = "";
        txtKullanici.Clear(); txtKullanici.Enabled = true;
        txtSifre.Clear();
        cmbRol.Enabled = true; cmbRol.SelectedIndex = 0;
        cmbAdminTuru.SelectedIndex = 1; cmbAdminTuru.Enabled = false;
        chkOkuma.Checked = true; chkEkleme.Checked = chkGuncelleme.Checked = chkSilme.Checked = false;
        chkAktif.Checked = true;
        grid.ClearSelection();
    }

    // ---------- Kurallar ----------
    private bool Yonetebilir()
    {
        if (seciliID == 0) { Tema.Uyari("Önce listeden bir hesap seç."); return false; }
        if (seciliRol == "Admin" && !Oturum.SuperAdmin)
        {
            Tema.Uyari("Yönetici hesaplarını sadece Süper Yönetici düzenleyebilir.");
            return false;
        }
        return true;
    }

    /// <summary>Seçili hesap sistemdeki son aktif Süper Yönetici mi? (kilitlenmeyi önler)</summary>
   private bool SonSuperAdminMi()
{
    if (seciliAdminTuru != "SuperAdmin")
        return false;

    int n = Convert.ToInt32(DbHelper.Scalar(
        @"SELECT COUNT(*)
          FROM dbo.Kullanicilar
          WHERE Rol = N'Admin'
            AND AdminTuru = N'SuperAdmin'
            AND AktifMi = 1
            AND KullaniciID <> @id",
        new SqlParameter("@id", seciliID)));

    return n == 0;
}

    // ---------- İşlemler ----------
private void Olustur(object? sender, EventArgs e)
{
    string rol = cmbRol.Text;
    string kullaniciAdi = txtKullanici.Text.Trim();

    if (rol == "Musteri")
    {
        Tema.Uyari("Müşteri hesapları kayıt ekranından oluşturulur.");
        return;
    }

    if (rol == "Admin" && !Oturum.SuperAdmin)
    {
        Tema.Uyari("Yönetici hesabını sadece Süper Yönetici oluşturabilir.");
        return;
    }

    if (string.IsNullOrWhiteSpace(kullaniciAdi))
    {
        Tema.Uyari("Kullanıcı adı boş olamaz.");
        return;
    }

    if (txtSifre.Text.Length < 4)
    {
        Tema.Uyari("Şifre en az 4 karakter olmalıdır.");
        return;
    }

    if (rol == "Admin" && cmbAdminTuru.SelectedIndex < 0)
    {
        Tema.Uyari("Yönetici türünü seçmelisin.");
        return;
    }

    try
    {
        object adminTuru = rol == "Admin"
            ? cmbAdminTuru.Text
            : DBNull.Value;

        DbHelper.ExecuteSP(
            "sp_KullaniciOlustur",

            new SqlParameter("@KullaniciAdi", SqlDbType.NVarChar, 50)
            {
                Value = kullaniciAdi
            },

            new SqlParameter("@SifreHash", SqlDbType.Char, 64)
            {
                Value = Guvenlik.Sha256(txtSifre.Text)
            },

            new SqlParameter("@Rol", SqlDbType.NVarChar, 20)
            {
                Value = rol
            },

            new SqlParameter("@AdminTuru", SqlDbType.NVarChar, 30)
            {
                Value = adminTuru
            },

            new SqlParameter("@Okuma", SqlDbType.Bit)
            {
                Value = chkOkuma.Checked
            },

            new SqlParameter("@Ekleme", SqlDbType.Bit)
            {
                Value = chkEkleme.Checked
            },

            new SqlParameter("@Guncelleme", SqlDbType.Bit)
            {
                Value = chkGuncelleme.Checked
            },

            new SqlParameter("@Silme", SqlDbType.Bit)
            {
                Value = chkSilme.Checked
            }
        );

        SistemLog.Yaz(
            "Hesap oluşturma",
            "Kullanicilar",
            $"{kullaniciAdi} ({rol})"
        );

        Listele();

        Tema.Bilgi("Hesap başarıyla oluşturuldu.");
    }
    catch (SqlException ex)
    {
        Tema.Uyari(ex.Message);
    }
    catch (Exception ex)
    {
        Tema.Hata(ex);
    }
}
 private void Guncelle(object? sender, EventArgs e)
{
    if (!Yonetebilir())
        return;

    string yeniTur = seciliRol == "Admin"
        ? cmbAdminTuru.Text
        : "";

    if (seciliRol == "Admin" &&
        !AdminTurleri.Contains(yeniTur))
    {
        Tema.Uyari("Geçerli bir yönetici türü seçmelisin.");
        return;
    }

    if (seciliID == Oturum.KullaniciID &&
        (!chkAktif.Checked || yeniTur != seciliAdminTuru))
    {
        Tema.Uyari("Kendi hesabını pasifleştiremez veya yönetici türünü değiştiremezsin.");
        return;
    }

    try
    {
        if (seciliAdminTuru == "SuperAdmin" &&
            (!chkAktif.Checked || yeniTur != "SuperAdmin") &&
            SonSuperAdminMi())
        {
            Tema.Uyari(
                "Son aktif Süper Yönetici hesabı değiştirilemez. Önce başka bir Süper Yönetici oluştur."
            );
            return;
        }

        object adminTuru = seciliRol == "Admin"
            ? yeniTur
            : DBNull.Value;

        DbHelper.ExecuteSP(
            "sp_KullaniciGuncelle",

            new SqlParameter("@KullaniciID", SqlDbType.Int)
            {
                Value = seciliID
            },

            new SqlParameter("@AdminTuru", SqlDbType.NVarChar, 30)
            {
                Value = adminTuru
            },

            new SqlParameter("@AktifMi", SqlDbType.Bit)
            {
                Value = chkAktif.Checked
            },

            new SqlParameter("@Okuma", SqlDbType.Bit)
            {
                Value = chkOkuma.Checked
            },

            new SqlParameter("@Ekleme", SqlDbType.Bit)
            {
                Value = chkEkleme.Checked
            },

            new SqlParameter("@Guncelleme", SqlDbType.Bit)
            {
                Value = chkGuncelleme.Checked
            },

            new SqlParameter("@Silme", SqlDbType.Bit)
            {
                Value = chkSilme.Checked
            }
        );

        SistemLog.Yaz(
            "Yetki güncelleme",
            "Kullanicilar",
            $"{txtKullanici.Text} aktif={chkAktif.Checked}"
        );

        Listele();

        Tema.Bilgi("Hesap başarıyla güncellendi.");
    }
    catch (SqlException ex)
    {
        Tema.Uyari(ex.Message);
    }
    catch (Exception ex)
    {
        Tema.Hata(ex);
    }
}
    private void SifreSifirla(object? sender, EventArgs e)
    {
        if (!Yonetebilir()) return;
        if (txtSifre.Text.Length < 4) { Tema.Uyari("Yeni şifreyi 'Şifre' kutusuna yaz (en az 4 karakter)."); return; }
        try
        {
            DbHelper.Execute("UPDATE Kullanicilar SET SifreHash = @h WHERE KullaniciID = @id",
                new SqlParameter("@h", SqlDbType.Char, 64) { Value = Guvenlik.Sha256(txtSifre.Text) },
                new SqlParameter("@id", seciliID));
            SistemLog.Yaz("Şifre sıfırlama", "Kullanicilar", txtKullanici.Text);
            txtSifre.Clear();
            Tema.Bilgi("Şifre sıfırlandı.");
        }
        catch (Exception ex) { Tema.Hata(ex); }
    }

    private void Sil(object? sender, EventArgs e)
    {
        if (!Yonetebilir()) return;
        if (seciliID == Oturum.KullaniciID) { Tema.Uyari("Kendi hesabını silemezsin."); return; }
        try
        {
            if (SonSuperAdminMi()) { Tema.Uyari("Son Süper Yönetici hesabı silinemez."); return; }
            if (!Tema.Onay($"'{txtKullanici.Text}' hesabı silinsin mi? (Bağlı müşteri kaydı silinmez, sadece hesabı kalkar.)")) return;
            DbHelper.Execute("DELETE FROM Kullanicilar WHERE KullaniciID = @id", new SqlParameter("@id", seciliID));
            SistemLog.Yaz("Hesap silme", "Kullanicilar", txtKullanici.Text);
            Listele();
        }
        catch (Exception ex) { Tema.Hata(ex); }
    }
}
