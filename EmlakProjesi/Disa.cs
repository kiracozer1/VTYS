using System.Data;
using System.Globalization;
using System.Text;
using ClosedXML.Excel;

namespace EmlakProjesi;

/// <summary>Ekrandaki tabloyu Excel (.xlsx) veya CSV olarak kaydeder (ödev 4d / 8).</summary>
public static class Disa
{
    private static readonly CultureInfo Tr = new("tr-TR");

    public static void Aktar(DataTable? dt, string ad, IWin32Window? sahip = null)
    {
        if (dt == null || dt.Rows.Count == 0 || dt.Columns.Count == 0)
        {
            Tema.Uyari("Aktarılacak veri yok.");
            return;
        }

        using var sfd = new SaveFileDialog
        {
            Filter = "Excel (*.xlsx)|*.xlsx|CSV (*.csv)|*.csv",
            FileName = $"{ad}_{DateTime.Now:yyyyMMdd_HHmm}"
        };
        if (sfd.ShowDialog(sahip) != DialogResult.OK) return;

        try
        {
            if (sfd.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase)) Csv(dt, sfd.FileName);
            else Xlsx(dt, sfd.FileName);

            SistemLog.Yaz("Dışa aktarma", ad, $"{dt.Rows.Count} satır -> {Path.GetFileName(sfd.FileName)}");
            Tema.Bilgi("Kaydedildi:\n" + sfd.FileName);
        }
        catch (Exception ex) { Tema.Hata(ex); }
    }

    public static void Xlsx(DataTable dt, string yol)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(dt, "Veri");
        ws.Columns().AdjustToContents();
        wb.SaveAs(yol);
    }

    public static void Csv(DataTable dt, string yol)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(";", dt.Columns.Cast<DataColumn>().Select(c => Kacis(c.ColumnName))));
        foreach (DataRow r in dt.Rows)
            sb.AppendLine(string.Join(";", r.ItemArray.Select(Hucre)));
        File.WriteAllText(yol, sb.ToString(), new UTF8Encoding(true)); // BOM: Excel Türkçe karakterleri doğru açar
    }

    private static string Hucre(object? v) => v switch
    {
        null or DBNull => "",
        DateTime d => Kacis(d.ToString("yyyy-MM-dd HH:mm")),
        decimal m => Kacis(m.ToString(Tr)),
        double f => Kacis(f.ToString(Tr)),
        _ => Kacis(v.ToString() ?? "")
    };

    private static string Kacis(string s) =>
        s.Contains(';') || s.Contains('"') || s.Contains('\n') ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
}

/// <summary>Bir DataTable'ı salt okunur pencerede gösterir (örn. fiyat geçmişi).</summary>
public class TabloGosterForm : Form
{
    public TabloGosterForm(string baslik, DataTable dt)
    {
        Text = baslik;
        Tema.Form(this);
        ClientSize = new Size(700, 420);
        StartPosition = FormStartPosition.CenterParent;
        var g = new DataGridView { Dock = DockStyle.Fill };
        Tema.Grid(g);
        g.DataSource = dt;
        Controls.Add(g);
    }
}
