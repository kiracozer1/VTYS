using System.Data;
using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Microsoft.Data.SqlClient;

namespace EmlakProjesi;

/// <summary>Veri aktarımı: dosyadan (CSV / TXT / XLSX) tabloya İÇE aktarma ve tablodan dosyaya DIŞA aktarma.</summary>
public class AktarimForm : Form
{
    private static readonly CultureInfo Tr = new("tr-TR");

    // İçe aktarılabilir tablolar: (kolon, tip s=metin i=tam d=ondalık, zorunlu)
    private static readonly Dictionary<string, (string Ad, char Tip, bool Zorunlu)[]> Tanimlar = new()
    {
        ["Musteriler"] = new[] { ("Ad", 's', true), ("Soyad", 's', true), ("Telefon", 's', false), ("Email", 's', false), ("MusteriTipi", 's', true) },
        ["Danismanlar"] = new[] { ("Ad", 's', true), ("Soyad", 's', true), ("Telefon", 's', false), ("Email", 's', false), ("KomisyonOrani", 'd', false) },
        ["Emlaklar"] = new[]
        {
            ("Baslik", 's', true), ("EmlakTipi", 's', true), ("IslemTuru", 's', true), ("Fiyat", 'd', true), ("Metrekare", 'i', true),
            ("OdaSayisi", 's', false), ("Il", 's', true), ("Ilce", 's', true), ("Adres", 's', false), ("Durum", 's', false),
            ("SahipMusteriID", 'i', true), ("DanismanID", 'i', true)
        }
    };

    private static readonly Dictionary<string, string> Ornekler = new()
    {
        ["Musteriler"] = "Veli;Aksoy;0541 000 00 00;veli@mail.com;Alici",
        ["Danismanlar"] = "Naz;Kara;0536 000 00 00;naz@emlak.com;2,5",
        ["Emlaklar"] = "Ornek 2+1 Daire;Daire;Satilik;3500000;100;2+1;İstanbul;Kadıköy;Moda Mah.;Aktif;1;1"
    };

    // İçe aktarma
    private readonly ComboBox cmbHedef = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
    private readonly TextBox txtYol = new() { Width = 420, ReadOnly = true };
    private readonly Button btnDosya = new() { Text = "Dosya Seç..." };
    private readonly Button btnSablon = new() { Text = "Şablon Kaydet" };
    private readonly Button btnAktar = new() { Text = "İçe Aktar" };
    private readonly DataGridView gridOnizleme = new() { Dock = DockStyle.Fill };
    private readonly TextBox txtSonuc = new() { Dock = DockStyle.Bottom, Height = 130, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical };
    private DataTable? dosya;

    // Dışa aktarma
    private readonly ComboBox cmbKaynak = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
    private readonly Button btnGoster = new() { Text = "Göster" };
    private readonly Button btnDisa = new() { Text = "Dışa Aktar (Excel/CSV)" };
    private readonly DataGridView gridDisa = new() { Dock = DockStyle.Fill };

    public AktarimForm()
    {
        Text = "Veri Aktarımı (Import / Export)";
        Tema.Form(this);
        ClientSize = new Size(1050, 660);
        StartPosition = FormStartPosition.CenterParent;
        Tema.Grid(gridOnizleme);
        Tema.Grid(gridDisa);

        cmbHedef.Items.AddRange(new object[] { "Musteriler", "Danismanlar", "Emlaklar" });
        cmbHedef.SelectedIndex = 0;
        cmbKaynak.Items.AddRange(new object[] { "Musteriler", "Danismanlar", "Emlaklar", "Islemler" });
        cmbKaynak.SelectedIndex = 0;

        // ---- İçe aktar sekmesi ----
        var pnlUst = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 80, Padding = new Padding(8, 8, 0, 0), BackColor = Color.White };
        Tema.Buton(btnDosya, 1); Tema.Buton(btnSablon, 1); btnSablon.Width = 120; Tema.Buton(btnAktar);
        btnAktar.Enabled = Oturum.Ekleme;
        pnlUst.Controls.Add(Tema.Etiket("Hedef tablo:", true));
        pnlUst.Controls.Add(cmbHedef);
        pnlUst.Controls.Add(btnSablon);
        pnlUst.Controls.Add(Tema.Etiket("Dosya:", true));
        pnlUst.Controls.Add(txtYol);
        pnlUst.Controls.Add(btnDosya);
        pnlUst.Controls.Add(btnAktar);

        var tpIce = new TabPage("İçe Aktar");
        txtSonuc.Text = "Dosya biçimi: CSV/TXT (ayraç ; , veya sekme) ya da XLSX. İlk satır sütun adları olmalı.\r\n" +
                        "Ondalık ayırıcı virgüldür (örn. 2,5). Önce 'Şablon Kaydet' ile örnek dosya alabilirsin.";
        tpIce.Controls.Add(gridOnizleme);
        tpIce.Controls.Add(txtSonuc);
        tpIce.Controls.Add(pnlUst);

        // ---- Dışa aktar sekmesi ----
        var pnlDisa = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(8, 8, 0, 0), BackColor = Color.White };
        Tema.Buton(btnGoster, 1); Tema.Buton(btnDisa); btnDisa.Width = 190;
        pnlDisa.Controls.Add(Tema.Etiket("Tablo:", true));
        pnlDisa.Controls.Add(cmbKaynak);
        pnlDisa.Controls.Add(btnGoster);
        pnlDisa.Controls.Add(btnDisa);
        var tpDisa = new TabPage("Dışa Aktar");
        tpDisa.Controls.Add(gridDisa);
        tpDisa.Controls.Add(pnlDisa);

        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(tpIce);
        tabs.TabPages.Add(tpDisa);
        Controls.Add(tabs);

        btnDosya.Click += BtnDosya_Click;
        btnSablon.Click += BtnSablon_Click;
        btnAktar.Click += BtnAktar_Click;
        btnGoster.Click += (s, e) => DisaGoster();
        btnDisa.Click += (s, e) =>
        {
            if (gridDisa.DataSource == null) DisaGoster();
            Disa.Aktar(gridDisa.DataSource as DataTable, cmbKaynak.Text, this);
        };
        cmbKaynak.SelectedIndexChanged += (s, e) => DisaGoster();
        Load += (s, e) => DisaGoster();
    }

    // ================== Dışa aktarma ==================
    private void DisaGoster()
    {
        try
        {
            // tablo adı sabit listeden geliyor (kullanıcı girişi değil)
            gridDisa.DataSource = DbHelper.GetTable($"SELECT * FROM {cmbKaynak.Text}");
        }
        catch (Exception ex) { Tema.Hata(ex); }
    }

    // ================== İçe aktarma ==================
    private void BtnSablon_Click(object? sender, EventArgs e)
    {
        string tablo = cmbHedef.Text;
        using var sfd = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = $"{tablo}_sablon.csv" };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;
        string baslik = string.Join(";", Tanimlar[tablo].Select(t => t.Ad));
        File.WriteAllText(sfd.FileName, baslik + "\r\n" + Ornekler[tablo] + "\r\n", new UTF8Encoding(true));
        Tema.Bilgi("Şablon kaydedildi. İçindeki örnek satırı kendi verinle değiştirip içe aktarabilirsin.");
    }

    private void BtnDosya_Click(object? sender, EventArgs e)
    {
        using var ofd = new OpenFileDialog { Filter = "Veri dosyaları (*.csv;*.txt;*.xlsx)|*.csv;*.txt;*.xlsx" };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            dosya = Oku(ofd.FileName);
            txtYol.Text = ofd.FileName;
            gridOnizleme.DataSource = dosya;
            txtSonuc.Text = $"{dosya.Rows.Count} satır okundu. Kontrol edip 'İçe Aktar'a bas.";
        }
        catch (Exception ex) { Tema.Hata(ex); }
    }

    private void BtnAktar_Click(object? sender, EventArgs e)
    {
        if (!Oturum.Ekleme) return;
        if (dosya == null || dosya.Rows.Count == 0) { Tema.Uyari("Önce bir dosya seç."); return; }

        string tablo = cmbHedef.Text;
        var tanim = Tanimlar[tablo];
        var eksik = tanim.Where(t => t.Zorunlu && !dosya.Columns.Contains(t.Ad)).Select(t => t.Ad).ToList();
        if (eksik.Count > 0) { Tema.Uyari("Dosyada zorunlu sütun(lar) eksik: " + string.Join(", ", eksik)); return; }
        if (!Tema.Onay($"{dosya.Rows.Count} satır '{tablo}' tablosuna eklensin mi?")) return;

        int basarili = 0, satirNo = 1;
        var hatalar = new List<string>();
        foreach (DataRow r in dosya.Rows)
        {
            satirNo++; // başlık 1. satır
            try
            {
                var kolonlar = new List<string>();
                var prm = new List<SqlParameter>();
                foreach (var (ad, tip, zorunlu) in tanim)
                {
                    if (!dosya.Columns.Contains(ad)) continue;
                    string s = (r[ad]?.ToString() ?? "").Trim();
                    if (s == "")
                    {
                        if (zorunlu) throw new FormatException($"'{ad}' boş olamaz.");
                        continue; // boş isteğe bağlı alan: veritabanı varsayılanı kullanılır
                    }
                    object deger = s;
                    if (tip == 'i')
                    {
                        if (!int.TryParse(s, NumberStyles.Integer, Tr, out var iv)) throw new FormatException($"'{ad}' tam sayı olmalı: {s}");
                        deger = iv;
                    }
                    else if (tip == 'd')
                    {
                        if (!decimal.TryParse(s, NumberStyles.Number, Tr, out var dv)) throw new FormatException($"'{ad}' sayı olmalı: {s}");
                        deger = dv;
                    }
                    kolonlar.Add(ad);
                    prm.Add(new SqlParameter("@" + ad, deger));
                }
                DbHelper.Execute(
                    $"INSERT INTO {tablo} ({string.Join(", ", kolonlar)}) VALUES ({string.Join(", ", kolonlar.Select(k => "@" + k))})",
                    prm.ToArray());
                basarili++;
            }
            catch (Exception ex) { hatalar.Add($"Satır {satirNo}: {ex.Message}"); }
        }

        SistemLog.Yaz("İçe aktarma", tablo, $"{basarili} satır eklendi, {hatalar.Count} hatalı");
        var sb = new StringBuilder();
        sb.AppendLine($"Tamamlandı: {basarili} satır tabloya yazıldı, {hatalar.Count} satır hatalı.");
        foreach (var h in hatalar.Take(50)) sb.AppendLine(h);
        txtSonuc.Text = sb.ToString().Replace("\r\n", "\n").Replace("\n", "\r\n");
    }

    // ================== Dosya okuma ==================
    private static DataTable Oku(string yol)
    {
        List<string[]> satirlar;
        if (yol.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            satirlar = new List<string[]>();
            using var wb = new XLWorkbook(yol);
            var aralik = wb.Worksheet(1).RangeUsed();
            if (aralik != null)
                foreach (var row in aralik.Rows())
                    satirlar.Add(row.Cells().Select(c => c.GetString().Trim()).ToArray());
        }
        else satirlar = CsvOku(yol);

        if (satirlar.Count == 0) throw new InvalidDataException("Dosya boş.");

        var dt = new DataTable();
        foreach (var b in satirlar[0])
        {
            string ad = b.Trim();
            if (ad == "") ad = "Kolon" + (dt.Columns.Count + 1);
            while (dt.Columns.Contains(ad)) ad += "_";
            dt.Columns.Add(ad, typeof(string));
        }
        for (int i = 1; i < satirlar.Count; i++)
        {
            var yeni = dt.NewRow();
            for (int j = 0; j < dt.Columns.Count; j++)
                yeni[j] = j < satirlar[i].Length ? satirlar[i][j] : "";
            dt.Rows.Add(yeni);
        }
        return dt;
    }

    private static List<string[]> CsvOku(string yol)
    {
        byte[] b = File.ReadAllBytes(yol);
        string text;
        try { text = new UTF8Encoding(false, true).GetString(b); }
        catch (DecoderFallbackException)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            text = Encoding.GetEncoding(1254).GetString(b); // Türkçe Windows (Excel "CSV" varsayılanı)
        }
        if (text.Length > 0 && text[0] == '\uFEFF') text = text[1..];

        string ilk = text.Split('\n')[0];
        char ayrac = new[] { ';', ',', '\t' }.OrderByDescending(c => ilk.Count(x => x == c)).First();

        var satirlar = new List<string[]>();
        var alan = new StringBuilder();
        var satir = new List<string>();
        bool tirnak = false;
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            if (tirnak)
            {
                if (ch == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"') { alan.Append('"'); i++; }
                    else tirnak = false;
                }
                else alan.Append(ch);
            }
            else if (ch == '"') tirnak = true;
            else if (ch == ayrac) { satir.Add(alan.ToString().Trim()); alan.Clear(); }
            else if (ch == '\n' || ch == '\r')
            {
                if (ch == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                satir.Add(alan.ToString().Trim());
                alan.Clear();
                if (satir.Any(x => x != "")) satirlar.Add(satir.ToArray());
                satir = new List<string>();
            }
            else alan.Append(ch);
        }
        if (alan.Length > 0 || satir.Count > 0)
        {
            satir.Add(alan.ToString().Trim());
            if (satir.Any(x => x != "")) satirlar.Add(satir.ToArray());
        }
        return satirlar;
    }
}
