using AnimalHotel.Data;
using AnimalHotel.Forms;
using QuestPDF.Drawing;
using QuestPDF.Infrastructure;

namespace AnimalHotel;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try
        {
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
        }
        catch
        {
            // Настройка DPI может быть уже выполнена манифестом.
        }

        QuestPDF.Settings.License = LicenseType.Community;
        RegisterFonts();

        while (true)
        {
            try
            {
                Db.Initialize();
                break;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось подключиться к базе данных или подготовить её.\n\n" +
                    ex.Message + "\n\nПроверьте параметры подключения.",
                    "Подключение к SQL Server",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);

                using var settings = new ConnectionSettingsForm();
                if (settings.ShowDialog() != DialogResult.OK)
                    return;
            }
        }

        using var login = new LoginForm();
        if (login.ShowDialog() != DialogResult.OK || login.AuthenticatedUser == null)
            return;

        var user = login.AuthenticatedUser;
        Session.CurrentUser = user;

        if (user.MustChangePassword)
        {
            using var change = new ChangePasswordForm(user, true);
            if (change.ShowDialog() != DialogResult.OK)
                return;
            user.MustChangePassword = false;
        }

        Application.Run(new MainForm(user));
    }

    private static void RegisterFonts()
    {
        try
        {
            var fontDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
            var fontFiles = new[]
            {
                "arial.ttf", "arialbd.ttf", "ariali.ttf", "arialbi.ttf",
                "segoeui.ttf", "segoeuib.ttf"
            };

            foreach (var fontFile in fontFiles)
            {
                var path = Path.Combine(fontDirectory, fontFile);
                if (!File.Exists(path)) continue;
                using var stream = File.OpenRead(path);
                FontManager.RegisterFont(stream);
            }
        }
        catch
        {
            // QuestPDF использует встроенные шрифты, если системный шрифт зарегистрировать не удалось.
        }
    }
}
