namespace EmlakProjesi;

public class MainForm : Form
{
    public MainForm()
    {
        Text = $"Emlak Sistemi - {Oturum.KullaniciAdi} ({Oturum.Rol})";
        ClientSize = new Size(720, 420);
        StartPosition = FormStartPosition.CenterScreen;

        // Yetkileri ekranda göster (test için; sonra kaldırabilirsin)
        Controls.Add(new Label
        {
            Left = 20, Top = 15, AutoSize = true,
            Text = $"Hoş geldin {Oturum.KullaniciAdi}   |   Okuma {Ev(Oturum.Okuma)}   Ekleme {Ev(Oturum.Ekleme)}   " +
                   $"Güncelleme {Ev(Oturum.Guncelleme)}   Silme {Ev(Oturum.Silme)}"
        });

        var panel = new FlowLayoutPanel { Left = 20, Top = 55, Width = 680, Height = 340 };
        Controls.Add(panel);

        // Modül düğmeleri: şimdilik sadece yer tutucu, sonraki adımlarda formlara bağlanacak
        Ekle(panel, "Müşteriler", Oturum.Okuma);
        Ekle(panel, "Emlaklar", Oturum.Okuma);
        Ekle(panel, "Danışmanlar", Oturum.Okuma);
        Ekle(panel, "İşlemler (Satış/Kiralama)", Oturum.Okuma);
        Ekle(panel, "Raporlar", Oturum.Okuma);
        Ekle(panel, "Import / Export", Oturum.Okuma);
        Ekle(panel, "Yedekle / Yedekten Dön", Oturum.IsAdmin);
        Ekle(panel, "Kullanıcı Yönetimi", Oturum.IsAdmin); // sadece Admin
    }

    private static string Ev(bool b) => b ? "✔" : "✖";

    private static void Ekle(FlowLayoutPanel panel, string metin, bool aktif)
    {
        var btn = new Button { Text = metin, Width = 200, Height = 60, Enabled = aktif, Margin = new Padding(8) };
        btn.Click += (s, e) => MessageBox.Show($"{metin} ekranı sonraki adımda yapılacak.");
        panel.Controls.Add(btn);
    }
}
