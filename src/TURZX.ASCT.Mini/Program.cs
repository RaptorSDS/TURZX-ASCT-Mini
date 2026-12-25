using TURZX.StarCitizen.Localization;

namespace TURZX.StarCitizen.Mini;

// Star Citizen screen straight to the 3.5-inch displays: one tray exe, nothing else needed (see README.md).
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(true, @"Local\TURZX.SC.Mini" /* name kept: old and new exe never run twice */, out bool first);
        using var showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\TURZX.SC.Mini.Show", out bool signalCreated);
        MiniSettings settings = MiniSettings.Load();
        Localizer.Initialize(settings.Language);
        if (!first)
        {
            // The tray icon may live in Windows' hidden overflow. Do not stop at a
            // dead-end "already running" box: wake the first instance and let it
            // open its menu at the cursor, so settings, preview, language and Exit
            // are reachable just by launching the shortcut again.
            if (!signalCreated)
                showSignal.Set();
            else // the event did not exist yet: an older first instance that does not listen for it
                MessageBox.Show(Localizer.T("app.already_running"), "TURZX ASCT Mini", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        ApplicationConfiguration.Initialize();
        Application.Run(new MiniTray(settings, showSignal));
    }
}
