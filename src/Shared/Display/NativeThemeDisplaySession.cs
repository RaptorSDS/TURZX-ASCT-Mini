using System.Drawing;

namespace TURZX.WinUsbDisplay.Studio.NativeTheme;

/// <summary>Serial protocol spoken by a 3.5-inch theme display.</summary>
internal enum NativeThemeProtocol
{
    /// <summary>Turzx / Turing 3.5" (serial USB35INCHIPS…), the original protocol of this project.</summary>
    Turzx,
    /// <summary>XuanFang 3.5" (hardware revision B / flagship). Beta: not yet tested on real hardware.</summary>
    XuanFang,
    /// <summary>Ocypus Sigma ES55 5.5" and other HONGTAI / TXW818 displays (USB 33C3). Beta: tested on one real ES55 (firmware 4.1).</summary>
    Es55
}

/// <summary>A serial session that can show rendered theme frames on a 3.5-inch display.</summary>
internal interface INativeThemeDisplaySession : IDisposable
{
    /// <summary>Runs the protocol's start sequence: handshake, orientation and backlight.</summary>
    void Start(bool landscape, bool invert, int width, int height, byte brightness);

    /// <summary>Sets the backlight, 0 (darkest) to 255 (brightest).</summary>
    void SetBrightness(byte brightness);

    /// <summary>Sends the whole frame.</summary>
    void SendFrame(Bitmap bitmap);

    /// <summary>Sends only one rectangle of the frame.</summary>
    void SendRegion(Bitmap bitmap, Rectangle region);

    /// <summary>True when the display takes only whole frames (USB displays): send the full frame instead of the changed tiles.</summary>
    bool SendsWholeFrames => false;

    /// <summary>What the display said about itself (model, firmware), for the status line; null when it says nothing.</summary>
    string? Details => null;

    /// <summary>Throws when a display that is fed in the background has failed. Call it regularly, also without new frames.</summary>
    void CheckAlive() { }
}

/// <summary>Opens the session that matches a protocol.</summary>
internal static class NativeThemeDisplaySession
{
    /// <summary>Parses "turzx", "xuanfang" or "es55" (case-insensitive); anything else falls back to Turzx.</summary>
    internal static NativeThemeProtocol ParseProtocol(string? value) =>
        value?.Trim().ToLowerInvariant() switch
        {
            "xuanfang" => NativeThemeProtocol.XuanFang,
            "es55" => NativeThemeProtocol.Es55,
            _ => NativeThemeProtocol.Turzx
        };

    /// <summary>
    /// Native size of a display larger than 3.5" (Turzx USB or ES55), which also takes pictures of its own size;
    /// null for the 3.5" displays.
    /// </summary>
    internal static Size? LargePanelSize(NativeThemeProtocol protocol, string? port) =>
        WinUsbScaledSession.IsUsbPort(port) ? WinUsbScaledSession.PanelSize(port)
        : protocol == NativeThemeProtocol.Es55 ? Es55SerialSession.DefaultPanelSize
        : null;

    /// <summary>
    /// Opens the COM port with the session class of the given protocol; a "usb:…" port is a larger Turzx USB display
    /// (4.6", 5.2", …), which gets the frame scaled up whatever the protocol says.
    /// </summary>
    internal static INativeThemeDisplaySession Open(NativeThemeProtocol protocol, string portName, Es55Options? es55 = null) =>
        WinUsbScaledSession.IsUsbPort(portName) ? new WinUsbScaledSession(portName) : protocol switch
        {
            NativeThemeProtocol.XuanFang => new XuanFangSerialSession(portName),
            NativeThemeProtocol.Es55 => new Es55SerialSession(portName, es55),
            _ => new NativeThemeSerialSession(portName)
        };
}
