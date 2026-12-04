namespace EmlakProjesi;

/// <summary>Sistem yöneticisi paneli. Görünen sekmeler yönetici türüne göre değişir:
/// SuperAdmin: hepsi | KullaniciYoneticisi: hesaplar | VeritabaniYoneticisi: yedek, bakım, aktarım |
/// Denetci: denetim kayıtları, silinmiş kayıtlar, raporlar (sadece okuma).</summary>
public class AdminPaneli : Form
{
    public AdminPaneli()
    {
        Text = $"GREAT ESTATE | Sistem Yönetimi - {Oturum.AdminTuruMetni}";
        Tema.Form(this);
        ClientSize = new Size(1200, 720);
        MinimumSize = new Size(1000, 620);
        StartPosition = FormStartPosition.CenterScreen;

        var baslik = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Tema.Ana };
        baslik.Controls.Add(new Label
        {
            Text = "SİSTEM YÖNETİMİ", Left = 20, Top = 8, AutoSize = true,
            Font = new Font("Segoe UI", 14F, FontStyle.Bold), ForeColor = Color.White
        });
        baslik.Controls.Add(new Label
        {
            Text = $"{Oturum.KullaniciAdi}  |  {Oturum.AdminTuruMetni}", Left = 22, Top = 34, AutoSize = true,
            ForeColor = Color.FromArgb(170, 187, 210)
        });

        var tabs = new TabControl { Dock = DockStyle.Fill };
        void Sekme(string ad, Control c)
        {
            c.Dock = DockStyle.Fill;
            var tp = new TabPage(ad) { BackColor = Tema.Zemin };
            tp.Controls.Add(c);
            tabs.TabPages.Add(tp);
        }

        if (Oturum.KullaniciYonetebilir) Sekme("Kullanıcılar ve Yetkiler", new KullaniciYonetimiPaneli());
        if (Oturum.DbYonetebilir)
        {
            Sekme("Yedekleme", new YedekPaneli());
            Sekme("Veritabanı Bakımı", new BakimPaneli());
        }
        if (Oturum.DenetimGorebilir)
        {
            Sekme("Denetim Kayıtları", new LogPaneli());
            Sekme("Silinmiş Kayıtlar", new SilinmisPaneli());
        }
        if (Oturum.SuperAdmin || Oturum.DenetimGorebilir || Oturum.DbYonetebilir)
            Sekme("Veri ve Raporlar", new VeriYonetimiPaneli());

        // Dock sırası: önce Fill, sonra üst panel; menü en son
        Controls.Add(tabs);
        Controls.Add(baslik);
        HesapMenu.Ekle(this);
    }
}
