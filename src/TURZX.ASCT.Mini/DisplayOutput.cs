using System.Drawing;
using TURZX.NativeTheme.Runner;
using TURZX.StarCitizen.Bridge;
using TURZX.StarCitizen.Localization;
using TURZX.WinUsbDisplay.Studio.NativeTheme;

namespace TURZX.StarCitizen.Mini;

/// <summary>
/// Feeds one display on its own thread: opens the port, sends the whole screen once (about 30 s on a Turzx),
/// then only the tiles that changed. When the port is missing or busy it tries again every few seconds,
/// so a display plugged in later starts by itself.
/// </summary>
internal sealed class DisplayOutput : IDisposable
{
    private static readonly TimeSpan RetryAfter = TimeSpan.FromSeconds(5);

    private readonly int index;
    private readonly Lock gate = new();
    private readonly AutoResetEvent signal = new(false);
    private readonly Thread thread;
    private DisplaySlot slot;
    private Size? flexSize;
    private Bitmap? pending;
    private bool restart, brightnessChanged, stopping;
    private volatile StatusMessage status = new("display.status.off", [], false);

    private sealed record StatusMessage(string Key, object?[] Args, bool IsError);

    internal string Status => Localizer.F(status.Key, status.Args);
    internal bool IsError => status.IsError;
    internal event Action? StatusChanged;

    internal DisplayOutput(int index, DisplaySlot slot)
    {
        this.index = index;
        this.slot = slot.Copy();
        flexSize = this.slot.FlexSize();
        thread = new Thread(Run) { IsBackground = true, Name = $"Display {index}" };
        thread.Start();
    }

    /// <summary>New port, protocol or orientation: close and open again with these settings.</summary>
    internal void Apply(DisplaySlot settings)
    {
        lock (gate)
        {
            slot = settings.Copy();
            flexSize = slot.FlexSize();
            restart = true;
            pending?.Dispose();   // may still be in the old orientation
            pending = null;
        }
        signal.Set();
    }

    /// <summary>Only the backlight: changed on the open port, nothing resent.</summary>
    internal void SetBrightness(int percent)
    {
        lock (gate) { slot.Brightness = percent; brightnessChanged = true; }
        signal.Set();
    }

    /// <summary>Whether this display wants the landscape screen (480 x 320).</summary>
    internal bool Landscape
    {
        get { lock (gate) return slot.Landscape; }
    }

    /// <summary>Large USB display with the flexible layout: the picture size to draw; null = the 3.5" screen.</summary>
    internal Size? FlexSize
    {
        get { lock (gate) return flexSize; }
    }

    /// <summary>Flexible layout: ship, player or both.</summary>
    internal FlexDashboard.Part Part
    {
        get { lock (gate) return slot.Part; }
    }

    /// <summary>The newest screen; the display takes a copy when it is ready for it.</summary>
    internal void Show(Bitmap frame)
    {
        var copy = new Bitmap(frame);
        lock (gate)
        {
            if (flexSize is { } size ? frame.Size != size : slot.Landscape != frame.Width > frame.Height)
            {
                copy.Dispose();   // rendered before the orientation or layout changed
                return;
            }
            pending?.Dispose();
            pending = copy;
        }
        signal.Set();
    }

    private Bitmap? TakePending()
    {
        lock (gate)
        {
            Bitmap? frame = pending;
            pending = null;
            return frame;
        }
    }

    private void Run()
    {
        while (true)
        {
            DisplaySlot current;
            lock (gate)
            {
                if (stopping) return;
                current = slot.Copy();
                flexSize = slot.FlexSize();   // an ES55 is only known once Windows has seen it
                restart = brightnessChanged = false;
            }
            if (current.Port.Length == 0)
            {
                SetStatus("display.status.off", false);
                signal.WaitOne();
                continue;
            }
            Play(current);
            lock (gate)
                if (stopping) return;
            if (!restart)
                signal.WaitOne(RetryAfter);
        }
    }

    private void Play(DisplaySlot settings)
    {
        (NativeThemeProtocol protocol, string? problem) = settings.Resolve();
        if (problem is not null)
        {
            NativeThemeProtocol wanted = NativeThemeDisplaySession.ParseProtocol(settings.Protocol);
            if (PortIdentity.Detect(settings.Port) is { } detected && detected != wanted)
                SetStatus("display.error.wrong_protocol", true, PortIdentity.Name(detected), PortIdentity.Name(wanted));
            else
                SetStatus("display.status.error_problem", true, problem);
            return;
        }
        string label = WinUsbScaledSession.IsUsbPort(settings.Port)
            ? WinUsbScaledSession.Label(settings.Port)
            : $"{settings.Port} {PortIdentity.Name(protocol)}";
        Bitmap? shown = null;
        try
        {
            // Wait for the first screen, so there is something to send right after the start sequence.
            while ((shown = TakePending()) is null)
            {
                signal.WaitOne(500);
                lock (gate)
                    if (stopping || restart) return;
            }
            SetStatus("display.status.connecting", false, label);
            using INativeThemeDisplaySession session = NativeThemeDisplaySession.Open(protocol, settings.Port, settings.Es55);
            session.Start(shown.Width > shown.Height, settings.Invert, shown.Width, shown.Height, settings.BrightnessByte);
            if (session.Details is { } details)
                label += $" Alpha: {details}";
            SetStatus("display.status.sending", false, label);
            session.SendFrame(shown);
            SetStatus("display.status.running", false, label);

            while (true)
            {
                signal.WaitOne(1000);
                session.CheckAlive();
                bool newBrightness;
                int brightness;
                lock (gate)
                {
                    if (stopping || restart) break;
                    newBrightness = brightnessChanged;
                    brightnessChanged = false;
                    brightness = slot.Brightness;
                }
                if (newBrightness)
                    session.SetBrightness((byte)(Math.Clamp(brightness, 0, 100) * 255 / 100));
                if (TakePending() is not { } next)
                    continue;
                if (next.Size != shown.Size)
                {
                    // Orientation changed under way: open again with the new size.
                    next.Dispose();
                    lock (gate) restart = true;
                    break;
                }
                IReadOnlyList<Rectangle> changed = NativeThemeFrameDiff.FindRegions(shown, next);
                if (session.SendsWholeFrames)
                {
                    if (changed.Count > 0)
                        session.SendFrame(next);   // USB display or ES55: whole frame, fitted to the panel
                }
                else
                    foreach (Rectangle region in changed)
                        session.SendRegion(next, region);
                shown.Dispose();
                shown = next;
            }
        }
        catch (UnauthorizedAccessException)
        {
            SetStatus("display.status.port_busy", true, settings.Port);
        }
        catch (Exception error) when (error is IOException or InvalidOperationException or ArgumentException
            or TimeoutException or InvalidDataException or NotSupportedException or System.ComponentModel.Win32Exception)
        {
            SetStatus("display.status.error_port", true, settings.Port, error.Message);
        }
        finally
        {
            shown?.Dispose();
        }
    }

    private void SetStatus(string key, bool isError, params object?[] args)
    {
        if (status.Key == key && status.IsError == isError && status.Args.SequenceEqual(args)) return;
        status = new StatusMessage(key, args, isError);
        StatusChanged?.Invoke();
    }

    public void Dispose()
    {
        lock (gate) stopping = true;
        signal.Set();
        thread.Join(TimeSpan.FromSeconds(3));
        lock (gate)
        {
            pending?.Dispose();
            pending = null;
        }
    }

    public override string ToString() => Localizer.F("display.with_status", Localizer.F("display.name", index), Status);
}
