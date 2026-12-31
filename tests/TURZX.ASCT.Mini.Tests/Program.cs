using System.Drawing;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using TURZX.StarCitizen.Bridge;
using TURZX.StarCitizen.Bridge.Telemetry;
using TURZX.StarCitizen.Localization;
using TURZX.StarCitizen.Mini;

namespace TURZX.ASCT.Mini.Tests;

/// <summary>Checks the INI parser, catalogs, fallback, language switching and a render pass of both dashboards.</summary>
internal static class Program
{
    private static int failures;

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Contains("--embedded-only"))
        {
            // Run this mode from a copy without a locales folder to verify the embedded catalogs.
            Localizer.Initialize("de");
            Equal("de", Localizer.Language, "embedded-only: German loaded without external files");
            Equal("Beenden", Localizer.T("tray.exit"), "embedded-only: German lookup");
            Localizer.SetLanguage("other");
            Equal("other", Localizer.Language, "embedded-only: other.ini template embedded");
            Console.WriteLine(failures == 0 ? "EMBEDDED-ONLY TESTS PASSED" : $"{failures} EMBEDDED-ONLY TEST(S) FAILED");
            return failures == 0 ? 0 : 1;
        }

        string locales = Path.Combine(AppContext.BaseDirectory, "locales");
        string enPath = Path.Combine(locales, "en.ini");
        // The runner may reuse its output folder: remove test-only additions from an earlier run before checks.
        if (File.Exists(enPath))
        {
            IEnumerable<string> shippedLines = File.ReadAllLines(enPath, Encoding.UTF8)
                .Where(line => line != "# test-only keys" && !line.TrimStart().StartsWith("test.", StringComparison.Ordinal));
            File.WriteAllLines(enPath, shippedLines, new UTF8Encoding(false));
        }
        TestParser();
        var catalogs = TestCatalogs(locales);
        TestSettings();

        // A temporary test language and two English-only test keys exercise discovery, partial catalogs,
        // active-language → English fallback and a malformed format template without changing shipped files.
        string zzPath = Path.Combine(locales, "zz.ini");
        File.WriteAllText(zzPath, "locale.name=Testish\n\ntest.only=Only testish\ntest.malformed=Broken {0\n", new UTF8Encoding(false));
        File.AppendAllText(enPath,
            "\n# test-only keys\ntest.fallback=English fallback works\ntest.malformed=Good {0}\n", new UTF8Encoding(false));

        TestEngine();
        TestRendering();

        Console.WriteLine(failures == 0 ? "ALL TESTS PASSED" : $"{failures} TEST(S) FAILED");
        return failures == 0 ? 0 : 1;
    }

    private static void TestSettings()
    {
        string buildDefault = LanguageDefault.Code;
        Check(buildDefault == "en" || buildDefault == "de", $"settings: build default language is en or de ({buildDefault})");
        Equal(LanguageDefault.Code, new MiniSettings().Language, "settings: fresh settings use the build default language");
        var settings = new MiniSettings { Language = "other" };
        string json = JsonSerializer.Serialize(settings);
        Check(json.Contains("\"Language\":\"other\""), "settings: choice is stored in settings JSON");
        Equal("other", JsonSerializer.Deserialize<MiniSettings>(json)?.Language, "settings: choice round-trips");
        Equal("de", MiniSettings.FromJson("{\"Target\":\"http://127.0.0.1:2942\"}")?.Language, "settings: settings from before the language choice keep German");
        Equal("en", MiniSettings.FromJson("{\"Language\":\"en\"}")?.Language, "settings: a chosen language is kept");
        Equal("other", MiniSettings.FromJson(json)?.Language, "settings: FromJson keeps the stored choice");
    }

    private static void TestParser()
    {
        var parsed = Localizer.Parse("\uFEFF# comment\r\n; another\r\n  app.key = Hello = world  \r\n" +
                                     "multiline=one\\ntwo\\\\three\\tfour\r\nnot-a-pair\r\n=bad\r\n");
        Equal(2, parsed.Count, "parser: comments/malformed lines ignored");
        Equal("Hello = world", parsed.GetValueOrDefault("app.key"), "parser: split only at the first = and trim");
        Equal("one\ntwo\\three\tfour", parsed.GetValueOrDefault("multiline"), "parser: \\n, \\\\ and \\t escapes");
        Equal("C:\\Program Files\\StarCitizen", Localizer.Parse("path=C:\\Program Files\\StarCitizen").GetValueOrDefault("path"),
            "parser: unknown escapes and path backslashes stay literal");
    }

    private static Dictionary<string, Dictionary<string, string>> TestCatalogs(string locales)
    {
        var catalogs = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        foreach (string code in new[] { "en", "de", "other" })
        {
            string path = Path.Combine(locales, code + ".ini");
            Check(File.Exists(path), $"catalog exists: {code}.ini next to the test executable");
            if (File.Exists(path)) catalogs[code] = Localizer.Parse(File.ReadAllText(path, Encoding.UTF8));
        }
        Check(catalogs.Count == 3, "catalogs: en, de and other loaded");
        Check(!File.Exists(Path.Combine(locales, "ru.ini")), "catalogs: only en, de and the other.ini template are shipped");
        if (catalogs.Count != 3) return catalogs;
        string[] resources = typeof(Localizer).Assembly.GetManifestResourceNames();
        foreach (string code in new[] { "en", "de", "other" })
            Check(resources.Contains("locales/" + code + ".ini"), $"catalog: {code}.ini is embedded as fallback");

        Check(catalogs["en"].Count > 200, $"catalogs: substantial key set ({catalogs["en"].Count} keys)");
        foreach (string code in new[] { "de", "other" })
        {
            Equal(string.Join("|", catalogs["en"].Keys.Order()), string.Join("|", catalogs[code].Keys.Order()), $"catalog parity: {code} has exactly the English keys");
            Check(catalogs[code].Values.All(v => v.Length > 0), $"catalog: no empty {code} values");
            bool placeholders = catalogs["en"].All(pair =>
                Placeholders(pair.Value).SetEquals(Placeholders(catalogs[code].GetValueOrDefault(pair.Key) ?? "")));
            Check(placeholders, $"catalog: placeholder parity for {code}");
        }
        Check(catalogs["other"].Where(p => p.Key != "locale.name").All(p => catalogs["en"].GetValueOrDefault(p.Key) == p.Value),
            "catalog: other.ini template starts as the English text");
        Check(catalogs["de"].GetValueOrDefault("tray.exit") == "Beenden", "catalog: original German string kept");
        Check(catalogs["en"].GetValueOrDefault("tray.exit") == "Exit", "catalog: English translation present");
        return catalogs;
    }

    private static HashSet<string> Placeholders(string value) =>
        Regex.Matches(value, @"\{(\d+)(?:[^}]*)\}").Select(m => m.Groups[1].Value).ToHashSet();

    private static void TestEngine()
    {
        CultureInfo original = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo("ru-RU");
            Localizer.Initialize("auto");
            Equal("en", Localizer.Language, "auto: ru-RU without ru.ini selects English");
            Equal("Display 1: off", Localizer.F("display.menu.off", 1), "en formatted lookup");

            CultureInfo.CurrentUICulture = new CultureInfo("de-AT");
            Localizer.Initialize("auto");
            Equal("de", Localizer.Language, "auto: de-AT selects German");

            CultureInfo.CurrentUICulture = new CultureInfo("fr-FR");
            Localizer.Initialize("auto");
            Equal("en", Localizer.Language, "auto: unsupported system language selects English");
            Equal("Exit", Localizer.T("tray.exit"), "en lookup");
        }
        finally
        {
            CultureInfo.CurrentUICulture = original;
        }

        Equal("auto", Localizer.NormalizePreference("xx"), "unsupported saved choice falls back to auto");
        Check(Localizer.AvailableLanguages.Contains("zz"), "external catalog: new language discovered without code changes");
        Equal("Testish", Localizer.DisplayName("zz"), "external catalog: native display name");
        Check(Localizer.SetLanguage("de"), "SetLanguage: effective language changed");
        Equal("de", Localizer.Language, "SetLanguage: runtime switch without restart");
        Equal("Beenden", Localizer.T("tray.exit"), "runtime switch: German active immediately");
        Localizer.SetLanguage("en");
        Equal("Exit", Localizer.T("tray.exit"), "runtime switch: English active immediately");

        Localizer.SetLanguage("zz");
        Equal("zz", Localizer.Language, "explicit external language selected");
        Equal("Only testish", Localizer.T("test.only"), "external catalog: own key");
        Equal("English fallback works", Localizer.T("test.fallback"), "fallback: missing key uses English");
        Equal("English fallback works", Localizer.T("test.fallback", "other fallback"), "fallback: English wins over caller fallback");
        Equal("Good 42", Localizer.F("test.malformed", 42), "fallback: malformed active template uses English template");
        Equal("raw fallback", Localizer.T("missing.key", "raw fallback"), "missing key: caller fallback");
        Equal("missing.key", Localizer.T("missing.key"), "missing key: returns key instead of throwing");
        Equal("missing.key", Localizer.F("missing.key", 42), "missing formatted key: returns key instead of throwing");
        Equal("Raw value", Localizer.T("no.such.key", "Raw value"), "missing key: unknown telemetry label keeps raw value");
    }

    private static void TestRendering()
    {
        Localizer.SetLanguage("de");
        Equal(" (+1 Ersatz)", " " + Localizer.F("passphrase.status.alternatives", 1), "catalog: trimmed value, space added by the code");
        var values = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
        {
            ["state"] = "ship", ["ship"] = "Gladius", ["maker"] = "AEGIS", ["mode"] = "SCM",
            ["speed"] = 185.0, ["radar_alt"] = 1250.0, ["heading"] = 90.0, ["g"] = 1.0, ["g_max"] = 4.0,
            ["h2"] = 0.82, ["qt"] = 0.71, ["shield"] = 0.56, ["hull"] = 0.93,
            ["gear"] = "DOWN", ["lights"] = true, ["coupled"] = true, ["cruise"] = false, ["decoys"] = 5, ["noise"] = 2,
            ["doors"] = "CLOSED", ["locked"] = false, ["limiter"] = true, ["gcomp"] = false, ["transform"] = "UP",
            ["nightvision"] = false, ["gimbals"] = false, ["staggered"] = false,
            ["uec"] = 123456L, ["loco"] = "SEAT", ["role"] = "PILOT", ["ext_temp"] = 21.0, ["heart"] = 72.0, ["air"] = true,
            ["health"] = 0.8, ["o2"] = 0.91, ["food"] = 0.65, ["water"] = 0.57, ["event"] = "ENTER SEAT",
            ["qt_state"] = "TRAVEL", ["qt_dest"] = "Orison", ["qt_dist"] = 125000.0, ["qt_eta"] = 95.0,
            ["qt_progress"] = 0.35, ["qt_spool"] = 0.8, ["qt_calib"] = 1.0, ["alt"] = 1250.0, ["vsi"] = 12.0, ["density"] = 1.0,
            ["location"] = "Orison", ["location_path"] = "Stanton › Crusader › Orison", ["jurisdiction"] = "UEE", ["armistice"] = true,
            ["crimestat"] = 0L, ["landed"] = false, ["fps"] = 60.0, ["frame_ms"] = 16.7, ["cpu_ms"] = 12.0, ["render_ms"] = 8.0,
            ["gpu_ms"] = 14.0, ["vram_used"] = 4096L, ["vram_budget"] = 8192L, ["ping"] = 45.0, ["loss"] = 0.1, ["net_in"] = 120000L,
            ["net_out"] = 60000L, ["server_fps"] = 30.0, ["server_hitches"] = 0L, ["shard"] = "00000001", ["game_mode"] = "PU",
            ["mission"] = "Delivery", ["mission_giver"] = "Covalex", ["mission_goal"] = "Deliver the package", ["mission_done"] = 1L,
            ["mission_total"] = 2L, ["mission_left"] = 300.0,
        };

        string outDir = Path.Combine(AppContext.BaseDirectory, "render-check");
        Directory.CreateDirectory(outDir);
        using var dashboard = new Dashboard(null);
        using (Bitmap portrait = dashboard.Render(values, landscape: false))
        {
            Equal(new Size(320, 480), portrait.Size, "render: German 320x480 dashboard");
            portrait.Save(Path.Combine(outDir, "dashboard-de-portrait.png"));
        }
        using (Bitmap wide = dashboard.Render(values, landscape: true))
        {
            Equal(new Size(480, 320), wide.Size, "render: German 480x320 dashboard");
            wide.Save(Path.Combine(outDir, "dashboard-de-wide.png"));
        }

        using var flex = new FlexDashboard(null);
        foreach (FlexDashboard.Part part in Enum.GetValues<FlexDashboard.Part>())
        {
            using Bitmap picture = flex.Render(values, part, 960, 320);
            Equal(new Size(960, 320), picture.Size, $"render: German flexible page {part}");
            picture.Save(Path.Combine(outDir, $"flex-de-{part}.png"));
        }
        using (Bitmap upright = flex.Render(values, FlexDashboard.Part.All, 480, 960))
        {
            Equal(new Size(480, 960), upright.Size, "render: German view All upright (ES55)");
            upright.Save(Path.Combine(outDir, "flex-de-All-upright.png"));
        }
        ContractDetailsAreKept();
        QuantumDestinationIsKept();
    }

    /// <summary>A frame without the destination while travelling keeps the last one; distance and time still show.</summary>
    private static void QuantumDestinationIsKept()
    {
        static TelemetryStreamResponse Frame(QuantumTravelState state, string? dest, double? dist) => new()
        {
            Vehicle = new()
            {
                State = new()
                {
                    QuantumTravel = new()
                    {
                        State = state,
                        Destination = dest is null ? null : new() { DisplayName = dest },
                        RemainingDistanceM = dist ?? 0,
                    },
                },
            },
        };
        static string? Dest(TelemetryStreamResponse f) =>
            TelemetryValues.From(f, "ship", null).TryGetValue("qt_dest", out object? o) ? (string)o : null;

        Equal("Orison", Dest(Frame(QuantumTravelState.Aligning, "Orison", null)), "quantum: destination while aligning");
        Equal("Orison", Dest(Frame(QuantumTravelState.Traveling, null, 125000)), "quantum: destination kept while travelling");
        Equal(null, Dest(Frame(QuantumTravelState.Idle, null, null)), "quantum: no destination when idle");
        Equal(null, Dest(Frame(QuantumTravelState.Traveling, null, 5000)), "quantum: no old destination after idle");
    }

    /// <summary>The game sends the contract details in one frame per revision; the screen looks only once a second.</summary>
    private static void ContractDetailsAreKept()
    {
        var live = new LiveState();
        live.Connected(true);
        static TelemetryStreamResponse Frame(uint revision, string? title) => new()
        {
            Actor = new()
            {
                State = new() { TrackedContract = new() { Revision = revision, Details = title is null ? null : new() { Title = title } } },
            },
        };
        string? Mission()
        {
            (TelemetryStreamResponse? frame, string state, _) = live.Snapshot();
            return TelemetryValues.From(frame, state, null).TryGetValue("mission", out object? o) ? (string)o : null;
        }

        live.Update(Frame(3, "First"));
        for (int i = 0; i < 20; i++) live.Update(Frame(3, null));
        Equal("First", Mission(), "contract: details kept although the screen missed their frame");
        live.Update(Frame(4, null));
        Equal(null, Mission(), "contract: no old details for a new revision");
        live.Update(Frame(4, "Second"));
        live.Update(Frame(4, null));
        Equal("Second", Mission(), "contract: details of the new revision");
        live.Update(new TelemetryStreamResponse { Actor = new() { State = new() } });
        Equal(null, Mission(), "contract: nothing tracked");
    }

    private static void Check(bool condition, string name)
    {
        Console.WriteLine((condition ? "PASS " : "FAIL ") + name);
        if (!condition) failures++;
    }

    private static void Equal<T>(T expected, T actual, string name)
    {
        bool ok = EqualityComparer<T>.Default.Equals(expected, actual);
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name + (ok ? "" : $" (expected: {expected}; actual: {actual})"));
        if (!ok) failures++;
    }
}
