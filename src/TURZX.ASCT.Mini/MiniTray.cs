using System.Diagnostics;
using System.Drawing;
using System.IO.Ports;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using TURZX.NativeTheme.Runner;
using TURZX.StarCitizen.Bridge;
using TURZX.StarCitizen.Bridge.Telemetry;
using TURZX.WinUsbDisplay.Studio.NativeTheme;

namespace TURZX.StarCitizen.Mini;

/// <summary>
/// Tray icon: reads the game's telemetry, draws the Star Citizen screen once a second and sends it to
/// display 1 and display 2. Each display has its own COM port, protocol, backlight and 180° turn.
/// </summary>
internal sealed class MiniTray : ApplicationContext
{
    private const string Title = "TURZX ASCT Mini";
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValue = "TURZX ASCT Mini";
    /// <summary>Autostart entry of versions before the rename to ASCT (Dec 2026).</summary>
    private const string OldRunValue = "TURZX SC Mini";

    private readonly MiniSettings settings;
    private readonly NotifyIcon icon;
    private readonly ContextMenuStrip menu = new();
    private readonly SynchronizationContext ui;
    private readonly CancellationTokenSource stop = new();
    private readonly LiveState live = new();
    private readonly DisplayOutput[] outputs;
    private readonly Lock previewGate = new();
    private Bitmap? latest;
    private string gameState = "offline";
    private Form? preview;
    private IReadOnlyList<(string Port, string Label)> usbDisplays = [];

    internal MiniTray(MiniSettings settings)
    {
        this.settings = settings;
        MigrateAutostart();
        ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        icon = new NotifyIcon
        {
            Icon = TrayIcon(),
            Text = Title,
            ContextMenuStrip = menu,
            Visible = true
        };
        menu.Opening += (_, _) => BuildMenu();
        // Left click opens the same menu as the right click.
        icon.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) ShowMenu(); };

        outputs = settings.Displays.Take(2).Select((slot, i) => new DisplayOutput($"Display {i + 1}", slot)).ToArray();
        foreach (DisplayOutput output in outputs)
        {
            DisplayOutput o = output;
            string lastError = "";
            o.StatusChanged += () => ui.Post(_ =>
            {
                UpdateTooltip();
                // One balloon per new error, not one every retry.
                if (o.Status.StartsWith("Fehler", StringComparison.Ordinal) && o.Status != lastError)
                    icon.ShowBalloonTip(5000, Title, o.ToString(), ToolTipIcon.Warning);
                lastError = o.Status.StartsWith("Fehler", StringComparison.Ordinal) ? o.Status : "";
            }, null);
        }

        string shipsFolder = ShipsFolder.Path_;
        // SC 5.0 passphrase: the one shared by all TURZX programs (older versions kept it in settings.json).
        SharedPassphrase.Migrate(settings.Passphrase);
        if (settings.Passphrase is not null && SharedPassphrase.Saved()) { settings.Passphrase = null; settings.Save(); }
        _ = TelemetryReader.RunAsync(settings.Target, settings.GameLog, live, stop.Token, () => null);
        _ = Task.Run(() => RenderLoop(shipsFolder, stop.Token));
        UpdateTooltip();
    }

    /// <summary>The ASCT Mini symbol (asct-mini.ico in the exe) in the tray size of this screen.</summary>
    private static Icon TrayIcon()
    {
        using Stream? stream = typeof(MiniTray).Assembly.GetManifestResourceStream("asct-mini.ico");
        return stream is null ? SystemIcons.Application : new Icon(stream, SystemInformation.SmallIconSize);
    }

    /// <summary>NotifyIcon opens its menu only on right click; its own (non-public) method does it for the left click too.</summary>
    private void ShowMenu() =>
        typeof(NotifyIcon).GetMethod("ShowContextMenu", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?.Invoke(icon, null);

    /// <summary>Once a second: telemetry → values → screen → both displays (they only send changed tiles).</summary>
    private async Task RenderLoop(string shipsFolder, CancellationToken token)
    {
        using var dashboard = new Dashboard(shipsFolder);
        using var flexDashboard = new FlexDashboard(shipsFolder);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        var starField = new StarField();
        bool blink = false;
        do
        {
            var drawn = new List<Bitmap>();
            try
            {
                (TelemetryStreamResponse? frame, string state, string? lastEvent) = live.Snapshot();
                Dictionary<string, object> values = TelemetryValues.From(frame, state, lastEvent);
                // Screen saver: 15 min offline or in the menu -> slowly drifting stars round the ring.
                DateTime now = DateTime.UtcNow;
                bool stars = starField.Tick(state, now) && settings.Stars;
                // Flashing cockpit lights in the flexible layout: on/off once a second, like in the game.
                blink = !blink;
                bool lightsOn = blink || !FlexDashboard.Flashing(values);

                // Each picture only once, even when both displays want it (the preview follows display 1).
                Bitmap?[] screens = new Bitmap?[outputs.Length];
                Bitmap? tall = null, wide = null;
                var flex = new Dictionary<(Size Size, FlexDashboard.Part Part), Bitmap>();
                for (int i = 0; i < outputs.Length; i++)
                {
                    Bitmap bmp;
                    if (outputs[i].FlexSize is { } size)
                    {
                        // Large USB display: ASCT Web layout at the panel's own resolution, with the extra values.
                        var key = (size, outputs[i].Part);
                        if (!flex.TryGetValue(key, out bmp!))
                        {
                            bmp = flexDashboard.Render(values, key.Item2, size.Width, size.Height, lightsOn);
                            if (stars) starField.Draw(bmp, now, Math.Min(size.Width, size.Height) / 320f);
                            flex[key] = bmp;
                            drawn.Add(bmp);
                        }
                    }
                    else if (outputs[i].Landscape)
                    {
                        if (wide is null)
                        {
                            wide = dashboard.Render(values, landscape: true);
                            if (stars) starField.Draw(wide, now);
                            drawn.Add(wide);
                        }
                        bmp = wide;
                    }
                    else
                    {
                        if (tall is null)
                        {
                            tall = dashboard.Render(values, landscape: false);
                            if (stars) starField.Draw(tall, now);
                            drawn.Add(tall);
                        }
                        bmp = tall;
                    }
                    screens[i] = bmp;
                    outputs[i].Show(bmp);   // takes its own copy
                }
                Bitmap screen = new(screens[0]!);
                lock (previewGate)
                {
                    latest?.Dispose();
                    latest = screen;
                }
                string summary = state == "ship" && values.TryGetValue("ship", out object? ship) && ship is string s && s.Length > 0
                    ? $"im Schiff ({s})"
                    : state switch
                    {
                        "foot" => "zu Fuß", "menu" => "Menü / warte auf Spawn", "ship" => "im Schiff",
                        "auth" => "Passphrase abgelehnt (SC 5.0)", "stale" => "keine neuen Daten (Spiel hängt?)", "nopass" => "Spiel hat noch keine Passphrase", _ => "offline"
                    };
                if (summary != gameState)
                {
                    gameState = summary;
                    ui.Post(_ => UpdateTooltip(), null);
                    if (state == "auth")
                        ui.Post(_ => icon.ShowBalloonTip(8000, Title, ScSetupForms.RefusedText, ToolTipIcon.Warning), null);
                }
                ui.Post(_ => preview?.Invalidate(), null);
            }
            catch (Exception error) when (error is ArgumentException or InvalidOperationException or ExternalException)
            {
                // A bad value or GDI hiccup: skip this second.
            }
            finally
            {
                foreach (Bitmap bmp in drawn)
                    bmp.Dispose();
            }
        }
        while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false) is true);
    }

    private void UpdateTooltip()
    {
        string text = $"{Title}\nSC: {gameState}\n" + string.Join("\n", outputs.Select(o => o.ToString()));
        icon.Text = text.Length > 127 ? text[..127] : text;
    }

    private void BuildMenu()
    {
        menu.Items.Clear();
        menu.Items.Add(new ToolStripMenuItem($"Star Citizen: {gameState}") { Enabled = false });
        menu.Items.Add(new ToolStripSeparator());

        string[] ports = SerialPort.GetPortNames().Distinct(StringComparer.OrdinalIgnoreCase).Order().ToArray();
        usbDisplays = WinUsbScaledSession.List();
        for (int i = 0; i < outputs.Length; i++)
            menu.Items.Add(DisplayMenu(i, ports));

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Vorschau", null, (_, _) => ShowPreview());
        menu.Items.Add("Telemetrie in Star Citizen einschalten…", null, (_, _) => EnableTelemetry());
        menu.Items.Add(new ToolStripMenuItem("Passphrase (SC 5.0)…", null, (_, _) => EditPassphrase())
            { Checked = SharedPassphrase.Candidates(null, settings.GameLog).Count > 0 });
        menu.Items.Add("Schiffsbilder-Ordner öffnen", null, (_, _) => OpenFolder(ShipsFolder.Path_));
        menu.Items.Add(new ToolStripMenuItem("Sterne nach 15 min offline", null, (_, _) =>
        {
            settings.Stars = !settings.Stars;
            settings.Save();
        }) { Checked = settings.Stars });
        menu.Items.Add(new ToolStripMenuItem("Mit Windows starten", null, (_, _) => ToggleAutostart()) { Checked = AutostartOn });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Beenden", null, (_, _) => ExitThread());
    }

    private ToolStripMenuItem DisplayMenu(int index, string[] ports)
    {
        DisplaySlot slot = settings.Displays[index];
        DisplayOutput output = outputs[index];
        var root = new ToolStripMenuItem(slot.Port.Length == 0 ? $"Display {index + 1}: aus" : $"Display {index + 1}: {output.Status}");

        var portMenu = new ToolStripMenuItem("Anschluss");
        portMenu.DropDownItems.Add(new ToolStripMenuItem("Aus", null, (_, _) => Change(index, s => s.Port = ""))
            { Checked = slot.Port.Length == 0 });
        foreach (string port in ports)
        {
            string p = port;
            string label = PortIdentity.Detect(p) is { } kind ? $"{p} ({PortIdentity.Name(kind)})" : p;
            int usedBy = Array.FindIndex(settings.Displays.Take(2).ToArray(), d => d.Port.Equals(p, StringComparison.OrdinalIgnoreCase));
            if (usedBy >= 0 && usedBy != index)
                label += $" – Display {usedBy + 1}";
            portMenu.DropDownItems.Add(new ToolStripMenuItem(label, null, (_, _) => Change(index, s => s.Port = p))
            {
                Checked = slot.Port.Equals(p, StringComparison.OrdinalIgnoreCase),
                Enabled = usedBy < 0 || usedBy == index
            });
        }
        // Larger Turzx displays (4.6", 5.2", …) on USB: the 3.5" screen is scaled up.
        var usb = usbDisplays;
        if (usb.Count > 0)
            portMenu.DropDownItems.Add(new ToolStripSeparator());
        foreach ((string port, string text) in usb)
        {
            string p = port;
            int usedBy = Array.FindIndex(settings.Displays.Take(2).ToArray(), d => d.Port.Equals(p, StringComparison.OrdinalIgnoreCase));
            portMenu.DropDownItems.Add(new ToolStripMenuItem(text + (usedBy >= 0 && usedBy != index ? $" – Display {usedBy + 1}" : ""),
                null, (_, _) => Change(index, s => s.Port = p))
            {
                Checked = slot.Port.Equals(p, StringComparison.OrdinalIgnoreCase),
                Enabled = usedBy < 0 || usedBy == index
            });
        }
        if (WinUsbScaledSession.IsUsbPort(slot.Port) && !usb.Any(d => d.Port.Equals(slot.Port, StringComparison.OrdinalIgnoreCase)))
            portMenu.DropDownItems.Add(new ToolStripMenuItem(WinUsbScaledSession.Label(slot.Port) + " (nicht gefunden)") { Checked = true, Enabled = false });
        if (ports.Length == 0 && usb.Count == 0)
            portMenu.DropDownItems.Add(new ToolStripMenuItem("(kein Display gefunden)") { Enabled = false });
        root.DropDownItems.Add(portMenu);

        var protocol = new ToolStripMenuItem("Protokoll");
        foreach ((string value, string text) in new[] { ("auto", "Automatisch"), ("turzx", "Turzx"), ("xuanfang", "XuanFang (Rev. B)"), ("es55", "Ocypus Sigma ES55 5,5\" (Alpha)") })
            protocol.DropDownItems.Add(new ToolStripMenuItem(text, null, (_, _) => Change(index, s => s.Protocol = value))
                { Checked = slot.Protocol.Equals(value, StringComparison.OrdinalIgnoreCase) });
        root.DropDownItems.Add(protocol);

        if (slot.IsEs55)
        {
            // Untested display: what may have to be tried by hand.
            var es55 = new ToolStripMenuItem("ES55 (Alpha)");
            foreach ((string value, string text) in new[] { ("auto", "Bildformat automatisch"), ("on", "Bilder mit Längen-Header"), ("off", "Bilder ohne Längen-Header") })
                es55.DropDownItems.Add(new ToolStripMenuItem(text, null, (_, _) => Change(index, s => s.Es55Header = value))
                    { Checked = slot.Es55Header.Equals(value, StringComparison.OrdinalIgnoreCase) });
            es55.DropDownItems.Add(new ToolStripSeparator());
            es55.DropDownItems.Add(new ToolStripMenuItem("Helligkeit im Bild abdunkeln", null, (_, _) => Change(index, s => s.Es55Dim = !s.Es55Dim))
                { Checked = slot.Es55Dim });
            root.DropDownItems.Add(es55);
        }

        var brightness = new ToolStripMenuItem("Helligkeit");
        foreach (int level in new[] { 0, 10, 25, 50, 75, 100 })
            brightness.DropDownItems.Add(new ToolStripMenuItem(level == 0 ? "dunkel (0 %)" : $"{level} %", null, (_, _) =>
            {
                slot.Brightness = level;
                settings.Save();
                output.SetBrightness(level);
            })
            { Checked = slot.Brightness == level });
        root.DropDownItems.Add(brightness);

        // Large displays (Turzx USB 4.6" and up, ES55): the flexible ASCT Web layout with the extra values, or the 3.5" screen scaled up.
        bool flex = slot.UsesFlex;
        if (slot.CanFlex)
        {
            var look = new ToolStripMenuItem("Layout");
            look.DropDownItems.Add(new ToolStripMenuItem("Flexibel wie ASCT Web (mehr Werte, volle Auflösung)", null, (_, _) => Change(index, s => s.Layout = "flex"))
                { Checked = flex });
            look.DropDownItems.Add(new ToolStripMenuItem("3,5\"-Bild hochskaliert", null, (_, _) => Change(index, s => s.Layout = "scaled"))
                { Checked = !flex });
            root.DropDownItems.Add(look);

            var view = new ToolStripMenuItem("Ansicht") { Enabled = flex };
            foreach ((string value, string text) in new[] { ("both", "Beides (Schiff und Spieler)"), ("ship", "Schiff"), ("player", "Spieler"), ("all", "Alles (auch Standort, Quantum, Mission, FPS)") })
                view.DropDownItems.Add(new ToolStripMenuItem(text, null, (_, _) => Change(index, s => s.View = value))
                    { Checked = slot.View.Equals(value, StringComparison.OrdinalIgnoreCase) });
            root.DropDownItems.Add(view);
        }

        var layout = new ToolStripMenuItem("Ausrichtung");
        layout.DropDownItems.Add(new ToolStripMenuItem(flex ? "Hochkant (Display steht)" : "Hochkant (Schiff oben, Pilot unten)", null, (_, _) => Change(index, s => s.Landscape = false))
            { Checked = !slot.Landscape });
        layout.DropDownItems.Add(new ToolStripMenuItem(flex ? "Quer (Display liegt, z. B. 4,6\" als Leiste)" : "Quer 90° (Schiff links, Pilot rechts)", null, (_, _) => Change(index, s => s.Landscape = true))
            { Checked = slot.Landscape });
        root.DropDownItems.Add(layout);
        root.DropDownItems.Add(new ToolStripMenuItem("Um 180° drehen", null, (_, _) => Change(index, s => s.Invert = !s.Invert))
            { Checked = slot.Invert });
        root.DropDownItems.Add("Neu senden", null, (_, _) => Change(index, _ => { }));
        return root;
    }

    private void Change(int index, Action<DisplaySlot> edit)
    {
        DisplaySlot slot = settings.Displays[index];
        bool before = slot.IsEs55;
        edit(slot);
        // An ES55 chosen for the first time stands upright and shows everything there is.
        if (slot.IsEs55 && !before)
        {
            slot.Landscape = false;
            slot.View = "all";
        }
        else if (before && !slot.IsEs55 && slot.Port.Length > 0 && slot.View == "all")
            slot.View = "both";
        settings.Save();
        outputs[index].Apply(slot);
        UpdateTooltip();
    }

    private void ShowPreview()
    {
        if (preview is { IsDisposed: false })
        {
            preview.Activate();
            return;
        }
        var form = new PreviewForm(() =>
        {
            lock (previewGate)
                return latest is null ? null : new Bitmap(latest);
        });
        form.FormClosed += (_, _) => preview = null;
        preview = form;
        form.Show();
    }

    private void EnableTelemetry()
    {
        if (ScSetupForms.EnableTelemetry(Title, settings.GameFolder, settings.GameLog) is { } folder)
        {
            settings.GameFolder = folder;
            settings.Save();
        }
    }

    /// <summary>SC 5.0: the passphrase from the game's options, shared by all TURZX programs; used from the next
    /// connect on (within 3 s).</summary>
    private void EditPassphrase() => ScSetupForms.EditPassphrase(Title, settings.GameLog);

    private static void OpenFolder(string folder)
    {
        Directory.CreateDirectory(folder);
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{folder}\"") { UseShellExecute = true });
    }

    private static bool AutostartOn
    {
        get
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(RunValue) is string;
        }
    }

    /// <summary>An autostart entry from TURZX SC Mini (old exe name) now starts this exe under the new name.</summary>
    private static void MigrateAutostart()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            if (key?.GetValue(OldRunValue) is not string)
                return;
            key.DeleteValue(OldRunValue, false);
            key.SetValue(RunValue, $"\"{Environment.ProcessPath}\"");
        }
        catch (Exception)
        {
            // No access to the registry: the menu still shows autostart as off and can set it again.
        }
    }

    private static void ToggleAutostart()
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (key.GetValue(RunValue) is string)
            key.DeleteValue(RunValue, false);
        else
            key.SetValue(RunValue, $"\"{Environment.ProcessPath}\"");
    }

    protected override void ExitThreadCore()
    {
        stop.Cancel();
        icon.Visible = false;
        preview?.Close();
        foreach (DisplayOutput output in outputs)
            output.Dispose();
        lock (previewGate)
            latest?.Dispose();
        icon.Dispose();
        menu.Dispose();
        base.ExitThreadCore();
    }
}

/// <summary>Shows the current screen at its real size, as the displays get it.</summary>
internal sealed class PreviewForm : Form
{
    private readonly Func<Bitmap?> latest;

    internal PreviewForm(Func<Bitmap?> latest)
    {
        this.latest = latest;
        Text = "TURZX ASCT Mini – Vorschau";
        ClientSize = new Size(Dashboard.Width, Dashboard.Height);
        FormBorderStyle = FormBorderStyle.FixedToolWindow;
        StartPosition = FormStartPosition.CenterScreen;
        DoubleBuffered = true;
        BackColor = Color.Black;
        AutoScaleMode = AutoScaleMode.None;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        using Bitmap? frame = latest();
        if (frame is null)
            return;
        if (ClientSize != frame.Size)
            ClientSize = frame.Size;   // display 1 switched orientation
        e.Graphics.DrawImage(frame, new Rectangle(0, 0, frame.Width, frame.Height));
    }
}
