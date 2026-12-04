using System.Data;
using Microsoft.Data.SqlClient;

namespace EmlakProjesi;

/// <summary>Müşterinin kendi hesabını oluşturduğu ekran (sp_MusteriKayit).</summary>
public class KayitForm : Form
{
    private readonly TextBox txtAd = new() { Left = 140, Top = 20, Width = 200 };
    private readonly TextBox txtSoyad = new() { Left = 140, Top = 55, Width = 200 };
    private readonly TextBox txtTelefon = new() { Left = 140, Top = 90, Width = 200 };
    private readonly TextBox txtEmail = new() { Left = 140, Top = 125, Width = 200 };
    private readonly TextBox txtKullanici = new() { Left = 140, Top = 170, Width = 200 };
    private readonly TextBox txtSifre = new() { Left = 140, Top = 205, Width = 200, UseSystemPasswordChar = true };
    private readonly TextBox txtSifre2 = new() { Left = 140, Top = 240, Width = 200, UseSystemPasswordChar = true };
    private readonly Button btnKayit = new() { Text = "Kayıt Ol", Left = 140, Top = 280, Width = 200, Height = 32 };

    public string KayitliKullanici { get; private set; } = "";

    public KayitForm()
    {
        Text = "Müşteri Kaydı";
        ClientSize = new Size(380, 330);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        string[] etiketler = { "Ad:", "Soyad:", "Telefon:", "E-posta:", "Kullanıcı adı:", "Şifre:", "Şifre (tekrar):" };
        int[] ust = { 23, 58, 93, 128, 173, 208, 243 };
        for (int i = 0; i < etiketler.Length; i++)
            Controls.Add(new Label { Text = etiketler[i], Left = 20, Top = ust[i], AutoSize = true });

        Controls.AddRange(new Control[] { txtAd, txtSoyad, txtTelefon, txtEmail, txtKullanici, txtSifre, txtSifre2, btnKayit });
        AcceptButton = btnKayit;
        btnKayit.Click += BtnKayit_Click;
    }

    private void BtnKayit_Click(object? sender, EventArgs e)
    {
        if (txtAd.Text.Trim() == "" || txtSoyad.Text.Trim() == "" || txtKullanici.Text.Trim() == "")
        { Uyari("Ad, soyad ve kullanıcı adı boş olamaz."); return; }
        if (txtSifre.Text.Length < 4)
        { Uyari("Şifre en az 4 karakter olmalı."); return; }
        if (txtSifre.Text != txtSifre2.Text)
        { Uyari("Şifreler aynı değil."); return; }
        if (txtEmail.Text.Trim() != "" && !txtEmail.Text.Contains('@'))
        { Uyari("E-posta adresi geçersiz."); return; }

        try
        {
            DbHelper.ExecuteSP("sp_MusteriKayit",
                new SqlParameter("@Ad", txtAd.Text.Trim()),
                new SqlParameter("@Soyad", txtSoyad.Text.Trim()),
                new SqlParameter("@Telefon", Bos(txtTelefon.Text)),
                new SqlParameter("@Email", Bos(txtEmail.Text)),
                new SqlParameter("@KullaniciAdi", SqlDbType.NVarChar, 50) { Value = txtKullanici.Text.Trim() },
                new SqlParameter("@SifreHash", SqlDbType.Char, 64) { Value = Guvenlik.Sha256(txtSifre.Text) });

            KayitliKullanici = txtKullanici.Text.Trim();
            MessageBox.Show("Kaydın oluşturuldu. Şimdi giriş yapabilirsin.", "Bilgi",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
        }
        catch (SqlException ex)
        {
            // 50003: kullanıcı adı zaten var (SP'nin THROW mesajı)
            MessageBox.Show(ex.Message, "Kayıt yapılamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static object Bos(string s) => string.IsNullOrWhiteSpace(s) ? DBNull.Value : (object)s.Trim();
    private static void Uyari(string m) => MessageBox.Show(m, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
}
