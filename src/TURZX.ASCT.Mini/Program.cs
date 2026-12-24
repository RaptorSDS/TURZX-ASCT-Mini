using TURZX.StarCitizen.Localization;

namespace TURZX.StarCitizen.Mini;

// Star Citizen screen straight to the 3.5-inch displays: one tray exe, nothing else needed (see README.md).
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(true, @"Local\TURZX.SC.Mini" /* name kept: old and new exe never run twice */, out bool first);
        MiniSettings settings = MiniSettings.Load();
        Localizer.Initialize(settings.Language);
        if (!first)
        {
            MessageBox.Show(Localizer.T("app.already_running"), "TURZX ASCT Mini", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        ApplicationConfiguration.Initialize();
        Application.Run(new MiniTray(settings));
    }
}
