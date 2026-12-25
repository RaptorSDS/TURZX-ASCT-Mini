# Localization

The ASCT Mini user interface and dashboards are available in **English** and **German**. These two are maintained
by the author. Other languages are **not shipped**, because the author cannot check them: every user can add
an own translation with the template [`locales/other.ini`](../locales/other.ini) (see below).

The build on branch `main` starts in English, the build on branch `deutsch` starts in German
(`src/Shared/Localization/LanguageDefault.cs`); both contain the same files and can switch in the tray menu.
This default is only for fresh installs: a `settings.json` from before the language choice (no `Language` field)
was made by the German-only versions and keeps German (`MiniSettings.FromJson`), so an update never changes the screen.
The localization layer is a small, dependency-free `key=value` reader modeled on Star Citizen's own
`Data\Localization\<lang>\global.ini` files, so translations stay easy to edit without rebuilding or using a
spreadsheet.

## Files and loading

| File | Purpose |
| --- | --- |
| [`locales/en.ini`](../locales/en.ini) | English catalog; also the final fallback |
| [`locales/de.ini`](../locales/de.ini) | German catalog (the original program strings) |
| [`locales/other.ini`](../locales/other.ini) | template for an own language (starts as the English text) |
| [`locales/README.md`](../locales/README.md) | Short translator guide |
| [`src/Shared/Localization/Localizer.cs`](../src/Shared/Localization/Localizer.cs) | Parser, catalog loader, fallback and language selection |

Each of the three files currently contains the same **254 keys** (ES55 alpha branch: 18 more for the ES55 menu, errors and the view "all"). The project embeds the catalog files as resources
**and** copies them to `locales\` next to the executable for both `dotnet build` and `dotnet publish`
(including the standalone single-file publish, where the files stay outside the EXE).

At startup the loader:

1. reads the embedded defaults;
2. overlays editable `locales\*.ini` files found next to the EXE, one language per file name
   (`fr.ini` → `fr`); an edited key wins over the embedded copy;
3. reads the saved language choice and resolves `auto` from `CultureInfo.CurrentUICulture`.

If the external folder, a file or a line is missing, the embedded defaults and English fallback keep the UI
working. Edits to an external `.ini` are picked up at the next program start. A rebuild is not needed for a
translation change.

## File format

- Encoding: UTF-8, with or without BOM. Save as UTF-8 so Cyrillic and umlauts display correctly.
- One entry per line: `key=value`. Only the first `=` separates key from value, so values may contain `=`,
  quotes, `#`, file paths and user.cfg examples.
- Leading and trailing whitespace around the key and value is trimmed.
- Blank lines and full-line comments starting with `#` or `;` are ignored. Inline comments are not supported
  (a `#` inside a value is literal). There are no INI sections: `[section]` lines are ignored.
- Escapes inside values: `\n` (line break), `\r`, `\t`, `\\`. Other backslashes are kept as written, so
  Windows paths such as `…\StarCitizen\LIVE` can be entered normally. A literal `\n` is written as `\\n`.
- Keys are case-sensitive. A repeated key uses its last value.
- Invalid lines are ignored instead of throwing. Missing keys return the English text, then a caller-provided
  fallback, then the key itself. An invalid `{0}` template falls back to the English template.
- Keep indexed placeholders such as `{0}` and `{1}` identical across languages. The order in the text can
  differ, but an index must not be dropped, added or renamed.
- Keep the same key set as `en.ini`. Use `locale.name` for the language's native name in the menu
  (`English`, `Deutsch`, `Français` …). Keys under `value.*` localize telemetry labels; an unknown value keeps
  the raw game text.

Example:

```ini
# ---- Tray ----
tray.exit=Beenden
display.menu.off=Display {0}: aus
passphrase.info=Normalerweise nicht nötig: die Passphrase wird selbst aus dem Spielprofil gelesen.\nJetzt: {0}
```

## Your own language

No C# change and no rebuild are needed:

1. Open `locales\other.ini` next to `TURZX.ASCT.Mini.exe` (it starts as the English text).
2. Set `locale.name` to the native name of your language (for example `locale.name=Français`), translate the
   values and leave keys and placeholders untouched. Save as UTF-8.
3. Restart ASCT Mini and choose the language in the tray menu under **Language / Sprache**.

For more than one own language, copy `other.ini` to `locales\<code>.ini` (lowercase two-letter ISO 639-1 code,
for example `fr.ini`); `Auto` then also picks it on a Windows in that language.

Only English and German are maintained in this repository. **Pull requests with further languages are not
merged**, because the author cannot check them; please share your own file with others yourself. Corrections
to `en.ini` and `de.ini` are welcome.

`auto` matches the system UI language's two-letter code against the available catalogs. An own `fr.ini` is
therefore also selected automatically on `fr-FR` systems. Unknown saved codes fall back to `auto`, which
resolves to English when no matching catalog exists. `other.ini` is never picked by `auto`; select it from the
menu.

Please do not rename the project, change protocol/trade names, or alter the license or its Required Notice in
a translation.

## Choosing a language

Open the tray icon menu and choose **Language / Sprache** → **Auto**, **English**, **Deutsch** or your own
language from `other.ini`. The choice is stored as `"Language"` in `%APPDATA%\TURZX.SC.Mini\settings.json`:

```json
{
  "Language": "de"
}
```

Without the field (fresh install, older settings file) the build default is used: `en` on `main`, `de` on
`deutsch`. A missing or unknown code is
treated as `auto`. The change applies immediately without restarting:

- the tray menu and tooltip use the new language the next time they are shown/refreshed;
- new dialogs, message boxes and display status labels use the new language;
- the dashboards redraw every second and switch on the next frame;
- the preview window title is updated if it is open.

## What is translated, and what stays as-is

The keys cover the tray menu and tooltip, display status/error prefixes, telemetry and
passphrase dialogs, dashboard labels/chips/statuses and display-side telemetry value labels, plus all 3.5-inch,
flexible-layout and SC 5.0 page captions.

The following are intentionally left as technical identifiers or game data rather than UI prose:

- product, vendor and trade names: `TURZX ASCT Mini`, `Star Citizen`, `SC`, `RSI Launcher`, `Windows`,
  `Turzx`, `XuanFang (Rev. B)`, `ASCT Web`, `ASCT Web_IN`, `mobiGlas`, `Contracts`, `WinUSB`, `UsbMonitor`,
  `Runner`, `COM` port names and USB panel labels such as `USB 5.2 inch (1280x720)`;
- game option/field names quoted inside translated sentences: `Game Telemetry`, `Game Telemetry Actions`,
  `Game Telemetry Debug Info`, `Game Telemetry Passphrase`, `Local Services Access`, `Local Only`,
  `External`, `Options › Comms, FOIP, VR & Head Tracking`, `user.cfg`, gRPC config keys;
- master modes and telemetry codes: `SCM`, `NAV`, `STEALTH`, cockpit annunciator names
  (`PWR WPN THR SHLD COOL QDRV RADR PROX HIT MISL`), currency/unit abbreviations (`aUEC`, `m/s`, `km`, `Gm`,
  `Mm`, `G`, `H2`, `QT`, `O2`, `FPS`, `CPU`, `GPU`, `VRAM`, `PING ms`, `kbit/s`, `ms`, `%`, `°`, `k`) and
  `CM` for countermeasures;
- telemetry payload: ship, manufacturer, location, jurisdiction, mission title/objective, warning text, raw
  event codes without a `value.event.*` entry and numeric formatting;
- a few universal UI tokens: the `OK` button and the `SC:` tooltip prefix.

Displayed error details originating below the localization layer (for example Windows/.NET/SerialPort/gRPC
messages and exception texts from the separate `TURZX.WinUsbDisplay` library) remain in their original
English. The prefix and the generic busy/not-found/wrong-protocol texts in this project are localized.

## Verify

Requires the .NET 10 SDK pinned in `global.json`:

```powershell
dotnet build src/TURZX.ASCT.Mini/TURZX.ASCT.Mini.csproj
dotnet run --project tests/TURZX.ASCT.Mini.Tests
```

The dependency-free test runner checks the parser, UTF-8 catalogs and key/placeholder parity, `auto` selection
for German and other cultures, the build default language, settings JSON round-trip, runtime switching, English
fallback, a malformed template, discovery of an external new language and a render pass of both dashboards. The
`--embedded-only` mode (run from a copy without `locales\`) checks the embedded fallback catalogs.
