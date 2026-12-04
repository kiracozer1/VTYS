using System.Data;
using System.Globalization;
using Microsoft.Data.SqlClient;

namespace EmlakProjesi;

/// <summary>5 farklı rapor (hepsi stored procedure ile). Ekrandaki rapor Excel/CSV olarak kaydedilebilir.</summary>
public class ReportForm : Form
{
    private static readonly CultureInfo Tr = new("tr-TR");

    private readonly ComboBox cmbRapor = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 340 };
    private readonly Button btnCalistir = new() { Text = "Raporla" };
    private readonly Button btnAktar = new() { Text = "Excel / CSV Kaydet" };
    private readonly DataGridView grid = new() { Dock = DockStyle.Fill };
    private readonly Label lblSonuc = new() { Dock = DockStyle.Bottom, Height = 24, ForeColor = Tema.Ikincil, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 0, 0) };
    private readonly Panel pnlParam = new() { Dock = DockStyle.Top, Height = 54, BackColor = Color.White };
    private readonly FlowLayoutPanel[] gruplar = new FlowLayoutPanel[5];

    // Rapor 1: müşteri arama (ad / soyad)
    private readonly TextBox txtAd = new() { Width = 150 };
    private readonly TextBox txtSoyad = new() { Width = 150 };
    // Rapor 2: emlak arama
    private readonly TextBox txtIlce = new() { Width = 120 };
    private readonly ComboBox cmbTip = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 95 };
    private readonly ComboBox cmbTur = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 95 };
    private readonly ComboBox cmbDurum = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100 };
    private readonly TextBox txtMin = new() { Width = 90 };
    private readonly TextBox txtMax = new() { Width = 90 };
    // Rapor 3: danışman komisyon
    private readonly CheckBox chkTarih = new() { Text = "Tarih aralığı kullan", AutoSize = true, Margin = new Padding(8, 8, 8, 0) };
    private readonly DateTimePicker dtBas = new() { Format = DateTimePickerFormat.Short, Width = 110 };
    private readonly DateTimePicker dtBit = new() { Format = DateTimePickerFormat.Short, Width = 110 };
    // Rapor 5: aylık işlem
    private readonly NumericUpDown numYil = new() { Minimum = 0, Maximum = 2100, Value = 0, Width = 80 };

    private DataTable? son;

    public ReportForm()
    {
        Text = "Raporlar";
        Tema.Form(this);
        ClientSize = new Size(1100, 680);
        StartPosition = FormStartPosition.CenterParent;
        Tema.Grid(grid);

        cmbRapor.Items.AddRange(new object[]
        {
            "1) Müşteri arama (ad / soyad) – sp_MusteriAra",
            "2) Emlak arama (ilçe, tip, fiyat...) – sp_EmlakAra",
            "3) Danışman komisyon raporu – sp_DanismanKomisyonRaporu",
            "4) İlçeye göre emlak özeti – sp_IlceRaporu",
            "5) Aylık işlem raporu – sp_AylikIslemRaporu"
        });
        cmbTip.Items.AddRange(new object[] { "(Hepsi)", "Daire", "Villa", "Arsa", "Dukkan", "Ofis" });
        cmbTur.Items.AddRange(new object[] { "(Hepsi)", "Satilik", "Kiralik" });
        cmbDurum.Items.AddRange(new object[] { "(Hepsi)", "Aktif", "Satildi", "Kiralandi", "Pasif" });
        cmbTip.SelectedIndex = cmbTur.SelectedIndex = cmbDurum.SelectedIndex = 0;
        dtBas.Value = new DateTime(DateTime.Today.Year, 1, 1);

        gruplar[0] = Grup(Tema.Etiket("Ad:"), txtAd, Tema.Etiket("Soyad:"), txtSoyad,
                          Tema.Etiket("(boş bırakılan kutu filtre dışıdır: sadece ad, sadece soyad veya ikisi birden)"));
        gruplar[1] = Grup(Tema.Etiket("İlçe:"), txtIlce, Tema.Etiket("Tip:"), cmbTip, Tema.Etiket("Tür:"), cmbTur,
                          Tema.Etiket("Durum:"), cmbDurum, Tema.Etiket("Min fiyat:"), txtMin, Tema.Etiket("Max fiyat:"), txtMax);
        gruplar[2] = Grup(chkTarih, Tema.Etiket("Başlangıç:"), dtBas, Tema.Etiket("Bitiş:"), dtBit);
        gruplar[3] = Grup(Tema.Etiket("Bu raporda filtre yok: ilçe ve işlem türüne göre emlak sayısı ile fiyat özeti."));
        gruplar[4] = Grup(Tema.Etiket("Yıl (0 = tüm yıllar):"), numYil);
        foreach (var g in gruplar) pnlParam.Controls.Add(g);

        var pnlUst = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(8, 8, 0, 0), BackColor = Color.White };
        Tema.Buton(btnCalistir); Tema.Buton(btnAktar, 1); btnAktar.Width = 160;
        pnlUst.Controls.Add(Tema.Etiket("Rapor:", true));
        pnlUst.Controls.Add(cmbRapor);
        pnlUst.Controls.Add(btnCalistir);
        pnlUst.Controls.Add(btnAktar);

        // Dock sırası: Fill, Bottom, sonra üst paneller (pnlUst en üstte)
        Controls.Add(grid);
        Controls.Add(lblSonuc);
        Controls.Add(pnlParam);
        Controls.Add(pnlUst);

        cmbRapor.SelectedIndexChanged += (s, e) =>
        {
            for (int i = 0; i < gruplar.Length; i++) gruplar[i].Visible = i == cmbRapor.SelectedIndex;
        };
        cmbRapor.SelectedIndex = 0;
        AcceptButton = btnCalistir;
        btnCalistir.Click += (s, e) => Calistir();
        btnAktar.Click += (s, e) => Disa.Aktar(son, "Rapor", this);
    }

    private static FlowLayoutPanel Grup(params Control[] kontroller)
    {
        var f = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(4, 8, 0, 0), Visible = false, WrapContents = false };
        f.Controls.AddRange(kontroller);
        return f;
    }

    private void Calistir()
    {
        try
        {
            DataTable dt;
            switch (cmbRapor.SelectedIndex)
            {
                case 0:
                    dt = DbHelper.CallSP("sp_MusteriAra", P("@Ad", txtAd.Text), P("@Soyad", txtSoyad.Text));
                    break;
                case 1:
                    dt = DbHelper.CallSP("sp_EmlakAra",
                        P("@Ilce", txtIlce.Text), P("@EmlakTipi", Sec(cmbTip)), P("@IslemTuru", Sec(cmbTur)),
                        P("@MinFiyat", Say(txtMin.Text)), P("@MaxFiyat", Say(txtMax.Text)), P("@Durum", Sec(cmbDurum)));
                    break;
                case 2:
                    dt = DbHelper.CallSP("sp_DanismanKomisyonRaporu",
                        P("@Baslangic", chkTarih.Checked ? dtBas.Value.Date : DBNull.Value),
                        P("@Bitis", chkTarih.Checked ? dtBit.Value.Date : DBNull.Value));
                    break;
                case 3:
                    dt = DbHelper.CallSP("sp_IlceRaporu");
                    break;
                default:
                    dt = DbHelper.CallSP("sp_AylikIslemRaporu", P("@Yil", numYil.Value == 0 ? DBNull.Value : (int)numYil.Value));
                    break;
            }

            grid.DataSource = dt;
            foreach (DataGridViewColumn c in grid.Columns)
                if (c.ValueType == typeof(decimal)) c.DefaultCellStyle.Format = "N2";
            son = dt;
            lblSonuc.Text = $"{dt.Rows.Count} satır";
            SistemLog.Yaz("Rapor", cmbRapor.Text.Split('–')[0].Trim(), $"{dt.Rows.Count} satır");
        }
        catch (Exception ex) { Tema.Hata(ex); }
    }

    private static SqlParameter P(string ad, object? v)
    {
        if (v is string s) v = string.IsNullOrWhiteSpace(s) ? DBNull.Value : s.Trim();
        return new SqlParameter(ad, v ?? DBNull.Value);
    }

    private static object Sec(ComboBox c) => c.SelectedIndex <= 0 ? DBNull.Value : (object)(c.SelectedItem?.ToString() ?? "");
    private static object Say(string s) => decimal.TryParse(s, NumberStyles.Number, Tr, out var d) ? d : DBNull.Value;
}
