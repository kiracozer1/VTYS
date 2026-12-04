
using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace EmlakProjesi;

public class MusteriPaneli : Form
{
    // ================= RENK PALETİ =================

    private readonly Color AnaRenk = Color.FromArgb(24, 39, 61);
    private readonly Color YanMenuRenk = Color.FromArgb(20, 32, 51);
    private readonly Color VurguRenk = Color.FromArgb(45, 125, 220);
    private readonly Color ArkaPlan = Color.FromArgb(244, 247, 251);
    private readonly Color KartRenk = Color.White;
    private readonly Color YaziRenk = Color.FromArgb(45, 55, 72);
    private readonly Color IkincilYazi = Color.FromArgb(125, 137, 153);

    // ================= ANA KONTROLLER =================

    private Panel sidebar = new();
    private Panel header = new();
    private Panel content = new();

    private Label lblSayfaBaslik = new();
    private Label lblSayfaAciklama = new();

    private Button btnIlanlar = new();
    private Button btnIslemler = new();
    private Button btnProfil = new();

    private Panel pnlIlanlar = new();
    private Panel pnlIslemler = new();
    private Panel pnlProfil = new();

    // ================= İLAN FİLTRELERİ =================

    private readonly TextBox txtIlce = new();
    private readonly ComboBox cmbTip = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList
    };

    private readonly ComboBox cmbTur = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList
    };

    private readonly TextBox txtMin = new();
    private readonly TextBox txtMax = new();

    private readonly Button btnAra = new() { Text = "Ara" };
    private readonly Button btnTemizle = new() { Text = "Temizle" };

    private readonly DataGridView gridIlan = YeniGrid();
    private readonly DataGridView gridIslem = YeniGrid();

    // ================= PROFİL =================

    private readonly TextBox txtAd = new();
    private readonly TextBox txtSoyad = new();
    private readonly TextBox txtTelefon = new();
    private readonly TextBox txtEmail = new();

    private readonly Button btnKaydet = new()
    {
        Text = "Değişiklikleri Kaydet"
    };

    // ================= CONSTRUCTOR =================

    public MusteriPaneli()
    {
        Text = "GREAT ESTATE | Müşteri Paneli";
        Size = new Size(1250, 760);
        MinimumSize = new Size(1050, 650);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = ArkaPlan;
        Font = new Font("Segoe UI", 9F);

        cmbTip.Items.AddRange(new object[]
        {
            "(Hepsi)", "Daire", "Villa", "Arsa", "Dukkan", "Ofis"
        });

        cmbTur.Items.AddRange(new object[]
        {
            "(Hepsi)", "Satilik", "Kiralik"
        });

        cmbTip.SelectedIndex = 0;
        cmbTur.SelectedIndex = 0;

        ArayuzOlustur();

        Load += (s, e) =>
        {
            IlanListele();
            IslemListele();
            ProfilYukle();
        };

        btnAra.Click += (s, e) => IlanListele();

        btnTemizle.Click += (s, e) =>
        {
            txtIlce.Clear();
            txtMin.Clear();
            txtMax.Clear();
            cmbTip.SelectedIndex = 0;
            cmbTur.SelectedIndex = 0;
            IlanListele();
        };

        btnKaydet.Click += BtnKaydet_Click;
    }

    // ================= ANA ARAYÜZ =================

    private void ArayuzOlustur()
    {
        // Sabit ve kontrollü ana yerleşim
        TableLayoutPanel anaLayout = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            BackColor = ArkaPlan,
            Margin = Padding.Empty
        };

        anaLayout.ColumnStyles.Add(
            new ColumnStyle(SizeType.Absolute, 235));

        anaLayout.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 100));

        anaLayout.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 90));

        anaLayout.RowStyles.Add(
            new RowStyle(SizeType.Percent, 100));

        sidebar = SidebarOlustur();
        header = HeaderOlustur();

        content = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ArkaPlan,
            Padding = new Padding(24),
            Margin = Padding.Empty
        };

        SayfalarOlustur();

        anaLayout.Controls.Add(sidebar, 0, 0);
        anaLayout.SetRowSpan(sidebar, 2);

        anaLayout.Controls.Add(header, 1, 0);
        anaLayout.Controls.Add(content, 1, 1);

        Controls.Add(anaLayout);

        SayfaGoster("ilan");
    }

    // ================= SIDEBAR =================

    private Panel SidebarOlustur()
    {
        Panel panel = new()
        {
            Dock = DockStyle.Fill,
            BackColor = YanMenuRenk,
            Padding = new Padding(12, 0, 12, 0)
        };

        TableLayoutPanel layout = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 7,
            BackColor = YanMenuRenk
        };

        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 115));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 85));

        // Marka alanı
        Panel logoPanel = new()
        {
            Dock = DockStyle.Fill,
            BackColor = YanMenuRenk
        };

        Label lblLogo = new()
        {
            Text = "GREAT ESTATE",
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            ForeColor = Color.White,
            Dock = DockStyle.Bottom,
            Height = 65,
            TextAlign = ContentAlignment.MiddleCenter
        };

        Label lblLogoAlt = new()
        {
            Text = "EMLAK YÖNETİM SİSTEMİ",
            Font = new Font("Segoe UI", 7, FontStyle.Bold),
            ForeColor = Color.FromArgb(153, 171, 194),
            Dock = DockStyle.Bottom,
            Height = 25,
            TextAlign = ContentAlignment.MiddleCenter
        };

        logoPanel.Controls.Add(lblLogo);
        logoPanel.Controls.Add(lblLogoAlt);

        Label lblMenu = new()
        {
            Text = "ANA MENÜ",
            ForeColor = Color.FromArgb(135, 151, 174),
            Font = new Font("Segoe UI", 8, FontStyle.Bold),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(10, 0, 0, 0)
        };

        btnIlanlar = MenuButonu("▦    İlanlar");
        btnIslemler = MenuButonu("▤    İşlemlerim");
        btnProfil = MenuButonu("◉    Profilim");

        btnIlanlar.Click += (s, e) => SayfaGoster("ilan");

        btnIslemler.Click += (s, e) =>
        {
            IslemListele();
            SayfaGoster("islem");
        };

        btnProfil.Click += (s, e) => SayfaGoster("profil");

        // Kullanıcı bilgileri
        Panel kullaniciPanel = new()
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(28, 43, 64)
        };

        Label lblAvatar = new()
        {
            Text = "M",
            Font = new Font("Segoe UI", 15, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = VurguRenk,
            TextAlign = ContentAlignment.MiddleCenter,
            Size = new Size(42, 42),
            Location = new Point(10, 20)
        };

        Label lblKullanici = new()
        {
            Text = Oturum.KullaniciAdi,
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            ForeColor = Color.White,
            Location = new Point(62, 20),
            Size = new Size(130, 22),
            AutoEllipsis = true
        };

        Label lblRol = new()
        {
            Text = "Müşteri hesabı",
            Font = new Font("Segoe UI", 8),
            ForeColor = Color.FromArgb(158, 175, 197),
            Location = new Point(62, 44),
            AutoSize = true
        };

        kullaniciPanel.Controls.AddRange(new Control[]
        {
            lblAvatar, lblKullanici, lblRol
        });

        layout.Controls.Add(logoPanel, 0, 0);
        layout.Controls.Add(lblMenu, 0, 1);
        layout.Controls.Add(btnIlanlar, 0, 2);
        layout.Controls.Add(btnIslemler, 0, 3);
        layout.Controls.Add(btnProfil, 0, 4);
        layout.Controls.Add(new Panel(), 0, 5);
        layout.Controls.Add(kullaniciPanel, 0, 6);

        panel.Controls.Add(layout);

        return panel;
    }

    private Button MenuButonu(string metin)
    {
        Button btn = new()
        {
            Text = metin,
            Dock = DockStyle.Fill,
            FlatStyle = FlatStyle.Flat,
            BackColor = YanMenuRenk,
            ForeColor = Color.FromArgb(195, 207, 223),
            Font = new Font("Segoe UI", 10),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(15, 0, 0, 0),
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 3, 0, 3)
        };

        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.MouseOverBackColor =
            Color.FromArgb(39, 57, 82);

        return btn;
    }

    // ================= HEADER =================

    private Panel HeaderOlustur()
    {
        Panel panel = new()
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(28, 12, 28, 12)
        };

        TableLayoutPanel layout = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };

        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 42));

        lblSayfaBaslik = new Label
        {
            Text = "İlanlar",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 17, FontStyle.Bold),
            ForeColor = YaziRenk,
            TextAlign = ContentAlignment.MiddleLeft
        };

        lblSayfaAciklama = new Label
        {
            Text = "Satılık ve kiralık emlak ilanlarını keşfedin.",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9),
            ForeColor = IkincilYazi,
            TextAlign = ContentAlignment.MiddleLeft
        };

        layout.Controls.Add(lblSayfaBaslik, 0, 0);
        layout.Controls.Add(lblSayfaAciklama, 0, 1);

        panel.Controls.Add(layout);

        return panel;
    }

    // ================= SAYFA YÖNETİMİ =================

    private void SayfalarOlustur()
    {
        pnlIlanlar = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ArkaPlan
        };

        pnlIslemler = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ArkaPlan,
            Visible = false
        };

        pnlProfil = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ArkaPlan,
            Visible = false
        };

        IlanSayfasiOlustur();
        IslemSayfasiOlustur();
        ProfilSayfasiOlustur();

        content.Controls.Add(pnlIlanlar);
        content.Controls.Add(pnlIslemler);
        content.Controls.Add(pnlProfil);
    }

    private void SayfaGoster(string sayfa)
    {
        pnlIlanlar.Visible = sayfa == "ilan";
        pnlIslemler.Visible = sayfa == "islem";
        pnlProfil.Visible = sayfa == "profil";

        btnIlanlar.BackColor =
            sayfa == "ilan" ? VurguRenk : YanMenuRenk;

        btnIslemler.BackColor =
            sayfa == "islem" ? VurguRenk : YanMenuRenk;

        btnProfil.BackColor =
            sayfa == "profil" ? VurguRenk : YanMenuRenk;

        btnIlanlar.ForeColor = sayfa == "ilan"
            ? Color.White : Color.FromArgb(195, 207, 223);

        btnIslemler.ForeColor = sayfa == "islem"
            ? Color.White : Color.FromArgb(195, 207, 223);

        btnProfil.ForeColor = sayfa == "profil"
            ? Color.White : Color.FromArgb(195, 207, 223);

        switch (sayfa)
        {
            case "ilan":
                lblSayfaBaslik.Text = "İlanlar";
                lblSayfaAciklama.Text =
                    "Satılık ve kiralık emlak ilanlarını keşfedin.";
                break;

            case "islem":
                lblSayfaBaslik.Text = "İşlemlerim";
                lblSayfaAciklama.Text =
                    "Gerçekleştirdiğiniz emlak işlemlerini görüntüleyin.";
                break;

            case "profil":
                lblSayfaBaslik.Text = "Profilim";
                lblSayfaAciklama.Text =
                    "Kişisel bilgilerinizi görüntüleyin ve güncelleyin.";
                break;
        }
    }

    // ================= İLAN SAYFASI =================

    private void IlanSayfasiOlustur()
    {
        TableLayoutPanel ana = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = ArkaPlan
        };

        ana.RowStyles.Add(new RowStyle(SizeType.Absolute, 190));
        ana.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Filtre kartı
        Panel filtreKart = KartPanel();

        TableLayoutPanel filtreLayout = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };

        filtreLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        filtreLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        filtreLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 43));

        Label lblFiltre = BaslikLabel("İlan Filtreleme", 16);
        lblFiltre.Dock = DockStyle.Fill;

        TableLayoutPanel alanlar = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 5,
            RowCount = 1,
            Padding = new Padding(0, 4, 0, 0)
        };

        for (int i = 0; i < 5; i++)
            alanlar.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 20));

        FiltreAlani(alanlar, "İlçe", txtIlce, 0);
        FiltreAlani(alanlar, "Emlak Tipi", cmbTip, 1);
        FiltreAlani(alanlar, "İşlem Türü", cmbTur, 2);
        FiltreAlani(alanlar, "Minimum Fiyat", txtMin, 3);
        FiltreAlani(alanlar, "Maksimum Fiyat", txtMax, 4);

        FlowLayoutPanel butonlar = new()
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 4, 0, 0)
        };

        StilButon(btnAra, VurguRenk, Color.White);
        btnAra.Size = new Size(95, 32);

        StilButon(btnTemizle,
            Color.FromArgb(237, 241, 246), YaziRenk);
        btnTemizle.Size = new Size(95, 32);

        butonlar.Controls.Add(btnAra);
        butonlar.Controls.Add(btnTemizle);

        filtreLayout.Controls.Add(lblFiltre, 0, 0);
        filtreLayout.Controls.Add(alanlar, 0, 1);
        filtreLayout.Controls.Add(butonlar, 0, 2);

        filtreKart.Controls.Add(filtreLayout);

        // İlan tablosu
        Panel tabloKart = KartPanel();

        tabloKart.Padding = new Padding(12);

        TableLayoutPanel tabloLayout = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };

        tabloLayout.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 45));

        tabloLayout.RowStyles.Add(
            new RowStyle(SizeType.Percent, 100));

        Label lblTablo = BaslikLabel("Yayınlanan İlanlar", 16);
        lblTablo.Dock = DockStyle.Fill;

        gridIlan.Dock = DockStyle.Fill;

        tabloLayout.Controls.Add(lblTablo, 0, 0);
        tabloLayout.Controls.Add(gridIlan, 0, 1);

        tabloKart.Controls.Add(tabloLayout);

        ana.Controls.Add(filtreKart, 0, 0);
        ana.Controls.Add(tabloKart, 0, 1);

        pnlIlanlar.Controls.Add(ana);
    }

    private void FiltreAlani(
        TableLayoutPanel layout,
        string baslik,
        Control kontrol,
        int kolon)
    {
        Panel alan = new()
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(5, 0, 5, 0)
        };

        TableLayoutPanel ic = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };

        ic.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
        ic.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Label lbl = new()
        {
            Text = baslik,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 8, FontStyle.Bold),
            ForeColor = YaziRenk,
            TextAlign = ContentAlignment.MiddleLeft
        };

        kontrol.Dock = DockStyle.Fill;
        kontrol.Margin = new Padding(0, 2, 0, 3);
        kontrol.Font = new Font("Segoe UI", 9);

        if (kontrol is TextBox txt)
        {
            txt.BorderStyle = BorderStyle.FixedSingle;
            txt.BackColor = Color.White;
            txt.ForeColor = YaziRenk;
        }

        if (kontrol is ComboBox cmb)
        {
            cmb.BackColor = Color.White;
            cmb.ForeColor = YaziRenk;
        }

        ic.Controls.Add(lbl, 0, 0);
        ic.Controls.Add(kontrol, 0, 1);

        alan.Controls.Add(ic);

        layout.Controls.Add(alan, kolon, 0);
    }

    // ================= İŞLEMLER SAYFASI =================

    private void IslemSayfasiOlustur()
    {
        Panel kart = KartPanel();
        kart.Padding = new Padding(15);

        TableLayoutPanel layout = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };

        layout.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 50));

        layout.RowStyles.Add(
            new RowStyle(SizeType.Percent, 100));

        Label lbl = BaslikLabel("Geçmiş İşlemlerim", 17);
        lbl.Dock = DockStyle.Fill;

        gridIslem.Dock = DockStyle.Fill;

        layout.Controls.Add(lbl, 0, 0);
        layout.Controls.Add(gridIslem, 0, 1);

        kart.Controls.Add(layout);
        pnlIslemler.Controls.Add(kart);
    }

    // ================= PROFİL SAYFASI =================

    private void ProfilSayfasiOlustur()
    {
        // Ortalanmış ve esnek profil kartı
        TableLayoutPanel merkez = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = ArkaPlan
        };

        merkez.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 10));

        merkez.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 80));

        merkez.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 10));

        Panel kart = KartPanel();
        kart.Dock = DockStyle.Fill;
        kart.Padding = new Padding(25);

        TableLayoutPanel form = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 7
        };

        form.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        form.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));

        for (int i = 0; i < 4; i++)
            form.RowStyles.Add(new RowStyle(SizeType.Percent, 1));

        form.RowStyles.Add(new RowStyle(SizeType.Absolute, 65));

        Label lblBaslik = BaslikLabel("Kişisel Bilgiler", 18);
        lblBaslik.Dock = DockStyle.Fill;

        Label lblAciklama = new()
        {
            Text = "Hesap bilgilerinizi buradan güncelleyebilirsiniz.",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9),
            ForeColor = IkincilYazi,
            TextAlign = ContentAlignment.MiddleLeft
        };

        ProfilSatiri(form, "Ad", txtAd, 2);
        ProfilSatiri(form, "Soyad", txtSoyad, 3);
        ProfilSatiri(form, "Telefon", txtTelefon, 4);
        ProfilSatiri(form, "E-posta", txtEmail, 5);

        StilButon(btnKaydet, VurguRenk, Color.White);
        btnKaydet.Dock = DockStyle.Fill;
        btnKaydet.Margin = new Padding(0, 12, 0, 0);

        form.Controls.Add(lblBaslik, 0, 0);
        form.Controls.Add(lblAciklama, 0, 1);
        form.Controls.Add(btnKaydet, 0, 6);

        kart.Controls.Add(form);

        merkez.Controls.Add(kart, 1, 0);

        pnlProfil.Controls.Add(merkez);
    }

    private void ProfilSatiri(
        TableLayoutPanel form,
        string baslik,
        TextBox txt,
        int satir)
    {
        TableLayoutPanel satirLayout = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 4, 0, 4)
        };

        satirLayout.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 27));

        satirLayout.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 73));

        Label lbl = new()
        {
            Text = baslik,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            ForeColor = YaziRenk,
            TextAlign = ContentAlignment.MiddleLeft
        };

        txt.Dock = DockStyle.Fill;
        txt.Margin = new Padding(3, 7, 3, 7);
        txt.Font = new Font("Segoe UI", 10);
        txt.BorderStyle = BorderStyle.FixedSingle;
        txt.BackColor = Color.White;
        txt.ForeColor = YaziRenk;

        satirLayout.Controls.Add(lbl, 0, 0);
        satirLayout.Controls.Add(txt, 1, 0);

        form.Controls.Add(satirLayout, 0, satir);
    }

    // ================= VERİTABANI: İLANLAR =================

    private void IlanListele()
    {
        try
        {
            gridIlan.DataSource = DbHelper.CallSP("sp_EmlakAra",
                new SqlParameter("@Ilce", Bos(txtIlce.Text)),
                new SqlParameter("@EmlakTipi", Sec(cmbTip)),
                new SqlParameter("@IslemTuru", Sec(cmbTur)),
                new SqlParameter("@MinFiyat", Sayi(txtMin.Text)),
                new SqlParameter("@MaxFiyat", Sayi(txtMax.Text)),
                new SqlParameter("@Durum", "Aktif"));

            foreach (var kolon in new[]
            {
                "EmlakID", "Sahip", "Durum"
            })
            {
                if (gridIlan.Columns[kolon] != null)
                    gridIlan.Columns[kolon]!.Visible = false;
            }

            Baslik(gridIlan, "Baslik", "İlan Başlığı");
            Baslik(gridIlan, "EmlakTipi", "Emlak Tipi");
            Baslik(gridIlan, "IslemTuru", "İşlem Türü");
            Baslik(gridIlan, "Metrekare", "m²");
            Baslik(gridIlan, "OdaSayisi", "Oda Sayısı");
        }
        catch (Exception ex)
        {
            Hata(ex);
        }
    }

    // ================= VERİTABANI: İŞLEMLER =================

    private void IslemListele()
    {
        try
        {
            gridIslem.DataSource = DbHelper.GetTable(
                "SELECT i.IslemTarihi AS Tarih, i.IslemTuru AS Tur, e.Baslik AS Emlak, i.Tutar " +
                "FROM Islemler i JOIN Emlaklar e ON e.EmlakID = i.EmlakID " +
                "WHERE i.MusteriID = @id ORDER BY i.IslemTarihi DESC",
                new SqlParameter("@id", Oturum.MusteriID ?? 0));
        }
        catch (Exception ex)
        {
            Hata(ex);
        }
    }

    // ================= VERİTABANI: PROFİL =================

    private void ProfilYukle()
    {
        try
        {
            var dt = DbHelper.GetTable(
                "SELECT Ad, Soyad, Telefon, Email FROM Musteriler WHERE MusteriID = @id",
                new SqlParameter("@id", Oturum.MusteriID ?? 0));

            if (dt.Rows.Count == 0)
                return;

            var r = dt.Rows[0];

            txtAd.Text = r["Ad"].ToString();
            txtSoyad.Text = r["Soyad"].ToString();
            txtTelefon.Text = r["Telefon"].ToString();
            txtEmail.Text = r["Email"].ToString();
        }
        catch (Exception ex)
        {
            Hata(ex);
        }
    }

    private void BtnKaydet_Click(object? sender, EventArgs e)
    {
        if (txtAd.Text.Trim() == "" || txtSoyad.Text.Trim() == "")
        {
            MessageBox.Show(
                "Ad ve soyad boş olamaz.",
                "Uyarı",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);

            return;
        }

        try
        {
            DbHelper.Execute(
                "UPDATE Musteriler SET Ad=@ad, Soyad=@soyad, Telefon=@tel, Email=@mail WHERE MusteriID=@id",
                new SqlParameter("@ad", txtAd.Text.Trim()),
                new SqlParameter("@soyad", txtSoyad.Text.Trim()),
                new SqlParameter("@tel", Bos(txtTelefon.Text)),
                new SqlParameter("@mail", Bos(txtEmail.Text)),
                new SqlParameter("@id", Oturum.MusteriID ?? 0));

            MessageBox.Show(
                "Bilgilerin başarıyla güncellendi.",
                "GREAT ESTATE",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            Hata(ex);
        }
    }

    // ================= TASARIM YARDIMCILARI =================

    private Panel KartPanel()
    {
        return new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = KartRenk,
            Margin = new Padding(0, 0, 0, 12),
            Padding = new Padding(15)
        };
    }

    private Label BaslikLabel(string metin, int boyut)
    {
        return new Label
        {
            Text = metin,
            Font = new Font("Segoe UI", boyut, FontStyle.Bold),
            ForeColor = YaziRenk,
            TextAlign = ContentAlignment.MiddleLeft
        };
    }

    private void StilButon(
        Button btn,
        Color arkaPlan,
        Color yazi)
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderSize = 0;
        btn.BackColor = arkaPlan;
        btn.ForeColor = yazi;
        btn.Font = new Font("Segoe UI", 9, FontStyle.Bold);
        btn.Cursor = Cursors.Hand;
    }

    private static DataGridView YeniGrid()
    {
        return new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowHeadersVisible = false,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            GridColor = Color.FromArgb(235, 239, 244),
            EnableHeadersVisualStyles = false,
            ColumnHeadersHeight = 45,
            RowTemplate = { Height = 42 },

            ColumnHeadersDefaultCellStyle =
            {
                BackColor = Color.FromArgb(244, 247, 251),
                ForeColor = Color.FromArgb(65, 78, 96),
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                SelectionBackColor = Color.FromArgb(244, 247, 251),
                SelectionForeColor = Color.FromArgb(65, 78, 96),
                Padding = new Padding(8)
            },

            DefaultCellStyle =
            {
                BackColor = Color.White,
                ForeColor = Color.FromArgb(45, 55, 72),
                Font = new Font("Segoe UI", 9),
                SelectionBackColor = Color.FromArgb(225, 238, 252),
                SelectionForeColor = Color.FromArgb(30, 65, 110),
                Padding = new Padding(8)
            },

            AlternatingRowsDefaultCellStyle =
            {
                BackColor = Color.FromArgb(249, 251, 253)
            }
        };
    }

    private static void Baslik(
        DataGridView grid,
        string kolon,
        string metin)
    {
        if (grid.Columns[kolon] != null)
            grid.Columns[kolon]!.HeaderText = metin;
    }

    private static object Bos(string s)
    {
        return string.IsNullOrWhiteSpace(s)
            ? DBNull.Value
            : (object)s.Trim();
    }

    private static object Sec(ComboBox c)
    {
        return c.SelectedIndex <= 0
            ? DBNull.Value
            : (object)(c.SelectedItem?.ToString() ?? "");
    }

    private static object Sayi(string s)
    {
        return decimal.TryParse(s, out var d)
            ? d
            : DBNull.Value;
    }

    private static void Hata(Exception ex)
    {
        MessageBox.Show(
            ex.Message,
            "GREAT ESTATE - Hata",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }
}
