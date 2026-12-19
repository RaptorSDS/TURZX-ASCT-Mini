using System.Drawing;
using System.Windows.Forms;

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
                "Gefundene Star-Citizen-Ordner:\n" + list + "\n\n" +
                "Ja = in allen einschalten\nNein = anderen Ordner wählen\nAbbrechen = nichts ändern",
                title, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (answer == DialogResult.Cancel) return null;
            if (answer == DialogResult.No) folders = [];
        }
        if (folders.Count == 0)
        {
            using var dialog = new FolderBrowserDialog
            {
                Description = "Star-Citizen-Ordner wählen (z. B. …\\StarCitizen\\LIVE oder PTU)",
                UseDescriptionForTitle = true,
            };
            if (dialog.ShowDialog() != DialogResult.OK) return null;
            if (TelemetrySwitch.ResolveFolder(dialog.SelectedPath) is not { } folder)
            {
                MessageBox.Show($"Ordner nicht gefunden: {dialog.SelectedPath}", title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }
            folders = [folder];
            picked = folder;
        }

        try
        {
            List<string> lines = TelemetrySwitch.EnableAll(folders, actions: false);
            if (GameProfile.External(gameLog))
                lines.Add("ACHTUNG: „Local Services Access“ steht auf „External“ (user.cfg grpc.client.server.external = 1). Das Spiel ist dann unverschlüsselt im ganzen Netz erreichbar – für ASCT nicht nötig, bitte auf „Local Only“ stellen.");
            MessageBox.Show(
                string.Join("\n", lines) + "\n\n" + TelemetrySwitch.RestartHint + "\n\n" +
                TelemetrySwitch.GameOptionsHint(actions: false, debugInfo: false) + "\n\n" +
                "Die Passphrase liest das Programm selbst aus dem Spielprofil. Nur wenn das nicht klappt, im Tray-Menü unter „Passphrase (SC 5.0)…“ einfügen.",
                title, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            MessageBox.Show($"Fehler: {error.Message}\n\nEvtl. als Administrator starten (user.cfg unter Programme).",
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
            Text = title + " – Passphrase (SC 5.0)", FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterScreen,
            ClientSize = new Size(440, 196), AutoScaleMode = AutoScaleMode.Dpi
        };
        var info = new Label
        {
            Text = "Normalerweise nicht nötig: die Passphrase wird selbst aus dem Spielprofil gelesen.\n" +
                   $"Jetzt: {SharedPassphrase.Status(gameLog)}\n" +
                   "Sonst im Spiel: Optionen › Comms, FOIP, VR & Head Tracking › „Game Telemetry Passphrase“\n" +
                   "anklicken (kopiert sie) und hier „Einfügen“. Gilt für alle TURZX-Programme.",
            Location = new Point(12, 10), Size = new Size(416, 80)
        };
        var box = new TextBox
        {
            Text = fromClipboard ? clip : current ?? "", UseSystemPasswordChar = true,
            Location = new Point(12, 96), Width = 330, MaxLength = SharedPassphrase.MaxLength
        };
        var paste = new Button { Text = "Einfügen", Location = new Point(348, 94), Width = 80 };
        paste.Click += (_, _) =>
        {
            try { if (Clipboard.ContainsText() && SharedPassphrase.Clean(Clipboard.GetText()) is { } text) box.Text = text; }
            catch (System.Runtime.InteropServices.ExternalException) { }
        };
        var note = new Label
        {
            Text = fromClipboard ? "Aus der Zwischenablage übernommen – mit OK speichern." : "",
            ForeColor = Color.DarkGreen, Location = new Point(12, 124), AutoSize = true
        };
        var show = new CheckBox { Text = "anzeigen", Location = new Point(12, 156), AutoSize = true };
        show.CheckedChanged += (_, _) => box.UseSystemPasswordChar = !show.Checked;
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(272, 156), Width = 75 };
        var cancel = new Button { Text = "Abbrechen", DialogResult = DialogResult.Cancel, Location = new Point(353, 156), Width = 75 };
        form.Controls.AddRange([info, box, paste, note, show, ok, cancel]);
        form.AcceptButton = ok;
        form.CancelButton = cancel;
        if (form.ShowDialog() != DialogResult.OK) return false;
        if (SharedPassphrase.Clean(box.Text) is { } typed && !SharedPassphrase.IsValid(typed))
        {
            MessageBox.Show("Die Passphrase darf nur normale Zeichen ohne Umlaute enthalten (ASCII), höchstens 128.",
                title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
        if (SharedPassphrase.Save(box.Text)) return true;
        MessageBox.Show($"{SharedPassphrase.File_} lässt sich nicht schreiben.", title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        return false;
    }

    /// <summary>Balloon text when the game refuses the passphrase (wrong, missing or made new in the game).</summary>
    public const string RefusedText =
        "Star Citizen lehnt die Passphrase ab (neu erzeugt?). Meist reicht es, kurz zu warten (das Spielprofil wird neu gelesen). Sonst im Spiel unter Optionen › Comms, FOIP … anklicken und im Tray-Menü „Passphrase (SC 5.0)…“ einfügen.";
}
