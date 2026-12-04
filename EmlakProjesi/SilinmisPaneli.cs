using System.Data;
using Microsoft.Data.SqlClient;

namespace EmlakProjesi;

/// <summary>"Silinmiş Emlak Kayıtları" arşivi (INSTEAD OF DELETE trigger'ı doldurur). Süper Yönetici geri yükleyebilir.</summary>
public class SilinmisPaneli : UserControl
{
    private readonly DataGridView grid = new() { Dock = DockStyle.Fill };
    private readonly Button btnYenile = new() { Text = "Yenile" };
    private readonly Button btnGeriYukle = new() { Text = "Seçiliyi Geri Yükle" };
    private readonly Button btnAktar = new() { Text = "Excel / CSV" };
    private readonly Label lblSayi = new() { Dock = DockStyle.Bottom, Height = 26, ForeColor = Tema.Ikincil, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 0, 0) };

    public SilinmisPaneli()
    {
        Tema.Grid(grid);
        var pnl = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(8, 6, 0, 0), BackColor = Color.White };
        Tema.Buton(btnYenile, 1); Tema.Buton(btnGeriYukle); btnGeriYukle.Width = 170; Tema.Buton(btnAktar, 1);
        btnGeriYukle.Enabled = Oturum.SuperAdmin;   // denetçi sadece görür
        pnl.Controls.Add(btnYenile); pnl.Controls.Add(btnGeriYukle); pnl.Controls.Add(btnAktar);

        Controls.Add(grid);
        Controls.Add(lblSayi);
        Controls.Add(pnl);

        btnYenile.Click += (s, e) => Listele();
        btnAktar.Click += (s, e) => Disa.Aktar(grid.DataSource as DataTable, "SilinmisEmlaklar", FindForm());
        btnGeriYukle.Click += GeriYukle;
        Load += (s, e) => Listele();
    }

    private void Listele()
    {
        try
        {
            var dt = DbHelper.GetTable(
                "SELECT SilinmeID, SilinmeTarihi AS [Silinme tarihi], SilenKullanici AS [Silen], EmlakID AS [Emlak no], " +
                "Baslik AS [Başlık], EmlakTipi AS Tip, IslemTuru AS Tür, Fiyat, Il AS İl, Ilce AS İlçe, Durum " +
                "FROM SilinmisEmlakKayitlari ORDER BY SilinmeTarihi DESC");
            grid.DataSource = dt;
            if (grid.Columns["SilinmeID"] != null) grid.Columns["SilinmeID"]!.Visible = false;
            if (grid.Columns["Fiyat"] != null) grid.Columns["Fiyat"]!.DefaultCellStyle.Format = "N2";
            lblSayi.Text = $"{dt.Rows.Count} silinmiş kayıt";
        }
        catch (Exception ex) { Tema.Hata(ex); }
    }

    private void GeriYukle(object? sender, EventArgs e)
    {
        if (!Oturum.SuperAdmin) return;
        if (grid.SelectedRows.Count == 0) { Tema.Uyari("Önce listeden bir kayıt seç."); return; }
        var r = grid.SelectedRows[0];
        int id = Convert.ToInt32(r.Cells["SilinmeID"].Value);
        string baslik = r.Cells["Başlık"].Value?.ToString() ?? "";
        if (!Tema.Onay($"'{baslik}' emlağı eski numarasıyla geri yüklensin mi?")) return;
        try
        {
            DbHelper.ExecuteSP("sp_SilinmisEmlakGeriYukle", new SqlParameter("@SilinmeID", id));
            SistemLog.Yaz("Silinmiş kaydı geri yükleme", "Emlaklar", baslik);
            Listele();
            Tema.Bilgi("Emlak geri yüklendi.");
        }
        catch (SqlException ex) { Tema.Uyari(ex.Message); }
        catch (Exception ex) { Tema.Hata(ex); }
    }
}
