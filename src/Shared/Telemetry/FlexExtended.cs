using System.Drawing;
using System.Globalization;
using TURZX.StarCitizen.Localization;

namespace TURZX.StarCitizen.Bridge;

/// <summary>
/// Everything on one screen, for displays from 5" (Turzx 5.2" 1280 x 720, upright or lying):
/// ship, player, and below them place, quantum travel, mission and performance (SC 5.0 data).
/// </summary>
internal sealed partial class FlexDashboard
{
    private void DrawAll(Graphics g, RectangleF box, IReadOnlyDictionary<string, object> v,
        IReadOnlyDictionary<string, object>? ship, bool dimmed, bool blinkOn)
    {
        if (box.Width >= box.Height * 1.15f)
        {
            // Lying (5.2" 1280 x 720): the details column a bit wider, so place and quantum captions fit.
            float a = MathF.Round(box.Width * 0.42f), b = MathF.Round(box.Width * 0.65f);
            DrawShip(g, new RectangleF(0, 0, a, box.Height), ship, dimmed, blinkOn);
            DrawPlayer(g, new RectangleF(a + 1, 0, b - a - 1, box.Height), v);
            DrawDetails(g, new RectangleF(b + 1, 0, box.Width - b - 1, box.Height), v, ship, dimmed);
            VLine(g, a, 0, box.Height);
            VLine(g, b, 0, box.Height);
        }
        else
        {
            // Upright (ES55 480 x 960): most room for the ship and its shields, the details at the bottom kept small.
            float a = MathF.Round(box.Height * 0.52f), b = MathF.Round(box.Height * 0.753f);
            DrawShip(g, new RectangleF(0, 0, box.Width, a), ship, dimmed, blinkOn, stacked: true);
            DrawPlayerWide(g, new RectangleF(0, a + 1, box.Width, b - a - 1), v);
            DrawDetails(g, new RectangleF(0, b + 1, box.Width, box.Height - b - 1), v, ship, dimmed);
            HLine(g, a, 0, box.Width);
            HLine(g, b, 0, box.Width);
        }
    }

    /// <summary>
    /// The player in a wide, low box: bars left, pulse with the temperature below it, breathable air right. The line
    /// under the bars shows the balance, or for a few seconds the last event, so nothing moves when one comes.
    /// </summary>
    private void DrawPlayerWide(Graphics g, RectangleF box, IReadOnlyDictionary<string, object> v)
    {
        string who = Dashboard.Who(v);
        PageHeader(g, box, who.Length > 0 ? who : Localizer.T("dash.pilot"), null, Dim);
        RectangleF body = Body(box);

        float left = MathF.Round(body.Width * 0.56f), cell = (body.Width - left - 2 * Pad) / 2;
        Block bars = Bars([(Localizer.T("dash.health"), "hp"), ("O2", "o2"), (Localizer.T("dash.food"), "food"), (Localizer.T("dash.water"), "water")],
            v, false, twoFrom: 0);
        string? ev = Str(v, "event");
        var line = new Block(
            (g, w) => 30,
            (g, r) =>
            {
                if (ev is not null)
                {
                    Color c = ev is "DEAD" or "DOWNED" ? Bad : Warn;
                    using (var pen = new Pen(c, 2f)) g.DrawRectangle(pen, r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2);
                    DrawShrunk(g, Dashboard.LabelValue("event", ev), value, c, r.X + 4, r.Y + 6, r.Width - 8, centre: true);
                }
                else if (v.TryGetValue("uec", out object? o) && o is long credits)
                {
                    DrawText(g, "aUEC", small, Dim, r.X, r.Y + 9);
                    DrawRight(g, credits.ToString("N0", CultureInfo.CurrentCulture), value, Warn, r.Right, r.Y + 7);
                }
            });
        Column(g, new RectangleF(body.X, body.Y, left, body.Height), [bars, line]);

        string temp = Dbl(v, "ext_temp") is { } d ? d.ToString("0", CultureInfo.CurrentCulture) + "°" : "-";
        bool? air = Bool(v, "air");
        Block Cell(string caption, string text, Color color) => new((g, w) => 48, (g, r) => Big(g, r.X, r.Y, r.Width, caption, text, color), MinWidth: cell);
        float x = body.X + left + Pad;
        Column(g, new RectangleF(x, body.Y, cell, body.Height),
            [Cell(Localizer.T("dash.pulse"), Num(v, "heart", "0"), Text), Cell(Localizer.T("dash.temp"), temp, Text)]);
        // Same place and size as the pulse beside it.
        Big(g, x + cell + Pad, body.Y, cell, Localizer.T("dash.air"),
            air is null ? "-" : air.Value ? Localizer.T("dash.ok") : Localizer.T("dash.none"), air == false ? Bad : Good);
    }

    /// <summary>Header = where you are; below it only what the game sends at the moment.</summary>
    private void DrawDetails(Graphics g, RectangleF box, IReadOnlyDictionary<string, object> v,
        IReadOnlyDictionary<string, object>? ship, bool dimmed)
    {
        // Quantum data only from the ship you sit in.
        IReadOnlyDictionary<string, object> q = !dimmed && ship is not null ? ship : new Dictionary<string, object>();
        double? crime = Dbl(v, "crimestat");
        (string? badge, Color badgeColor) =
            crime > 0 ? (Localizer.F("nav.crimestat", crime.Value.ToString("0", CultureInfo.CurrentCulture)), Bad)
            : Bool(v, "armistice") == true ? (Localizer.T("nav.armistice"), Good)
            : ((string?)null, Dim);
        PageHeader(g, box, (Str(v, "location") ?? Localizer.T("all.unknown_location")).ToUpperInvariant(), badge, badgeColor);

        double? eta = Dbl(q, "qt_eta"), dist = Dbl(q, "qt_dist");
        // Distance and time whenever the game sends them, also when the destination is not named.
        string distEta = dist is null && eta is null ? "-" : $"{Far(dist)} · {Duration(eta)}";
        var blocks = new List<Block>
        {
            Line2(Localizer.T("nav.quantum_target"), Str(q, "qt_dest")?.ToUpperInvariant() ?? Localizer.T("nav.no_target"), Str(q, "qt_dest") is null ? Dim : Accent,
                Localizer.T("all.distance_eta"), distEta, Text),
        };

        if (Str(v, "mission") is { } mission)
        {
            string progress = Dbl(v, "mission_total") is { } total && total > 0 ? $"{Dbl(v, "mission_done") ?? 0:0}/{total:0}" : "";
            string left = Dbl(v, "mission_left") is { } seconds ? Duration(seconds) : "";
            string state = string.Join(" · ", new[] { progress, left }.Where(s => s.Length > 0));
            blocks.Add(new Block(
                (g, w) => 46,
                (g, r) =>
                {
                    DrawText(g, Localizer.T("page.mission.title"), small, Dim, r.X, r.Y);
                    DrawRight(g, state, chip, Warn, r.Right, r.Y);
                    DrawText(g, Fit(g, mission, chip, r.Width), chip, Text, r.X, r.Y + 14);
                    DrawText(g, Fit(g, Str(v, "mission_goal") ?? "", small, r.Width), small, Dim, r.X, r.Y + 30);
                }));
        }
        else
            blocks.Add(Line2(Localizer.T("page.mission.title"), Localizer.T("all.no_mission"), Dim, "", "", Dim));

        var net = new List<(string, Color)>();
        if (Dbl(v, "fps") is { } fps) net.Add(($"FPS {fps:0}", fps < 30 ? Bad : fps < 45 ? Warn : Dim));
        if (Dbl(v, "server_fps") is { } server) net.Add(($"SERVER {server:0}", server < 10 ? Bad : server < 20 ? Warn : Dim));
        if (Dbl(v, "ping") is { } ping) net.Add(($"PING {ping:0}", ping > 150 ? Bad : ping > 80 ? Warn : Dim));
        if (Frac(v, "vram") is { } vram) net.Add(($"VRAM {Percent(vram)}", vram > 0.95 ? Bad : Dim));
        if (net.Count > 0) blocks.Add(ChipRow(net));

        Column(g, Body(box), blocks);
    }

    /// <summary>Two captioned texts in one line, the right one aligned to the right edge.</summary>
    private Block Line2(string caption, string text, Color color, string caption2, string text2, Color color2) => new(
        (g, w) => 34,
        (g, r) =>
        {
            float rightW = text2.Length > 0 ? Math.Min(g.MeasureString(text2, value).Width, r.Width * 0.6f) : 0;
            DrawText(g, caption, small, Dim, r.X, r.Y);
            DrawShrunk(g, text, value, color, r.X, r.Y + 13, r.Width - rightW - (rightW > 0 ? 8 : 0), centre: false);
            if (rightW == 0) return;
            // Narrow column (ES55 lying, 960 x 480): the right caption gets smaller instead of running into the left one.
            float room = r.Width - g.MeasureString(caption, small).Width - 8;
            if (g.MeasureString(caption2, small).Width <= room)
                DrawRight(g, caption2, small, Dim, r.Right, r.Y);
            else
                DrawShrunk(g, caption2, small, Dim, r.Right - room, r.Y, room, centre: false);
            DrawShrunk(g, text2, value, color2, r.Right - rightW, r.Y + 13, rightW, centre: false);
        }, MinWidth: text2.Length > 0 ? 280 : 160);
}
