using System.Diagnostics;
using System.Drawing;
using System.IO.Ports;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using TURZX.NativeTheme.Runner;
using TURZX.StarCitizen.Bridge;
using TURZX.StarCitizen.Bridge.Telemetry;
using TURZX.StarCitizen.Localization;
using TURZX.WinUsbDisplay.Studio.NativeTheme;

namespace TURZX.StarCitizen.Mini;

/// <summary>
/// Tray icon: reads the game's telemetry, draws the Star Citizen screen once a second and sends it to
/// display 1 and display 2. Each display has its own COM port, protocol, backlight and 180° turn.
/// </summary>
internal sealed class MiniTray : ApplicationContext
{
    private const string Title = "TURZX ASCT Mini";
    /// <summary>Set by the release build from its tag; 0.0.0 = own build.</summary>
    private static readonly string AppVersion = typeof(MiniTray).Assembly.GetName().Version?.ToString(3) ?? "?";
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValue = "TURZX ASCT Mini";
    /// <summary>Autostart entry of versions before the rename to ASCT (Dec 2026).</summary>
    private const string OldRunValue = "TURZX SC Mini";

    private readonly MiniSettings settings;
    private readonly NotifyIcon icon;
    private readonly ContextMenuStrip menu = new();
    private readonly SynchronizationContext ui;
    private readonly CancellationTokenSource stop = new();
    private readonly EventWaitHandle showSignal;
    private readonly LiveState live = new();
    private readonly DisplayOutput[] outputs;
    private readonly Lock previewGate = new();
    private Bitmap? latest;
    private string gameState = "offline";
    private Form? preview;
    private IReadOnlyList<(string Port, string Label)> usbDisplays = [];

    internal MiniTray(MiniSettings settings, EventWaitHandle showSignal)
    {
        this.settings = settings;
        this.showSignal = showSignal;
        MigrateAutostart();
        ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        icon = new NotifyIcon
        {
            Icon = TrayIcon(),
            Text = $"{Title} {AppVersion}",
            ContextMenuStrip = menu,
            Visible = true
        };
        menu.Opening += (_, _) => BuildMenu();
        // Left click opens the same menu as the right click.
        icon.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) ShowMenu(); };
        icon.BalloonTipClicked += (_, _) => ShowMenu();

        outputs = settings.Displays.Take(2).Select((slot, i) => new DisplayOutput(i + 1, slot)).ToArray();
        foreach (DisplayOutput output in outputs)
        {
            DisplayOutput o = output;
            string lastError = "";
            o.StatusChanged += () => ui.Post(_ =>
            {
                UpdateTooltip();
                // One balloon per new error, not one every retry.
                if (o.IsError && o.Status != lastError)
                    icon.ShowBalloonTip(5000, Title, o.ToString(), ToolTipIcon.Warning);
                lastError = o.IsError ? o.Status : "";
            }, null);
        }

        string shipsFolder = ShipsFolder.Path_;
        // SC 5.0 passphrase: the one shared by all TURZX programs (older versions kept it in settings.json).
        SharedPassphrase.Migrate(settings.Passphrase);
        if (settings.Passphrase is not null && SharedPassphrase.Saved()) { settings.Passphrase = null; settings.Save(); }
        _ = TelemetryReader.RunAsync(settings.Target, settings.GameLog, live, stop.Token, () => null);
        _ = Task.Run(() => RenderLoop(shipsFolder, stop.Token));
        // Started again (shortcut, Start menu): the second instance sets the event, this one opens its menu.
        _ = Task.Run(() =>
        {
            try
            {
                while (!stop.IsCancellationRequested)
                    if (showSignal.WaitOne(400) && !stop.IsCancellationRequested)
                        ui.Post(_ => ShowMenu(), null);
            }
            catch (ObjectDisposedException) { } // program is closing
        });
        UpdateTooltip();
        // Only on the first start: where the program is and how to open it. Not at every Windows start.
        if (!settings.TrayHintShown)
        {
            settings.TrayHintShown = true;
            settings.Save();
            ui.Post(_ => icon.ShowBalloonTip(8000, Title, Localizer.T("tray.running_hint"), ToolTipIcon.Info), null);
        }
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
                            bmp = flexDashboard.Render(values, key.Item2, size.Width, size.Height, lightsOn, DisplaySlot.Compact(size));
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
                    ? $"ship:{s}"
                    : state is "ship" or "foot" or "menu" or "auth" or "stale" or "nopass" ? state : "offline";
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
        string text = $"{Title} {AppVersion}\nSC: {StateText()}\n" + string.Join("\n", outputs.Select(o => o.ToString()));
        icon.Text = text.Length > 127 ? text[..127] : text;
    }

    /// <summary>Localized current game state for the tray menu and tooltip.</summary>
    private string StateText()
    {
        int separator = gameState.IndexOf(':');
        if (separator > 0 && gameState[..separator] == "ship")
            return Localizer.F("tray.state.ship_named", gameState[(separator + 1)..]);
        return Localizer.T("tray.state." + gameState);
    }

    private void BuildMenu()
    {
        menu.Items.Clear();
        menu.Items.Add(new ToolStripMenuItem(Localizer.F("tray.star_citizen", StateText())) { Enabled = false });
        menu.Items.Add(new ToolStripSeparator());

        string[] ports = SerialPort.GetPortNames().Distinct(StringComparer.OrdinalIgnoreCase).Order().ToArray();
        usbDisplays = WinUsbScaledSession.List();
        for (int i = 0; i < outputs.Length; i++)
            menu.Items.Add(DisplayMenu(i, ports));

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(Localizer.T("tray.preview"), null, (_, _) => ShowPreview());
        menu.Items.Add(Localizer.T("tray.enable_telemetry"), null, (_, _) => EnableTelemetry());
        menu.Items.Add(new ToolStripMenuItem(Localizer.T("tray.passphrase"), null, (_, _) => EditPassphrase())
            { Checked = SharedPassphrase.Candidates(null, settings.GameLog).Count > 0 });
        menu.Items.Add(Localizer.T("tray.open_ships"), null, (_, _) => OpenFolder(ShipsFolder.Path_));
        menu.Items.Add(new ToolStripMenuItem(Localizer.T("tray.stars"), null, (_, _) =>
        {
            settings.Stars = !settings.Stars;
            settings.Save();
        }) { Checked = settings.Stars });
        menu.Items.Add(new ToolStripMenuItem(Localizer.T("tray.autostart"), null, (_, _) => ToggleAutostart()) { Checked = AutostartOn });
        menu.Items.Add(new ToolStripSeparator());

        var language = new ToolStripMenuItem(Localizer.T("tray.language"));
        string preference = Localizer.NormalizePreference(settings.Language);
        language.DropDownItems.Add(new ToolStripMenuItem(Localizer.T("language.auto"), null, (_, _) => ChangeLanguage("auto"))
            { Checked = preference == "auto" });
        foreach (string code in Localizer.AvailableLanguages)
            language.DropDownItems.Add(new ToolStripMenuItem(Localizer.DisplayName(code), null, (_, _) => ChangeLanguage(code))
                { Checked = preference.Equals(code, StringComparison.OrdinalIgnoreCase) });
        menu.Items.Add(language);
        menu.Items.Add(new ToolStripMenuItem(Localizer.F("tray.version", AppVersion)) { Enabled = false });
        menu.Items.Add(Localizer.T("tray.exit"), null, (_, _) => ExitThread());
    }

    /// <summary>Applies and saves the menu choice. Text and dashboard drawings use the new language immediately.</summary>
    private void ChangeLanguage(string preference)
    {
        settings.Language = Localizer.NormalizePreference(preference);
        settings.Save();
        Localizer.SetLanguage(settings.Language);
        UpdateTooltip();
        if (preview is { IsDisposed: false })
            preview.Text = Localizer.T("preview.title");
    }

    private ToolStripMenuItem DisplayMenu(int index, string[] ports)
    {
        DisplaySlot slot = settings.Displays[index];
        DisplayOutput output = outputs[index];
        var root = new ToolStripMenuItem(slot.Port.Length == 0
            ? Localizer.F("display.menu.off", index + 1)
            : Localizer.F("display.menu.on", index + 1, output.Status));

        var portMenu = new ToolStripMenuItem(Localizer.T("display.port"));
        portMenu.DropDownItems.Add(new ToolStripMenuItem(Localizer.T("display.port.off"), null, (_, _) => Change(index, s => s.Port = ""))
            { Checked = slot.Port.Length == 0 });
        foreach (string port in ports)
        {
            string p = port;
            string label = PortIdentity.Detect(p) is { } kind ? $"{p} ({PortIdentity.Name(kind)})" : p;
            int usedBy = Array.FindIndex(settings.Displays.Take(2).ToArray(), d => d.Port.Equals(p, StringComparison.OrdinalIgnoreCase));
            if (usedBy >= 0 && usedBy != index)
                label += " – " + Localizer.F("display.port.used_by", usedBy + 1);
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
            portMenu.DropDownItems.Add(new ToolStripMenuItem(text + (usedBy >= 0 && usedBy != index ? " – " + Localizer.F("display.port.used_by", usedBy + 1) : ""),
                null, (_, _) => Change(index, s => s.Port = p))
            {
                Checked = slot.Port.Equals(p, StringComparison.OrdinalIgnoreCase),
                Enabled = usedBy < 0 || usedBy == index
            });
        }
        if (WinUsbScaledSession.IsUsbPort(slot.Port) && !usb.Any(d => d.Port.Equals(slot.Port, StringComparison.OrdinalIgnoreCase)))
            portMenu.DropDownItems.Add(new ToolStripMenuItem(Localizer.F("display.port.not_found", WinUsbScaledSession.Label(slot.Port))) { Checked = true, Enabled = false });
        if (ports.Length == 0 && usb.Count == 0)
            portMenu.DropDownItems.Add(new ToolStripMenuItem(Localizer.T("display.port.none_found")) { Enabled = false });
        root.DropDownItems.Add(portMenu);

        var protocol = new ToolStripMenuItem(Localizer.T("display.menu.protocol"));
        foreach ((string value, string text) in new[] { ("auto", Localizer.T("protocol.auto")), ("turzx", "Turzx"), ("xuanfang", "XuanFang (Rev. B)"), ("es55", Localizer.T("protocol.es55")) })
            protocol.DropDownItems.Add(new ToolStripMenuItem(text, null, (_, _) => Change(index, s => s.Protocol = value))
                { Checked = slot.Protocol.Equals(value, StringComparison.OrdinalIgnoreCase) });
        root.DropDownItems.Add(protocol);

        if (slot.IsEs55)
        {
            // Untested display: what may have to be tried by hand.
            var es55 = new ToolStripMenuItem(Localizer.T("es55.menu"));
            foreach ((string value, string text) in new[] { ("auto", Localizer.T("es55.header.auto")), ("on", Localizer.T("es55.header.on")), ("off", Localizer.T("es55.header.off")) })
                es55.DropDownItems.Add(new ToolStripMenuItem(text, null, (_, _) => Change(index, s => s.Es55Header = value))
                    { Checked = slot.Es55Header.Equals(value, StringComparison.OrdinalIgnoreCase) });
            es55.DropDownItems.Add(new ToolStripSeparator());
            es55.DropDownItems.Add(new ToolStripMenuItem(Localizer.T("es55.dim"), null, (_, _) => Change(index, s => s.Es55Dim = !s.Es55Dim))
                { Checked = slot.Es55Dim });
            root.DropDownItems.Add(es55);
        }

        var brightness = new ToolStripMenuItem(Localizer.T("display.menu.brightness"));
        foreach (int level in new[] { 0, 10, 25, 50, 75, 100 })
            brightness.DropDownItems.Add(new ToolStripMenuItem(level == 0 ? Localizer.T("display.brightness.dark") : $"{level} %", null, (_, _) =>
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
            var look = new ToolStripMenuItem(Localizer.T("display.menu.layout"));
            look.DropDownItems.Add(new ToolStripMenuItem(Localizer.T("display.layout.flex"), null, (_, _) => Change(index, s => s.Layout = "flex"))
                { Checked = flex });
            look.DropDownItems.Add(new ToolStripMenuItem(Localizer.T("display.layout.scaled"), null, (_, _) => Change(index, s => s.Layout = "scaled"))
                { Checked = !flex });
            root.DropDownItems.Add(look);
        }

        // Branch multipage: every display can switch between the views (3.5" too: pages drawn at 320 x 480).
        // "Everything" only from 5": on 3.5" its text would be too small to read.
        var view = new ToolStripMenuItem(Localizer.T("display.menu.view"));
        foreach ((string value, string text) in new[]
        {
            ("both", Localizer.T(flex ? "part.both" : "part.both_35")), ("ship", Localizer.T("part.ship")), ("player", Localizer.T("part.player")),
            ("nav", Localizer.T("part.nav")), ("flight", Localizer.T("part.flight")), ("perf", Localizer.T("part.perf")),
            ("mission", Localizer.T("part.mission")), ("quantum", Localizer.T("part.quantum")),
            ("ship_min", Localizer.T("part.ship_min")), ("player_min", Localizer.T("part.player_min")),
        }.Concat(slot.CanShowAll ? [("all", Localizer.T("part.all"))] : Array.Empty<(string, string)>()))
            view.DropDownItems.Add(new ToolStripMenuItem(text, null, (_, _) => Change(index, s => s.View = value))
                { Checked = slot.View.Equals(value, StringComparison.OrdinalIgnoreCase) });
        root.DropDownItems.Add(view);

        var layout = new ToolStripMenuItem(Localizer.T("display.menu.orientation"));
        layout.DropDownItems.Add(new ToolStripMenuItem(Localizer.T(flex ? "display.orientation.portrait_flex" : "display.orientation.portrait"), null, (_, _) => Change(index, s => s.Landscape = false))
            { Checked = !slot.Landscape });
        layout.DropDownItems.Add(new ToolStripMenuItem(Localizer.T(flex ? "display.orientation.landscape_flex" : "display.orientation.landscape"), null, (_, _) => Change(index, s => s.Landscape = true))
            { Checked = slot.Landscape });
        root.DropDownItems.Add(layout);
        root.DropDownItems.Add(new ToolStripMenuItem(Localizer.T("display.menu.invert"), null, (_, _) => Change(index, s => s.Invert = !s.Invert))
            { Checked = slot.Invert });
        root.DropDownItems.Add(Localizer.T("display.menu.resend"), null, (_, _) => Change(index, _ => { }));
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
        Text = Localizer.T("preview.title");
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
