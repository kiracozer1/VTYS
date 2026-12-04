using System.Data;
using Microsoft.Data.SqlClient;

namespace EmlakProjesi;

public class LoginForm : Form
{
    private readonly TextBox txtKullanici = new() { Left = 130, Top = 30, Width = 200 };
    private readonly TextBox txtSifre = new() { Left = 130, Top = 70, Width = 200, UseSystemPasswordChar = true };
    private readonly Button btnGiris = new() { Text = "Giriş Yap", Left = 130, Top = 110, Width = 200, Height = 32 };
    private readonly Button btnKayit = new() { Text = "Müşteri misin? Kayıt Ol", Left = 130, Top = 150, Width = 200, Height = 28 };

    public LoginForm()
    {
        Text = "Emlak Sistemi - Giriş";
        ClientSize = new Size(380, 200);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        Controls.Add(new Label { Text = "Kullanıcı adı:", Left = 20, Top = 33, AutoSize = true });
        Controls.Add(new Label { Text = "Şifre:", Left = 20, Top = 73, AutoSize = true });
        Controls.AddRange(new Control[] { txtKullanici, txtSifre, btnGiris, btnKayit });

        AcceptButton = btnGiris; // Enter tuşu giriş yapar
        btnGiris.Click += BtnGiris_Click;
        btnKayit.Click += BtnKayit_Click;
    }

    private void BtnKayit_Click(object? sender, EventArgs e)
    {
        using var f = new KayitForm();
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            txtKullanici.Text = f.KayitliKullanici; // kayıttan sonra kullanıcı adı hazır gelir
            txtSifre.Clear();
            txtSifre.Focus();
        }
    }

    private void BtnGiris_Click(object? sender, EventArgs e)
    {
        string kullanici = txtKullanici.Text.Trim();
        if (kullanici == "" || txtSifre.Text == "")
        {
            MessageBox.Show("Kullanıcı adı ve şifre boş olamaz.", "Uyarı",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            var dt = DbHelper.CallSP("sp_KullaniciGiris",
                new SqlParameter("@KullaniciAdi", SqlDbType.NVarChar, 50) { Value = kullanici },
                new SqlParameter("@SifreHash", SqlDbType.Char, 64) { Value = Guvenlik.Sha256(txtSifre.Text) });

            if (dt.Rows.Count == 0)
            {
                MessageBox.Show("Kullanıcı adı veya şifre hatalı.", "Giriş başarısız",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                txtSifre.Clear();
                txtSifre.Focus();
                return;
            }

            Oturum.Yukle(dt.Rows[0]);
            DialogResult = DialogResult.OK;
        }
        catch (SqlException ex)
        {
            MessageBox.Show("Veritabanına bağlanılamadı.\n" +
                "DbHelper.cs içindeki sunucu adını (ConnectionString) kontrol et.\n\n" + ex.Message,
                "Bağlantı hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
