using System.Data;
using System.Globalization;
using Microsoft.Data.SqlClient;

namespace EmlakProjesi;

public enum AlanTipi { Metin, Tam, Ondalik, Tarih, Secim, Liste }
public enum FiltreTipi { Yok, Icerir, Esit, Aralik }

/// <summary>Bir tablo kolonunun ekrandaki tanımı (etiket, tür, zorunluluk, filtre).</summary>
public class Alan
{
    public string Kolon = "";
    public string Etiket = "";
    public AlanTipi Tip = AlanTipi.Metin;
    public bool Zorunlu;
    public string[]? Secenekler;       // Secim: sabit seçenekler
    public string? ListeSql;           // Liste: "SELECT Deger, Metin FROM ..." (yabancı anahtar seçimi)
    public FiltreTipi Filtre = FiltreTipi.Yok;
    public bool SadeceEklemede;        // kayıt eklenirken girilir, güncellemede değiştirilemez
    public object? Varsayilan;         // boş bırakılırsa gönderilecek değer (null = NULL)
}

public class VeriAyar
{
    public string Baslik = "";
    public string Tablo = "";
    public string Pk = "";
    public string ListeSql = "";       // ana tablo "t" takma adıyla: SELECT t.*, ... FROM Tablo t ...
    public string SiralaSql = "";
    public Alan[] Alanlar = Array.Empty<Alan>();
    public string[] Gizli = Array.Empty<string>();
    public string? SilSp;              // varsa silme bu SP ile yapılır (@<Pk>, @Kullanici)
    public List<(string Metin, Action<int> Islem)> EkDugmeler = new();
}

/// <summary>Tek bir form kodu ile Müşteri / Emlak / Danışman / İşlem ekranlarının hepsini üretir:
/// filtreleme, listeleme, ekleme, güncelleme, silme, yetkiye göre düğmeler, denetim kaydı.</summary>
public class VeriFormu : Form
{
    private static readonly CultureInfo Tr = new("tr-TR");

    private readonly VeriAyar ayar;
    private readonly DataGridView grid = new();
    private readonly Dictionary<string, Control> girdi = new();
    private readonly Dictionary<string, Control> fMin = new();
    private readonly Dictionary<string, Control> fMax = new();
    private readonly Button btnAra = new() { Text = "Ara" };
    private readonly Button btnFiltreTemizle = new() { Text = "Filtreyi Temizle" };
    private readonly Button btnYeni = new() { Text = "Yeni / Temizle" };
    private readonly Button btnEkle = new() { Text = "Ekle" };
    private readonly Button btnGuncelle = new() { Text = "Güncelle" };
    private readonly Button btnSil = new() { Text = "Sil" };
    private readonly Label lblSayi = new() { Dock = DockStyle.Bottom, Height = 24, ForeColor = Tema.Ikincil, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 0, 0) };
    private int seciliID;

    public VeriFormu(VeriAyar a)
    {
        ayar = a;
        Text = a.Baslik;
        Tema.Form(this);
        ClientSize = new Size(1180, 740);
        MinimumSize = new Size(1000, 620);
        StartPosition = FormStartPosition.CenterParent;

        Tema.Grid(grid);
        grid.Dock = DockStyle.Fill;

        // ---------- Üst panel: filtreler ----------
        var pnlUst = new FlowLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true, Padding = new Padding(8, 6, 8, 6), BackColor = Color.White
        };
        foreach (var al in a.Alanlar.Where(x => x.Filtre != FiltreTipi.Yok))
        {
            pnlUst.Controls.Add(Tema.Etiket(al.Etiket + ":"));
            if (al.Filtre == FiltreTipi.Aralik)
            {
                var mn = YeniGirdi(al, true); mn.Width = 90;
                var mx = YeniGirdi(al, true); mx.Width = 90;
                fMin[al.Kolon] = mn; fMax[al.Kolon] = mx;
                pnlUst.Controls.Add(Tema.Etiket("min"));
                pnlUst.Controls.Add(mn);
                pnlUst.Controls.Add(Tema.Etiket("max"));
                pnlUst.Controls.Add(mx);
            }
            else
            {
                var c = YeniGirdi(al, true);
                fMin[al.Kolon] = c;
                pnlUst.Controls.Add(c);
            }
        }
        Tema.Buton(btnAra); Tema.Buton(btnFiltreTemizle, 1); btnFiltreTemizle.Width = 130;
        pnlUst.Controls.Add(btnAra);
        pnlUst.Controls.Add(btnFiltreTemizle);

        // ---------- Alt panel: kayıt alanları ----------
        int satir = (a.Alanlar.Length + 1) / 2;
        var pnlAlt = new Panel { Dock = DockStyle.Bottom, Height = satir * 36 + 80, BackColor = Color.White };
        for (int i = 0; i < a.Alanlar.Length; i++)
        {
            var al = a.Alanlar[i];
            int kol = i % 2, sat = i / 2;
            var lbl = new Label
            {
                Text = al.Etiket + (al.Zorunlu ? " *" : "") + ":",
                Left = 15 + kol * 570, Top = 17 + sat * 36, AutoSize = true, ForeColor = Tema.Yazi
            };
            var c = YeniGirdi(al, false);
            c.Left = 140 + kol * 570; c.Top = 12 + sat * 36; c.Width = 260;
            girdi[al.Kolon] = c;
            pnlAlt.Controls.Add(lbl);
            pnlAlt.Controls.Add(c);
        }

        int by = satir * 36 + 28;
        var dugmeler = new List<Button> { btnYeni, btnEkle, btnGuncelle, btnSil };
        Tema.Buton(btnYeni, 1); Tema.Buton(btnEkle); Tema.Buton(btnGuncelle); Tema.Buton(btnSil, 2);
        foreach (var (metin, islem) in a.EkDugmeler)
        {
            var b = new Button { Text = metin };
            Tema.Buton(b, 1); b.Width = 130;
            var islemKopya = islem;
            b.Click += (s, e) =>
            {
                if (seciliID == 0) Tema.Uyari("Önce listeden bir kayıt seç.");
                else islemKopya(seciliID);
            };
            dugmeler.Add(b);
        }
        int x = 15;
        foreach (var b in dugmeler)
        {
            b.Left = x; b.Top = by;
            pnlAlt.Controls.Add(b);
            x += b.Width + 8;
        }

        // Dock sırası önemli: önce Fill, sonra kenar panelleri
        Controls.Add(grid);
        Controls.Add(lblSayi);
        Controls.Add(pnlAlt);
        Controls.Add(pnlUst);

        // Yetkiye göre düğmeler
        btnEkle.Enabled = Oturum.Ekleme;
        btnGuncelle.Enabled = Oturum.Guncelleme;
        btnSil.Enabled = Oturum.Silme;

        AcceptButton = btnAra;
        Load += (s, e) => Listele();
        btnAra.Click += (s, e) => Listele();
        btnFiltreTemizle.Click += (s, e) => { FiltreTemizle(); Listele(); };
        btnYeni.Click += (s, e) => Temizle();
        btnEkle.Click += BtnEkle_Click;
        btnGuncelle.Click += BtnGuncelle_Click;
        btnSil.Click += BtnSil_Click;
        grid.SelectionChanged += Grid_SelectionChanged;
    }

    // ================== Kontrol üretimi ==================
    private Control YeniGirdi(Alan a, bool filtre)
    {
        switch (a.Tip)
        {
            case AlanTipi.Secim:
            {
                var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 };
                if (filtre) c.Items.Add("(Hepsi)");
                c.Items.AddRange(a.Secenekler ?? Array.Empty<string>());
                if (c.Items.Count > 0) c.SelectedIndex = 0;
                return c;
            }
            case AlanTipi.Liste:
            {
                var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
                var dt = DbHelper.GetTable(a.ListeSql ?? "SELECT 0 AS Deger, '' AS Metin WHERE 1 = 0");
                if (filtre)
                {
                    var r = dt.NewRow();
                    r["Deger"] = DBNull.Value;
                    r["Metin"] = "(Hepsi)";
                    dt.Rows.InsertAt(r, 0);
                }
                c.DisplayMember = "Metin";
                c.ValueMember = "Deger";
                c.DataSource = dt;
                return c;
            }
            case AlanTipi.Tarih:
                return new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 120 };
            default:
                return new TextBox { Width = 140 };
        }
    }

    // ================== Değer okuma / yazma ==================
    private object? Deger(Alan a, Control c)
    {
        switch (a.Tip)
        {
            case AlanTipi.Secim:
                return (c as ComboBox)?.SelectedItem?.ToString();
            case AlanTipi.Liste:
                var sv = (c as ComboBox)?.SelectedValue;
                return sv == null || sv is DBNull ? null : sv;
            case AlanTipi.Tarih:
                return ((DateTimePicker)c).Value.Date;
            default:
                string s = c.Text.Trim();
                if (s == "") return null;
                if (a.Tip == AlanTipi.Tam)
                {
                    if (int.TryParse(s, NumberStyles.Integer, Tr, out var i)) return i;
                    throw new FormatException($"{a.Etiket}: tam sayı olmalı.");
                }
                if (a.Tip == AlanTipi.Ondalik)
                {
                    if (decimal.TryParse(s, NumberStyles.Number, Tr, out var d)) return d;
                    throw new FormatException($"{a.Etiket}: sayı olmalı (ondalık ayırıcı virgül).");
                }
                return s;
        }
    }

    private void GirdiYaz(Alan a, Control c, object? v)
    {
        bool bos = v == null || v is DBNull;
        switch (a.Tip)
        {
            case AlanTipi.Secim:
                var cs = (ComboBox)c;
                if (bos) cs.SelectedIndex = cs.Items.Count > 0 ? 0 : -1;
                else cs.SelectedItem = v!.ToString();
                break;
            case AlanTipi.Liste:
                var cl = (ComboBox)c;
                if (bos) cl.SelectedIndex = cl.Items.Count > 0 ? 0 : -1;
                else cl.SelectedValue = v!;
                break;
            case AlanTipi.Tarih:
                ((DateTimePicker)c).Value = bos ? DateTime.Today : Convert.ToDateTime(v);
                break;
            default:
                c.Text = bos ? "" : v is decimal dm ? dm.ToString("0.##", Tr) : Convert.ToString(v, Tr) ?? "";
                break;
        }
    }

    // ================== Listeleme / filtre ==================
    private void Listele()
    {
        try
        {
            var kosullar = new List<string>();
            var prm = new List<SqlParameter>();

            foreach (var a in ayar.Alanlar.Where(x => x.Filtre != FiltreTipi.Yok))
            {
                var c = fMin[a.Kolon];
                switch (a.Filtre)
                {
                    case FiltreTipi.Icerir:
                        string s = c.Text.Trim();
                        if (s != "")
                        {
                            kosullar.Add($"t.{a.Kolon} LIKE @f_{a.Kolon}");
                            prm.Add(new SqlParameter($"@f_{a.Kolon}", "%" + s + "%"));
                        }
                        break;
                    case FiltreTipi.Esit:
                        object? v = null;
                        if (c is ComboBox cb)
                        {
                            if (a.Tip == AlanTipi.Secim) v = cb.SelectedIndex > 0 ? cb.SelectedItem?.ToString() : null;
                            else v = cb.SelectedValue is null or DBNull ? null : cb.SelectedValue;
                        }
                        else if (c.Text.Trim() != "") v = c.Text.Trim();
                        if (v != null)
                        {
                            kosullar.Add($"t.{a.Kolon} = @f_{a.Kolon}");
                            prm.Add(new SqlParameter($"@f_{a.Kolon}", v));
                        }
                        break;
                    case FiltreTipi.Aralik:
                        if (decimal.TryParse(c.Text, NumberStyles.Number, Tr, out var mn))
                        {
                            kosullar.Add($"t.{a.Kolon} >= @fmin_{a.Kolon}");
                            prm.Add(new SqlParameter($"@fmin_{a.Kolon}", mn));
                        }
                        if (decimal.TryParse(fMax[a.Kolon].Text, NumberStyles.Number, Tr, out var mx))
                        {
                            kosullar.Add($"t.{a.Kolon} <= @fmax_{a.Kolon}");
                            prm.Add(new SqlParameter($"@fmax_{a.Kolon}", mx));
                        }
                        break;
                }
            }

            string sql = ayar.ListeSql
                + (kosullar.Count > 0 ? " WHERE " + string.Join(" AND ", kosullar) : "")
                + " " + ayar.SiralaSql;

            var dt = DbHelper.GetTable(sql, prm.ToArray());
            grid.DataSource = dt;

            foreach (var g in ayar.Gizli.Append(ayar.Pk))
                if (grid.Columns[g] != null) grid.Columns[g]!.Visible = false;
            foreach (var a in ayar.Alanlar)
                if (grid.Columns[a.Kolon] != null) grid.Columns[a.Kolon]!.HeaderText = a.Etiket;
            foreach (DataGridViewColumn col in grid.Columns)
                if (col.ValueType == typeof(decimal)) col.DefaultCellStyle.Format = "N2";

            lblSayi.Text = $"{dt.Rows.Count} kayıt";
            Temizle();
        }
        catch (Exception ex) { Tema.Hata(ex); }
    }

    private void FiltreTemizle()
    {
        foreach (var c in fMin.Values.Concat(fMax.Values))
        {
            if (c is TextBox tb) tb.Clear();
            else if (c is ComboBox cb && cb.Items.Count > 0) cb.SelectedIndex = 0;
        }
    }

    private void Grid_SelectionChanged(object? sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) return;
        var r = grid.SelectedRows[0];
        seciliID = Convert.ToInt32(r.Cells[ayar.Pk].Value);
        foreach (var a in ayar.Alanlar)
            GirdiYaz(a, girdi[a.Kolon], r.Cells[a.Kolon].Value);
        Modu();
    }

    private void Temizle()
    {
        seciliID = 0;
        foreach (var a in ayar.Alanlar)
        {
            var c = girdi[a.Kolon];
            if (c is TextBox tb) tb.Clear();
            else if (c is ComboBox cb) cb.SelectedIndex = cb.Items.Count > 0 ? 0 : -1;
            else if (c is DateTimePicker dp) dp.Value = DateTime.Today;
        }
        grid.ClearSelection();
        Modu();
    }

    private void Modu()
    {
        foreach (var a in ayar.Alanlar)
            girdi[a.Kolon].Enabled = !(a.SadeceEklemede && seciliID != 0);
    }

    // ================== Ekle / Güncelle / Sil ==================
    private List<SqlParameter>? Parametreler()
    {
        var liste = new List<SqlParameter>();
        foreach (var a in ayar.Alanlar)
        {
            object? v;
            try { v = Deger(a, girdi[a.Kolon]); }
            catch (FormatException ex) { Tema.Uyari(ex.Message); return null; }

            if (v == null && a.Zorunlu) { Tema.Uyari($"{a.Etiket} boş olamaz."); return null; }
            v ??= a.Varsayilan;
            liste.Add(new SqlParameter("@" + a.Kolon, v ?? DBNull.Value));
        }
        return liste;
    }

    private string Ozet() => string.Join(", ", ayar.Alanlar.Take(3).Select(a =>
        a.Tip == AlanTipi.Liste ? "" : $"{a.Kolon}={girdi[a.Kolon].Text}").Where(x => x != ""));

    private void BtnEkle_Click(object? sender, EventArgs e)
    {
        if (!Oturum.Ekleme) return;
        var prm = Parametreler();
        if (prm == null) return;
        try
        {
            string kolonlar = string.Join(", ", ayar.Alanlar.Select(x => x.Kolon));
            string degerler = string.Join(", ", ayar.Alanlar.Select(x => "@" + x.Kolon));
            DbHelper.Execute($"INSERT INTO {ayar.Tablo} ({kolonlar}) VALUES ({degerler})", prm.ToArray());
            SistemLog.Yaz("Ekleme", ayar.Tablo, Ozet());
            Listele();
            Tema.Bilgi("Kayıt eklendi.");
        }
        catch (Exception ex) { Tema.Hata(ex); }
    }

    private void BtnGuncelle_Click(object? sender, EventArgs e)
    {
        if (!Oturum.Guncelleme) return;
        if (seciliID == 0) { Tema.Uyari("Önce listeden bir kayıt seç."); return; }
        var prm = Parametreler();
        if (prm == null) return;
        try
        {
            var guncellenecek = ayar.Alanlar.Where(x => !x.SadeceEklemede).ToList();
            var p2 = prm.Where(p => guncellenecek.Any(x => "@" + x.Kolon == p.ParameterName)).ToList();
            p2.Add(new SqlParameter("@id", seciliID));
            string set = string.Join(", ", guncellenecek.Select(x => $"{x.Kolon} = @{x.Kolon}"));
            DbHelper.Execute($"UPDATE {ayar.Tablo} SET {set} WHERE {ayar.Pk} = @id", p2.ToArray());
            SistemLog.Yaz("Güncelleme", ayar.Tablo, $"{ayar.Pk}={seciliID}");
            Listele();
            Tema.Bilgi("Kayıt güncellendi.");
        }
        catch (Exception ex) { Tema.Hata(ex); }
    }

    private void BtnSil_Click(object? sender, EventArgs e)
    {
        if (!Oturum.Silme) return;
        if (seciliID == 0) { Tema.Uyari("Önce listeden bir kayıt seç."); return; }
        if (!Tema.Onay("Seçili kayıt silinsin mi?")) return;
        try
        {
            if (ayar.SilSp != null)
                DbHelper.ExecuteSP(ayar.SilSp,
                    new SqlParameter("@" + ayar.Pk, seciliID),
                    new SqlParameter("@Kullanici", Oturum.KullaniciAdi));
            else
                DbHelper.Execute($"DELETE FROM {ayar.Tablo} WHERE {ayar.Pk} = @id", new SqlParameter("@id", seciliID));

            SistemLog.Yaz("Silme", ayar.Tablo, $"{ayar.Pk}={seciliID}");
            Listele();
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            Tema.Uyari("Bu kayda bağlı başka kayıtlar (emlak, işlem vb.) var, silinemez.");
        }
        catch (Exception ex) { Tema.Hata(ex); }
    }
}
