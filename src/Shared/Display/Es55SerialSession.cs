using System.Drawing;
using System.Globalization;
using System.IO;
using System.IO.Ports;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace TURZX.WinUsbDisplay.Studio.NativeTheme;

/// <summary>What cannot be told from outside while the ES55 is untested; both are menu entries.</summary>
/// <param name="Header">Length header round each JPEG: "auto" (from the firmware version), "on" or "off".</param>
/// <param name="SoftwareDim">Darken the picture itself, for panels that ignore the brightness command.</param>
internal sealed record Es55Options(string Header = "auto", bool SoftwareDim = false);

/// <summary>The bytes to and from the display; a COM port, or a simulated panel in the tests.</summary>
internal interface IEs55Link : IDisposable
{
    void Write(ReadOnlySpan<byte> data);
    /// <summary>Returns what has arrived, 0 when nothing came within a short time.</summary>
    int Read(byte[] buffer);
    void DiscardInput();
}

/// <summary>
/// ALPHA: Ocypus Sigma ES55 (5.5", 960 x 480) and other HONGTAI / TXW818 displays (USB vendor 33C3, serial port).
/// Protocol facts from public projects (list and licenses: docs/es55-display.md), no code taken from them;
/// not yet checked on real hardware.
/// The display takes whole JPEG frames only and falls back to its own start picture about 3 s after the last one,
/// so one thread owns the port, repeats the newest frame and keeps live mode on between frames, never inside one.
/// Command 0x0C starts a firmware update and must never be sent.
/// </summary>
internal sealed class Es55SerialSession : INativeThemeDisplaySession
{
    internal const int VendorId = 0x33C3;
    /// <summary>Size to lay pictures out for before the display is asked; the frame is fitted to the size it reports.</summary>
    internal static readonly Size DefaultPanelSize = new(960, 480);

    internal const byte BrightnessCommand = 0x03;
    internal const byte InfoCommand = 0x06;
    internal const byte LiveCommand = 0x11;
    /// <summary>Larger frames can hang the display.</summary>
    internal const int MaxJpegBytes = 80 * 1024;

    private static readonly byte[] ClearSequence = [0xFF, 0xD9, 0xFF, 0xD9, 0, 0, 0, 0];
    private static readonly TimeSpan RepeatFrameAfter = TimeSpan.FromMilliseconds(750);
    private static readonly TimeSpan RepeatLiveAfter = TimeSpan.FromMilliseconds(1400);
    /// <summary>At most 25 frames per second.</summary>
    private static readonly TimeSpan MinFrameGap = TimeSpan.FromMilliseconds(40);

    private readonly IEs55Link link;
    private readonly Es55Options options;
    private readonly object gate = new();
    private readonly AutoResetEvent signal = new(false);
    private Thread? sender;
    private volatile bool stopping;
    private bool invert;
    private bool header;
    private byte brightness;
    private bool brightnessChanged;
    private Bitmap? frame;
    private byte[]? packet;
    private Exception? failure;

    /// <summary>What the display said about itself; set by Start.</summary>
    internal Es55Info? Info { get; private set; }

    internal Es55SerialSession(string portName, Es55Options? options = null)
        : this(new SerialLink(portName), options) { }

    internal Es55SerialSession(IEs55Link link, Es55Options? options = null)
    {
        this.link = link;
        this.options = options ?? new Es55Options();
    }

    public bool SendsWholeFrames => true;

    public string? Details => Info is { } info
        ? string.Create(CultureInfo.InvariantCulture,
            $"{info.Model} {info.Width}x{info.Height}, FW {info.Version}, {(header ? "mit" : "ohne")} Längen-Header")
        : null;

    /// <summary>Clears a half-sent picture, asks the display who it is and starts the sending thread.</summary>
    public void Start(bool landscape, bool invert, int width, int height, byte brightness)
    {
        if (sender is null)
        {
            Thread.Sleep(500);
            link.Write(ClearSequence);
            Thread.Sleep(300);
            // Nothing else is sent before a valid answer, so a different device on this port gets no picture data.
            Info = ReadInfo();
            header = UsesHeader(options.Header, Info.Version);
        }
        lock (gate)
        {
            this.invert = invert;
            this.brightness = brightness;
            brightnessChanged = true;
        }
        if (sender is null)
        {
            sender = new Thread(SendLoop) { IsBackground = true, Name = "ES55" };
            sender.Start();
        }
    }

    public void SetBrightness(byte brightness)
    {
        lock (gate)
        {
            this.brightness = brightness;
            brightnessChanged = true;
            if (options.SoftwareDim && frame is not null)
                packet = BuildFrame(frame);
        }
        signal.Set();
    }

    /// <summary>Hands the frame to the sending thread; a frame that is still waiting is replaced.</summary>
    public void SendFrame(Bitmap bitmap)
    {
        CheckAlive();
        lock (gate)
        {
            packet = BuildFrame(bitmap);
            if (options.SoftwareDim)
            {
                frame?.Dispose();
                frame = new Bitmap(bitmap);
            }
        }
        signal.Set();
    }

    public void SendRegion(Bitmap bitmap, Rectangle region) => SendFrame(bitmap);

    /// <summary>Throws when the sending thread has stopped, e.g. because the display was unplugged.</summary>
    public void CheckAlive()
    {
        lock (gate)
            if (failure is not null)
                throw new IOException($"ES55: {failure.Message}", failure);
    }

    private byte[] BuildFrame(Bitmap bitmap)
    {
        Es55Info info = Info ?? throw new InvalidOperationException("Start fehlt.");
        double light = options.SoftwareDim ? brightness / 255.0 : 1;
        byte[] jpeg = WinUsbScaledSession.Compose(bitmap, info.Width, info.Height, invert, MaxJpegBytes, light);
        if (jpeg.Length > MaxJpegBytes)
            throw new InvalidDataException($"Bild ist mit {jpeg.Length / 1024} KB zu groß für das ES55.");
        return BuildImagePacket(jpeg, header);
    }

    private void SendLoop()
    {
        try
        {
            byte[]? current = null;
            long liveAt = 0, frameAt = 0;
            bool live = false;
            while (!stopping)
            {
                TimeSpan wait = current is null ? RepeatFrameAfter : RepeatFrameAfter - System.Diagnostics.Stopwatch.GetElapsedTime(frameAt);
                if (wait > TimeSpan.Zero)
                    signal.WaitOne(wait);
                if (stopping)
                    break;

                byte? newBrightness = null;
                lock (gate)
                {
                    current = packet;
                    if (brightnessChanged)
                        newBrightness = options.SoftwareDim ? (byte)255 : brightness;
                    brightnessChanged = false;
                }
                if (newBrightness is { } value)
                    link.Write(BuildCommand(BrightnessCommand, [(byte)(value * 100 / 255)]));
                if (current is null)
                    continue;

                TimeSpan sinceLast = System.Diagnostics.Stopwatch.GetElapsedTime(frameAt);
                if (live && sinceLast < MinFrameGap)
                    Thread.Sleep(MinFrameGap - sinceLast);
                if (!live || System.Diagnostics.Stopwatch.GetElapsedTime(liveAt) >= RepeatLiveAfter)
                {
                    link.Write(BuildCommand(LiveCommand, []));
                    liveAt = System.Diagnostics.Stopwatch.GetTimestamp();
                    live = true;
                }
                frameAt = System.Diagnostics.Stopwatch.GetTimestamp();
                link.Write(current);
                link.DiscardInput();   // answers are not needed, but must not pile up
            }
        }
        catch (Exception error) when (error is IOException or InvalidOperationException or TimeoutException
            or UnauthorizedAccessException or OperationCanceledException)
        {
            lock (gate)
                failure = error;
        }
    }

    private Es55Info ReadInfo()
    {
        link.DiscardInput();
        link.Write(BuildCommand(InfoCommand, []));
        var received = new List<byte>();
        var buffer = new byte[4096];
        long start = System.Diagnostics.Stopwatch.GetTimestamp();
        while (System.Diagnostics.Stopwatch.GetElapsedTime(start) < TimeSpan.FromSeconds(3))
        {
            int count = link.Read(buffer);
            received.AddRange(buffer.AsSpan(0, count));
            if (count > 0 && Es55Info.Find(received.ToArray()) is { } info)
                return info.IsSupported
                    ? info
                    : throw new IOException($"Display {info.Model} erwartet keine JPEG-Bilder und wird nicht unterstützt.");
        }
        throw new IOException("Keine Antwort auf die ES55-Abfrage. Richtiger Anschluss? Ocypus Display beendet?");
    }

    /// <summary>55 AA, length of the whole frame, command, data, byte sum; both numbers little endian.</summary>
    internal static byte[] BuildCommand(byte command, ReadOnlySpan<byte> data)
    {
        var result = new byte[data.Length + 7];
        result[0] = 0x55;
        result[1] = 0xAA;
        result[2] = (byte)result.Length;
        result[3] = (byte)(result.Length >> 8);
        result[4] = command;
        data.CopyTo(result.AsSpan(5));
        WriteSum(result);
        return result;
    }

    /// <summary>With header: JPEG length (4 bytes), JPEG, byte sum over both. Without: only the JPEG.</summary>
    internal static byte[] BuildImagePacket(byte[] jpeg, bool header)
    {
        if (!header)
            return jpeg;
        var result = new byte[jpeg.Length + 6];
        BitConverter.TryWriteBytes(result, jpeg.Length);
        jpeg.CopyTo(result, 4);
        WriteSum(result);
        return result;
    }

    private static void WriteSum(byte[] packet)
    {
        ushort sum = Sum(packet.AsSpan(0, packet.Length - 2));
        packet[^2] = (byte)sum;
        packet[^1] = (byte)(sum >> 8);
    }

    internal static ushort Sum(ReadOnlySpan<byte> data)
    {
        uint sum = 0;
        foreach (byte value in data)
            sum += value;
        return (ushort)sum;
    }

    /// <summary>Firmware above 2.8 wants the length header, unless the choice is fixed.</summary>
    internal static bool UsesHeader(string choice, string version) => choice.ToLowerInvariant() switch
    {
        "on" => true,
        "off" => false,
        _ => Regex.Match(version, @"\d+(\.\d+)?") is { Success: true } number
            && double.Parse(number.Value, CultureInfo.InvariantCulture) > 2.8
    };

    public void Dispose()
    {
        stopping = true;
        signal.Set();
        bool ended = sender?.Join(TimeSpan.FromSeconds(2)) ?? true;
        try
        {
            if (ended && Info is not null && failure is null)
                link.Write(ClearSequence);
        }
        catch (Exception error) when (error is IOException or InvalidOperationException or TimeoutException or UnauthorizedAccessException)
        {
            // Already unplugged.
        }
        link.Dispose();   // also ends a write that hangs
        lock (gate)
        {
            frame?.Dispose();
            frame = null;
        }
    }

    private sealed class SerialLink : IEs55Link
    {
        private const int ChunkSize = 20 * 1024;
        private readonly SerialPort port;

        internal SerialLink(string portName)
        {
            port = new SerialPort(portName, 2_000_000, Parity.None, 8, StopBits.One)
            {
                Handshake = Handshake.None,
                DtrEnable = true,   // the display stays silent without DTR and RTS
                RtsEnable = true,
                ReadTimeout = 100,
                WriteTimeout = 5000
            };
            try
            {
                port.Open();
            }
            catch
            {
                port.Dispose();
                throw;
            }
        }

        public void Write(ReadOnlySpan<byte> data)
        {
            byte[] bytes = data.ToArray();
            try
            {
                for (int offset = 0; offset < bytes.Length; offset += ChunkSize)
                    port.Write(bytes, offset, Math.Min(ChunkSize, bytes.Length - offset));
            }
            catch (TimeoutException error)
            {
                throw new IOException("Das Display nimmt keine Daten mehr an.", error);
            }
        }

        public int Read(byte[] buffer)
        {
            try { return port.Read(buffer, 0, buffer.Length); }
            catch (TimeoutException) { return 0; }
        }

        public void DiscardInput() => port.DiscardInBuffer();

        public void Dispose() => port.Dispose();
    }
}

/// <summary>The display's answer to the info command.</summary>
internal sealed record Es55Info(int Width, int Height, string Model, string Version)
{
    /// <summary>The small SPI models of the family take RGB565 pixels instead of JPEG.</summary>
    internal bool IsSupported =>
        !Model.Contains("2.99", StringComparison.OrdinalIgnoreCase)
        && !Model.Contains("QSPI", StringComparison.OrdinalIgnoreCase)
        && !Model.Contains("TXW813-ST7789-2.8inch", StringComparison.OrdinalIgnoreCase);

    /// <summary>Finds a complete info answer in the received bytes; null while there is none yet.</summary>
    internal static Es55Info? Find(ReadOnlySpan<byte> received)
    {
        for (int start = 0; start + 7 <= received.Length; start++)
        {
            if (received[start] != 0x55 || received[start + 1] != 0xAA)
                continue;
            int length = received[start + 2] | received[start + 3] << 8;
            if (length < 7 || start + length > received.Length)
                continue;
            ReadOnlySpan<byte> answer = received.Slice(start, length);
            if (answer[4] == Es55SerialSession.InfoCommand
                && Es55SerialSession.Sum(answer[..^2]) == (answer[^2] | answer[^1] << 8))
                return Parse(answer[5..^2]);
        }
        return null;
    }

    private static Es55Info Parse(ReadOnlySpan<byte> json)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(json.ToArray());
            JsonElement root = document.RootElement;
            JsonElement data = root.TryGetProperty("data", out JsonElement inner) ? inner : root;
            int width = Number(data, "width"), height = Number(data, "height");
            if (width is < 16 or > 4096 || height is < 16 or > 4096)
                throw new IOException($"Das Display meldet eine unbrauchbare Auflösung ({width}x{height}).");
            // Panels turned by 90 or 270 degrees report the size before the turn.
            if (Number(data, "angle") is 90 or 270)
                (width, height) = (height, width);
            return new Es55Info(width, height, Text(data, "model"), Text(data, "version"));
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException)
        {
            throw new IOException("Die Antwort des Displays ist nicht lesbar.", error);
        }
    }

    /// <summary>Numbers and texts, whichever way the firmware writes the value.</summary>
    private static string Text(JsonElement data, string name) =>
        data.TryGetProperty(name, out JsonElement value) ? value.ToString() : "";

    private static int Number(JsonElement data, string name) =>
        double.TryParse(Text(data, name), NumberStyles.Float, CultureInfo.InvariantCulture, out double number) ? (int)number : 0;
}
