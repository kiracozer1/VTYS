using System.Data;
using Microsoft.Data.SqlClient;

namespace EmlakProjesi;

/// <summary>Denetim kayıtları: kim, ne zaman, ne yaptı. Denetçi ve Süper Yönetici görür; eski kayıtları sadece Süper Yönetici siler.</summary>
public class LogPaneli : UserControl
{
    private readonly TextBox txtKullanici = new() { Width = 120 };
    private readonly TextBox txtIslem = new() { Width = 130 };
    private readonly CheckBox chkTarih = new() { Text = "Tarih aralığı", AutoSize = true, Margin = new Padding(8, 8, 3, 0) };
    private readonly DateTimePicker dtBas = new() { Format = DateTimePickerFormat.Short, Width = 105 };
    private readonly DateTimePicker dtBit = new() { Format = DateTimePickerFormat.Short, Width = 105 };
    private readonly Button btnAra = new() { Text = "Ara" };
    private readonly Button btnAktar = new() { Text = "Excel / CSV" };
    private readonly NumericUpDown numGun = new() { Minimum = 1, Maximum = 3650, Value = 90, Width = 70 };
    private readonly Button btnTemizle = new() { Text = "Eski Kayıtları Sil" };
    private readonly DataGridView grid = new() { Dock = DockStyle.Fill };
    private readonly Label lblSayi = new() { Dock = DockStyle.Bottom, Height = 26, ForeColor = Tema.Ikincil, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 0, 0) };

    public LogPaneli()
    {
        Tema.Grid(grid);
        dtBas.Value = DateTime.Today.AddDays(-7);

        var pnl = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(8, 6, 8, 6), BackColor = Color.White };
        Tema.Buton(btnAra); btnAra.Width = 80; Tema.Buton(btnAktar, 1); Tema.Buton(btnTemizle, 2); btnTemizle.Width = 140;
        pnl.Controls.Add(Tema.Etiket("Kullanıcı:")); pnl.Controls.Add(txtKullanici);
        pnl.Controls.Add(Tema.Etiket("İşlem:")); pnl.Controls.Add(txtIslem);
        pnl.Controls.Add(chkTarih); pnl.Controls.Add(dtBas); pnl.Controls.Add(dtBit);
        pnl.Controls.Add(btnAra); pnl.Controls.Add(btnAktar);
        if (Oturum.SuperAdmin)
        {
            pnl.Controls.Add(Tema.Etiket("   Şu günden eski:"));
            pnl.Controls.Add(numGun);
            pnl.Controls.Add(btnTemizle);
        }

        Controls.Add(grid);
        Controls.Add(lblSayi);
        Controls.Add(pnl);

        btnAra.Click += (s, e) => Listele();
        btnAktar.Click += (s, e) => Disa.Aktar(grid.DataSource as DataTable, "DenetimKayitlari", FindForm());
        btnTemizle.Click += TemizleEski;
        Load += (s, e) => Listele();
    }

    private void Listele()
    {
        try
        {
            var dt = DbHelper.CallSP("sp_LogAra",
                new SqlParameter("@Kullanici", Tema.Bos(txtKullanici.Text)),
                new SqlParameter("@Islem", Tema.Bos(txtIslem.Text)),
                new SqlParameter("@Baslangic", chkTarih.Checked ? dtBas.Value.Date : DBNull.Value),
                new SqlParameter("@Bitis", chkTarih.Checked ? dtBit.Value.Date : DBNull.Value));
            grid.DataSource = dt;
            if (grid.Columns["LogID"] != null) grid.Columns["LogID"]!.Visible = false;
            if (grid.Columns["Tarih"] != null) grid.Columns["Tarih"]!.DefaultCellStyle.Format = "dd.MM.yyyy HH:mm:ss";
            lblSayi.Text = $"{dt.Rows.Count} kayıt (en fazla 2000 gösterilir)";
        }
        catch (Exception ex) { Tema.Hata(ex); }
    }

    private void TemizleEski(object? sender, EventArgs e)
    {
        if (!Oturum.SuperAdmin) return;
        if (!Tema.Onay($"{numGun.Value} günden eski denetim kayıtları kalıcı olarak silinsin mi?")) return;
        try
        {
            int n = DbHelper.Execute("DELETE FROM SistemLoglari WHERE Tarih < DATEADD(DAY, -@g, GETDATE())",
                new SqlParameter("@g", (int)numGun.Value));
            SistemLog.Yaz("Log temizleme", "SistemLoglari", $"{n} kayıt silindi ({numGun.Value} günden eski)");
            Listele();
            Tema.Bilgi($"{n} kayıt silindi.");
        }
        catch (Exception ex) { Tema.Hata(ex); }
    }
}
