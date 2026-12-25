using System.Drawing;
using System.IO.Ports;
using System.Text.Json;
using TURZX.NativeTheme.Runner;
using TURZX.StarCitizen.Bridge;
using TURZX.WinUsbDisplay.Studio.NativeTheme;

namespace TURZX.StarCitizen.Mini;

/// <summary>%APPDATA%\TURZX.SC.Mini\settings.json: game address and the two displays.</summary>
internal sealed class MiniSettings
{
    /// <summary>The game's local gRPC server.</summary>
    public string Target { get; set; } = "http://127.0.0.1:2942";
    /// <summary>UI language: a code from locales\*.ini ("en", "de", "other", …) or "auto" (Windows display language).
    /// Without the field: LanguageDefault.Code (English on main, German on the deutsch branch).</summary>
    public string Language { get; set; } = TURZX.StarCitizen.Localization.LanguageDefault.Code;
    /// <summary>The "running in the notification area" hint was shown once (first start only, not at every autostart).</summary>
    public bool TrayHintShown { get; set; }
    /// <summary>Optional Game.log; when set, the server address is read from it on every connect.</summary>
    public string? GameLog { get; set; }
    /// <summary>Older versions: the SC 5.0 passphrase. Now kept once for all TURZX programs (SharedPassphrase);
    /// moved there at start.</summary>
    public string? Passphrase { get; set; }
    /// <summary>Star Citizen folder picked by hand for "Telemetrie einschalten" (LIVE, PTU …), when not found by itself.</summary>
    public string? GameFolder { get; set; }
    public List<DisplaySlot> Displays { get; set; } = [];
    /// <summary>Stars drifting round the ring after 15 minutes offline or in the menu (screen saver).</summary>
    public bool Stars { get; set; } = true;

    internal static string Folder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TURZX.SC.Mini");

    private static string File_ => Path.Combine(Folder, "settings.json");

    internal static MiniSettings Load()
    {
        MiniSettings? loaded = null;
        try
        {
            if (File.Exists(File_))
                loaded = FromJson(File.ReadAllText(File_));
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { }
        bool fresh = loaded is null;
        loaded ??= new MiniSettings();
        while (loaded.Displays.Count < 2)
            loaded.Displays.Add(new DisplaySlot());
        if (fresh)
            loaded.AssignDetectedPorts();
        return loaded;
    }

    /// <summary>
    /// Reads saved settings. Settings from before the language choice (no "Language" field) were made with the
    /// German-only versions: they keep German, so an update never changes the screen; another language only when
    /// the user picks it in the menu. Only a fresh install starts with <see cref="TURZX.StarCitizen.Localization.LanguageDefault.Code"/>.
    /// </summary>
    internal static MiniSettings? FromJson(string json)
    {
        MiniSettings? settings = JsonSerializer.Deserialize<MiniSettings>(json);
        if (settings is not null)
        {
            using JsonDocument doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind == JsonValueKind.Object && !doc.RootElement.EnumerateObject()
                    .Any(p => p.Name.Equals(nameof(Language), StringComparison.OrdinalIgnoreCase)))
                settings.Language = "de";
        }
        return settings;
    }

    /// <summary>First start: Turzx port to display 1, XuanFang port to display 2, when Windows tells them apart.</summary>
    private void AssignDetectedPorts()
    {
        foreach (string port in SerialPort.GetPortNames().Order())
        {
            switch (PortIdentity.Detect(port))
            {
                case NativeThemeProtocol.Turzx when Displays[0].Port.Length == 0: Displays[0].Port = port; break;
                case NativeThemeProtocol.XuanFang when Displays[1].Port.Length == 0: Displays[1].Port = port; break;
                case NativeThemeProtocol.Es55 when Displays.Find(d => d.Port.Length == 0) is { } free:
                    free.Port = port;
                    free.View = "all";
                    break;
            }
        }
    }

    internal void Save()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(File_, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}

/// <summary>One display: COM port (empty = off), protocol, backlight and 180° turn.</summary>
internal sealed class DisplaySlot
{
    public string Port { get; set; } = "";
    /// <summary>"auto" (from the USB serial, Turzx if unknown), "turzx", "xuanfang" or "es55" (alpha).</summary>
    public string Protocol { get; set; } = "auto";
    /// <summary>ES55 only: length header round each picture, "auto" (from the firmware), "on" or "off".</summary>
    public string Es55Header { get; set; } = "auto";
    /// <summary>ES55 only: darken the picture itself instead of the backlight.</summary>
    public bool Es55Dim { get; set; }
    public int Brightness { get; set; } = 25;
    public bool Invert { get; set; }
    /// <summary>Turned 90°: 480 x 320, ship on the left half, pilot on the right half.</summary>
    public bool Landscape { get; set; }
    /// <summary>Large USB displays and the ES55 (long side 960 px or more): "flex" = the ASCT Web layout drawn at the panel's own
    /// resolution with the extra values, "scaled" = the 3.5" screen scaled up.</summary>
    public string Layout { get; set; } = "flex";
    /// <summary>Branch multipage, every display: "both", "ship", "player", "nav", "flight", "perf", "mission"; from 5" also "all".
    /// New and old settings start with "both", the screen from before; another view only when the user picks it.
    /// On a 3.5" display (and the scaled layout) "both" is the 3.5" screen, every other view a page drawn at 320 x 480.</summary>
    public string View { get; set; } = "both";

    /// <summary>Smallest long side (px) that gets the flexible layout: 4.6" (960 x 320) and up.</summary>
    internal const int FlexMinLongSide = 960;

    /// <summary>Native size of the large display on this port (Turzx USB or ES55), null for a 3.5" display.</summary>
    private Size? PanelSize() =>
        Port.Length == 0 ? null : NativeThemeDisplaySession.LargePanelSize(IsEs55 ? NativeThemeProtocol.Es55 : NativeThemeProtocol.Turzx, Port);

    internal bool IsEs55 => Port.Length > 0 && !WinUsbScaledSession.IsUsbPort(Port) && Resolve().Protocol == NativeThemeProtocol.Es55;

    internal Es55Options Es55 => new(Es55Header, Es55Dim);

    /// <summary>True when this port is a large display that can show the flexible layout.</summary>
    internal bool CanFlex =>
        PanelSize() is { } panel && Math.Max(panel.Width, panel.Height) >= FlexMinLongSide;

    /// <summary>Smallest long side (px) that may show more information (view "all"): 5" and up (Turzx 5.2" 1280 x 720).</summary>
    internal const int MoreInfoMinLongSide = 1280;

    /// <summary>True for a display from 5" in the flexible layout (Turzx 5.2", the 5.5" ES55): the view menu also offers "all".</summary>
    internal bool CanShowAll =>
        UsesFlex && (IsEs55 || PanelSize() is { } panel && Math.Max(panel.Width, panel.Height) >= MoreInfoMinLongSide);

    internal bool UsesFlex => CanFlex && !Layout.Equals("scaled", StringComparison.OrdinalIgnoreCase);

    /// <summary>The picture size for the flexible layout (landscape or portrait as chosen), or null for the 3.5" screen.</summary>
    internal Size? FlexSize()
    {
        if (!UsesFlex || PanelSize() is not { } panel)
            return Part == FlexDashboard.Part.Both ? null : Landscape ? new Size(480, 320) : new Size(320, 480);
        int longSide = Math.Max(panel.Width, panel.Height), shortSide = Math.Min(panel.Width, panel.Height);
        return Landscape ? new Size(longSide, shortSide) : new Size(shortSide, longSide);
    }

    internal FlexDashboard.Part Part => View.Equals("all", StringComparison.OrdinalIgnoreCase)
        ? CanShowAll ? FlexDashboard.Part.All : FlexDashboard.Part.Both : FlexDashboard.ParsePart(View);

    /// <summary>Displays up to 5.2" (long side 1280 px or less): the SC 5.0 pages in their short form, larger values.</summary>
    internal static bool Compact(Size size) => Math.Max(size.Width, size.Height) <= MoreInfoMinLongSide;

    internal DisplaySlot Copy() => (DisplaySlot)MemberwiseClone();

    internal byte BrightnessByte => (byte)(Math.Clamp(Brightness, 0, 100) * 255 / 100);

    /// <summary>The protocol to speak and, for a fixed choice, why not to (other display on that port).</summary>
    internal (NativeThemeProtocol Protocol, string? Problem) Resolve()
    {
        NativeThemeProtocol? detected = PortIdentity.Detect(Port);
        if (Protocol.Equals("auto", StringComparison.OrdinalIgnoreCase))
            return (detected ?? NativeThemeProtocol.Turzx, null);
        NativeThemeProtocol wanted = NativeThemeDisplaySession.ParseProtocol(Protocol);
        return (wanted, PortIdentity.Mismatch(wanted, detected));
    }
}
