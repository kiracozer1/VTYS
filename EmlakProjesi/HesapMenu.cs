using Microsoft.Data.SqlClient;

namespace EmlakProjesi;

/// <summary>Panellerin üstüne "Hesap" menüsü (Şifre Değiştir / Çıkış Yap) ekler.
/// Formun içeriği eklendikten SONRA çağrılmalıdır.</summary>
public static class HesapMenu
{
    public static void Ekle(Form f)
    {
        var ms = new MenuStrip { BackColor = Color.White };
        var hesap = new ToolStripMenuItem($"Hesap ({Oturum.KullaniciAdi})");
        hesap.DropDownItems.Add("Şifre Değiştir", null, (s, e) =>
        {
            using var d = new SifreDegistirForm();
            d.ShowDialog(f);
        });
        hesap.DropDownItems.Add("Çıkış Yap", null, (s, e) =>
        {
            Oturum.YenidenGiris = true;
            f.Close();
        });
        ms.Items.Add(hesap);
        f.MainMenuStrip = ms;
        f.Controls.Add(ms);
    }
}

public class SifreDegistirForm : Form
{
    private readonly TextBox txtEski = new() { Left = 150, Top = 20, Width = 200, UseSystemPasswordChar = true };
    private readonly TextBox txtYeni = new() { Left = 150, Top = 55, Width = 200, UseSystemPasswordChar = true };
    private readonly TextBox txtYeni2 = new() { Left = 150, Top = 90, Width = 200, UseSystemPasswordChar = true };
    private readonly Button btnKaydet = new() { Text = "Şifreyi Değiştir", Left = 150, Top = 130, Width = 200 };

    public SifreDegistirForm()
    {
        Text = "Şifre Değiştir";
        Tema.Form(this);
        ClientSize = new Size(380, 190);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        string[] et = { "Eski şifre:", "Yeni şifre:", "Yeni şifre (tekrar):" };
        int[] ust = { 23, 58, 93 };
        for (int i = 0; i < et.Length; i++)
            Controls.Add(new Label { Text = et[i], Left = 20, Top = ust[i], AutoSize = true, ForeColor = Tema.Yazi });

        Tema.Buton(btnKaydet);
        Controls.AddRange(new Control[] { txtEski, txtYeni, txtYeni2, btnKaydet });
        AcceptButton = btnKaydet;
        btnKaydet.Click += Kaydet;
    }

    private void Kaydet(object? sender, EventArgs e)
    {
        if (txtYeni.Text.Length < 4) { Tema.Uyari("Yeni şifre en az 4 karakter olmalı."); return; }
        if (txtYeni.Text != txtYeni2.Text) { Tema.Uyari("Yeni şifreler aynı değil."); return; }
        try
        {
            int n = DbHelper.Execute(
                "UPDATE Kullanicilar SET SifreHash = @yeni WHERE KullaniciID = @id AND SifreHash = @eski",
                new SqlParameter("@yeni", System.Data.SqlDbType.Char, 64) { Value = Guvenlik.Sha256(txtYeni.Text) },
                new SqlParameter("@id", Oturum.KullaniciID),
                new SqlParameter("@eski", System.Data.SqlDbType.Char, 64) { Value = Guvenlik.Sha256(txtEski.Text) });
            if (n == 0) { Tema.Uyari("Eski şifre yanlış."); return; }
            SistemLog.Yaz("Şifre değiştirme", "Kullanicilar", null);
            Tema.Bilgi("Şifren değiştirildi.");
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex) { Tema.Hata(ex); }
    }
}
