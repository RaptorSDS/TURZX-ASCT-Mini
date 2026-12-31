using System.Drawing;
using System.Globalization;
using TURZX.StarCitizen.Localization;

namespace TURZX.StarCitizen.Bridge;

/// <summary>
/// Minimal views with only a few values, large (branch multipage, every display incl. 3.5"):
/// ship (picture with shield ring, shields, hull), player (health, oxygen, food, water), quantum travel only.
/// </summary>
internal sealed partial class FlexDashboard
{
    // ---------------------------------------------------------------- ship minimal

    private void DrawShipMin(Graphics g, RectangleF box, IReadOnlyDictionary<string, object>? v, bool dimmed)
    {
        if (v is null)
        {
            PageHeader(g, box, Localizer.T("dash.no_ship"), null, Dim);
            DrawCentered(g, Localizer.T("dash.on_foot"), label, Dim, box.X + box.Width / 2, box.Y + box.Height / 2);
            return;
        }
        string name = Dashboard.ShipName(Str(v, "ship") ?? Str(v, "ship_class") ?? Localizer.T("dash.ship_fallback")).ToUpperInvariant();
        PageHeader(g, box, name, null, Dim, dimmed);
        RectangleF body = Body(box);
        Block bars = BigBars([(Localizer.T("dash.shield"), "shield"), (Localizer.T("dash.hull"), "hull")], v, dimmed);
        if (body.Width / Math.Max(1, body.Height) >= 1.05f)
        {
            // Lying: ring left, the two values right.
            float c1 = Math.Min(body.Height, body.Width * 0.55f);
            DrawRing(g, new RectangleF(body.X, body.Y, c1, body.Height), v, dimmed);
            Column(g, new RectangleF(body.X + c1 + Gap, body.Y, body.Width - c1 - Gap, body.Height), [bars]);
        }
        else
        {
            float barsH = Math.Min(body.Height * 0.32f, 150);
            DrawRing(g, new RectangleF(body.X, body.Y, body.Width, body.Height - barsH - Gap), v, dimmed);
            Column(g, new RectangleF(body.X, body.Bottom - barsH, body.Width, barsH), [bars]);
        }
    }

    /// <summary>Shield ring (animated by its own values) with the ship picture inside, as large as the box allows.</summary>
    private void DrawRing(Graphics g, RectangleF r, IReadOnlyDictionary<string, object> v, bool dimmed)
    {
        float d = Math.Min(r.Width, r.Height) - 4;
        if (d < 20) return;
        var circle = new RectangleF(r.X + (r.Width - d) / 2, r.Y + (r.Height - d) / 2, d, d);
        ShieldRing.Draw(g, circle, v, dimmed);
        RectangleF inner = RectangleF.Inflate(circle, -d * 0.17f, -d * 0.17f);
        ships.Draw(g, Rectangle.Round(inner), v, dimmed ? Dim : Accent, dimmed);
        if (dimmed) DrawCentered(g, Localizer.T("dash.not_on_board"), small, Dim, circle.X + d / 2, circle.Bottom - 14);
    }

    // ---------------------------------------------------------------- player minimal

    private void DrawPlayerMin(Graphics g, RectangleF box, IReadOnlyDictionary<string, object> v)
    {
        string who = Dashboard.Who(v);
        bool? air = Bool(v, "air");
        PageHeader(g, box, who.Length > 0 ? who : Localizer.T("dash.pilot"),
            air == false ? Localizer.T("dash.air") + " " + Localizer.T("dash.none") : null, Bad);
        Column(g, Body(box), [BigBars([(Localizer.T("dash.health"), "hp"), ("O2", "o2"), (Localizer.T("dash.food"), "food"),
            (Localizer.T("dash.water"), "water")], v, false)]);
    }

    /// <summary>Bars with a large caption and value; two columns when the box is wide and low.</summary>
    private Block BigBars((string Caption, string Key)[] list, IReadOnlyDictionary<string, object> v, bool dimmed) => new(
        (g, w) => (w >= 420 ? (list.Length + 1) / 2 : list.Length) * 62 - 12,
        (g, r) =>
        {
            int cols = r.Width >= 420 ? 2 : 1;
            float cw = (r.Width - (cols - 1) * 16) / cols;
            for (int i = 0; i < list.Length; i++)
            {
                float x = r.X + i % cols * (cw + 16), y = r.Y + i / cols * 62;
                double? f = Frac(v, list[i].Key);
                DrawText(g, list[i].Caption, label, Dim, x, y + 8);
                DrawRight(g, Percent(f), big, dimmed ? Dim : f is { } c ? LevelColor(c) : Text, x + cw, y);
                Fill(g, Track, x, y + 34, cw, 16);
                if (f is { } frac)
                    Fill(g, dimmed ? Dim : LevelColor(frac), x, y + 34, MathF.Round(cw * (float)Math.Clamp(frac, 0, 1)), 16);
                using var pen = new Pen(Frame);
                g.DrawRectangle(pen, x, y + 34, cw, 16);
            }
        });

    // ---------------------------------------------------------------- quantum only

    private void DrawQuantum(Graphics g, RectangleF box, IReadOnlyDictionary<string, object>? ship, bool dimmed)
    {
        IReadOnlyDictionary<string, object> q = !dimmed && ship is not null ? ship : new Dictionary<string, object>();
        string? qtState = Str(q, "qt_state");
        (string? badge, Color badgeColor) = qtState switch
        {
            "TRAVEL" => (Localizer.T("qt.badge.travel"), Accent),
            "ALIGN" => (Localizer.T("qt.badge.align"), Warn),
            "IDLE" => (Localizer.T("qt.badge.ready"), Good),
            "COOLDOWN" => (Localizer.T("qt.badge.cooldown"), Warn),
            "OFF" => (Localizer.T("qt.badge.off"), Dim),
            _ => (null, Dim),
        };
        PageHeader(g, box, "QUANTUM", badge, badgeColor);
        string? dest = Str(q, "qt_dest");
        Block destination = TextBlock(Localizer.T("nav.quantum_target"), dest?.ToUpperInvariant(), big, Accent, 2,
            ship is null ? Localizer.T("nav.no_ship") : dimmed ? Localizer.T("nav.not_on_board") : Localizer.T("nav.no_target"));
        double? eta = Dbl(q, "qt_eta");
        string arrive = eta is { } e ? DateTime.Now.AddSeconds(e).ToString("HH:mm", CultureInfo.CurrentCulture) : "-";
        Block numbers = BigRow((Localizer.T("nav.distance"), Far(Dbl(q, "qt_dist")), Text), (Localizer.T("dash.time_left"), Duration(eta), Text));
        Block arrival = BigRow((Localizer.T("nav.arrival"), arrive, Accent));
        (string, string)[] barList = qtState == "TRAVEL"
            ? [(Localizer.T("nav.flight"), "qt_progress"), (Localizer.T("nav.qt_tank"), "qt")]
            : [(Localizer.T("nav.spool"), "qt_spool"), (Localizer.T("nav.calibration"), "qt_calib"), (Localizer.T("nav.qt_tank"), "qt")];
        TwoColumns(g, Body(box), [destination, numbers], [arrival, Bars(barList, q, false, twoFrom: 9999)]);
    }
}
