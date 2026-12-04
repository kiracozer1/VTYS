
namespace EmlakProjesi;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        while (true)
        {
            using (var login = new LoginForm())
            {
                if (login.ShowDialog() != DialogResult.OK)
                    return;
            }

            Form anaForm;

            if (Oturum.IsMusteri)
                anaForm = new MusteriPaneli();
            else if (Oturum.IsAdmin)
                anaForm = new AdminPaneli();
            else
                anaForm = new MainForm();

            Application.Run(anaForm);

            // Veritabanı geri yüklemesinden sonra yeniden giriş.
            if (!Oturum.YenidenGiris)
                break;

            Oturum.Temizle();
        }
    }
}
