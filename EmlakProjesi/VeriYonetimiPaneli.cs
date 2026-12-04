namespace EmlakProjesi;

/// <summary>Yönetici türüne göre veri ekranlarına, raporlara ve veri aktarımına kısayollar.</summary>
public class VeriYonetimiPaneli : UserControl
{
    public VeriYonetimiPaneli()
    {
        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20, 20, 0, 0), AutoScroll = true };
        Controls.Add(panel);

        if (Oturum.SuperAdmin)
        {
            Ekle(panel, "Müşteriler", "Tüm müşteri kayıtları", () => Ac(Formlar.Musteri()));
            Ekle(panel, "Emlaklar", "İlanlar", () => Ac(Formlar.Emlak()));
            Ekle(panel, "Danışmanlar", "Danışman kayıtları", () => Ac(Formlar.Danisman()));
            Ekle(panel, "İşlemler", "Satış ve kiralama", () => Ac(Formlar.Islem()));
        }
        if (Oturum.SuperAdmin || Oturum.DenetimGorebilir)
            Ekle(panel, "Raporlar", "5 rapor, Excel/CSV kaydet", () => Ac(new ReportForm()));
        if (Oturum.SuperAdmin || Oturum.DbYonetebilir)
            Ekle(panel, "Veri Aktarımı", "İçe / dışa aktarma", () => Ac(new AktarimForm()));
    }

    private void Ac(Form f)
    {
        using (f) f.ShowDialog(FindForm());
    }

    private static void Ekle(FlowLayoutPanel panel, string ad, string alt, Action ac)
    {
        var btn = new Button
        {
            Text = ad + "\r\n" + alt, Width = 240, Height = 80, Margin = new Padding(8),
            FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Tema.Yazi,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold), Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderColor = Color.FromArgb(220, 227, 236);
        btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(225, 238, 252);
        btn.Click += (s, e) => ac();
        panel.Controls.Add(btn);
    }
}
