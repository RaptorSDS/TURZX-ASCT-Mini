using System.Drawing;
using System.Windows.Forms;
using TURZX.StarCitizen.Localization;

namespace TURZX.StarCitizen.Bridge;

/// <summary>
/// Star Citizen setup for the tray programs (ASCT Mini, and the runner of the normal Turzx version, linked there):
/// turn the telemetry on (never the actions: these programs only show values) and enter the SC 5.0 passphrase
/// that all TURZX programs share.
/// </summary>
internal static class ScSetupForms
{
    /// <summary>
    /// Telemetry on: user variable (SC 4.10) and user.cfg in the game folders found, or in a folder picked by hand.
    /// Returns the folder picked by hand (to remember), else null.
    /// </summary>
    public static string? EnableTelemetry(string title, string? remembered, string? gameLog)
    {
        List<string> folders = TelemetrySwitch.FindChannels(remembered, gameLog);
        string? picked = null;
        if (folders.Count > 0)
        {
            string list = string.Join("\n", folders.Select(f => $"  • {f}   ({TelemetrySwitch.CfgState(f)})"));
            DialogResult answer = MessageBox.Show(
                Localizer.F("telemetry.dialog.found", list),
                title, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (answer == DialogResult.Cancel) return null;
            if (answer == DialogResult.No) folders = [];
        }
        if (folders.Count == 0)
        {
            using var dialog = new FolderBrowserDialog
            {
                Description = Localizer.T("telemetry.dialog.choose_folder"),
                UseDescriptionForTitle = true,
            };
            if (dialog.ShowDialog() != DialogResult.OK) return null;
            if (TelemetrySwitch.ResolveFolder(dialog.SelectedPath) is not { } folder)
            {
                MessageBox.Show(Localizer.F("telemetry.dialog.folder_not_found", dialog.SelectedPath), title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }
            folders = [folder];
            picked = folder;
        }

        try
        {
            List<string> lines = TelemetrySwitch.EnableAll(folders, actions: false);
            if (GameProfile.External(gameLog))
                lines.Add(Localizer.T("telemetry.external_warning"));
            MessageBox.Show(
                string.Join("\n", lines) + "\n\n" + TelemetrySwitch.RestartHint + "\n\n" +
                TelemetrySwitch.GameOptionsHint(actions: false, debugInfo: false) + "\n\n" +
                Localizer.T("telemetry.dialog.passphrase_note"),
                title, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            MessageBox.Show(Localizer.F("telemetry.dialog.write_error", error.Message),
                title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        return picked;
    }

    /// <summary>
    /// SC 5.0 passphrase for all TURZX programs. When the clipboard holds one in the game's form (word-word-word,
    /// copied by clicking it in the game's options), the box starts with it. Returns true when it was saved.
    /// </summary>
    public static bool EditPassphrase(string title, string? gameLog = null)
    {
        string? clip = null;
        try { if (Clipboard.ContainsText()) clip = SharedPassphrase.Clean(Clipboard.GetText()); }
        catch (Exception e) when (e is System.Runtime.InteropServices.ExternalException or ThreadStateException) { }
        string? current = SharedPassphrase.Load();
        bool fromClipboard = SharedPassphrase.LooksLikeGames(clip) && clip != current;

        using var form = new Form
        {
            Text = Localizer.F("passphrase.window_title", title), FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterScreen,
            ClientSize = new Size(440, 224), AutoScaleMode = AutoScaleMode.Dpi
        };
        var info = new Label
        {
            Text = Localizer.F("passphrase.info", SharedPassphrase.Status(gameLog)),
            Location = new Point(12, 10), Size = new Size(416, 108)
        };
        var box = new TextBox
        {
            Text = fromClipboard ? clip : current ?? "", UseSystemPasswordChar = true,
            Location = new Point(12, 124), Width = 330, MaxLength = SharedPassphrase.MaxLength
        };
        var paste = new Button { Text = Localizer.T("passphrase.paste"), Location = new Point(348, 122), Width = 80 };
        paste.Click += (_, _) =>
        {
            try { if (Clipboard.ContainsText() && SharedPassphrase.Clean(Clipboard.GetText()) is { } text) box.Text = text; }
            catch (System.Runtime.InteropServices.ExternalException) { }
        };
        var note = new Label
        {
            Text = fromClipboard ? Localizer.T("passphrase.from_clipboard") : "",
            ForeColor = Color.DarkGreen, Location = new Point(12, 152), AutoSize = true
        };
        var show = new CheckBox { Text = Localizer.T("passphrase.show"), Location = new Point(12, 184), AutoSize = true };
        show.CheckedChanged += (_, _) => box.UseSystemPasswordChar = !show.Checked;
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(272, 184), Width = 75 };
        var cancel = new Button { Text = Localizer.T("passphrase.cancel"), DialogResult = DialogResult.Cancel, Location = new Point(353, 184), Width = 75 };
        form.Controls.AddRange([info, box, paste, note, show, ok, cancel]);
        form.AcceptButton = ok;
        form.CancelButton = cancel;
        if (form.ShowDialog() != DialogResult.OK) return false;
        if (SharedPassphrase.Clean(box.Text) is { } typed && !SharedPassphrase.IsValid(typed))
        {
            MessageBox.Show(Localizer.T("passphrase.invalid"),
                title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
        if (SharedPassphrase.Save(box.Text)) return true;
        MessageBox.Show(Localizer.F("passphrase.save_failed", SharedPassphrase.File_), title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        return false;
    }

    /// <summary>Balloon text when the game refuses the passphrase (wrong, missing or made new in the game).</summary>
    public static string RefusedText => Localizer.T("passphrase.refused");
}
