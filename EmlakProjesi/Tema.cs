namespace EmlakProjesi;

/// <summary>Tüm ekranların ortak renk/stil ve mesaj yardımcıları (GREAT ESTATE teması).</summary>
public static class Tema
{
    public static readonly Color Ana = Color.FromArgb(24, 39, 61);
    public static readonly Color Vurgu = Color.FromArgb(45, 125, 220);
    public static readonly Color Zemin = Color.FromArgb(244, 247, 251);
    public static readonly Color Yazi = Color.FromArgb(45, 55, 72);
    public static readonly Color Ikincil = Color.FromArgb(125, 137, 153);
    public static readonly Color Acik = Color.FromArgb(237, 241, 246);
    public static readonly Color Tehlike = Color.FromArgb(200, 60, 60);

    public static void Form(Form f)
    {
        f.BackColor = Zemin;
        f.Font = new Font("Segoe UI", 9F);
    }

    /// <summary>tur: 0 = mavi (ana işlem), 1 = açık gri, 2 = kırmızı (tehlikeli işlem)</summary>
    public static void Buton(Button b, int tur = 0)
    {
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.UseVisualStyleBackColor = false;
        b.BackColor = tur == 0 ? Vurgu : tur == 2 ? Tehlike : Acik;
        b.ForeColor = tur == 1 ? Yazi : Color.White;
        b.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        b.Cursor = Cursors.Hand;
        if (b.Width < 100) b.Width = 100;
        b.Height = 32;
        b.Margin = new Padding(4);
    }

    public static void Grid(DataGridView g)
    {
        g.ReadOnly = true;
        g.AllowUserToAddRows = false;
        g.AllowUserToDeleteRows = false;
        g.AllowUserToResizeRows = false;
        g.MultiSelect = false;
        g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        g.RowHeadersVisible = false;
        g.BackgroundColor = Color.White;
        g.BorderStyle = BorderStyle.None;
        g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        g.GridColor = Color.FromArgb(235, 239, 244);
        g.EnableHeadersVisualStyles = false;
        g.ColumnHeadersHeight = 38;
        g.ColumnHeadersDefaultCellStyle.BackColor = Zemin;
        g.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(65, 78, 96);
        g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Zemin;
        g.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.FromArgb(65, 78, 96);
        g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(225, 238, 252);
        g.DefaultCellStyle.SelectionForeColor = Color.FromArgb(30, 65, 110);
        g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 251, 253);
        g.RowTemplate.Height = 32;
    }

    public static Label Etiket(string metin, bool kalin = false) => new()
    {
        Text = metin,
        AutoSize = true,
        ForeColor = Yazi,
        Margin = new Padding(8, 8, 3, 0),
        Font = new Font("Segoe UI", 9F, kalin ? FontStyle.Bold : FontStyle.Regular)
    };

    public static void Bilgi(string m) => MessageBox.Show(m, "GREAT ESTATE", MessageBoxButtons.OK, MessageBoxIcon.Information);
    public static void Uyari(string m) => MessageBox.Show(m, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    public static void Hata(Exception ex) => MessageBox.Show(ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
    public static bool Onay(string m) =>
        MessageBox.Show(m, "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    public static object Bos(string? s) => string.IsNullOrWhiteSpace(s) ? DBNull.Value : (object)s.Trim();
}
