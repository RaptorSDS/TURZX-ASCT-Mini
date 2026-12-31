# TURZX ASCT Mini – Advanced Ship & Character Telemetry

🇩🇪 [Deutsche Version](README.md) · 🇬🇧 English

**ASCT** = **A**dvanced **S**hip & **C**haracter **T**elemetry. The project used to be called *TURZX SC Mini*
(GitHub redirects old links to `TURZX-SC-Mini` here).

**Star Citizen on a 3.5" side display.** A small Windows tray app that reads the local Star Citizen telemetry,
draws a cockpit dashboard from it (ship at the top, pilot at the bottom) and sends it straight over USB to one or
two cheap 3.5" displays (Turzx, XuanFang / Turing Rev. B). Larger Turzx USB displays (4.6" and up, e.g. 5.2") get a
flexible layout at full resolution with more values (like TURZX ASCT Web).

![Dashboard in landscape](docs/vorschau-quer.png)

## Supported displays

**Tested** (in daily use on my own PC):

| Display | Size / resolution | Connection | Protocol in the menu |
|---|---|---|---|
| **Turzx 3.5"** (USB serial number `USB35INCHIPS…`) | 3.5", 320 × 480 | USB, COM port | `Turzx` |
| **XuanFang / Turing Smart Screen Rev. B 3.5"** ("flagship", USB `1A86:5722`) | 3.5", 320 × 480 | USB, COM port | `XuanFang (Rev. B)` |
| **Ocypus Sigma ES55** (USB `33C3:7789`, firmware 4.1) | 5.5", 960 × 480, upright or lying | USB, COM port | `Ocypus Sigma ES55` |

**Probably working** (same protocol, but not tested by me on real hardware):

- **Larger Turzx USB displays** (USB vendor `1CBE`, "Win207"), e.g. 4.6" 960 × 320, 5" / 5.2" 1280 × 720, 6.2",
  6.5", 7" / 8" 1280 × 800, 8.8" and 9.2" 1920 × 480, 12.3" 1920 × 720. From a long side of 960 px they get the
  flexible layout with more values, from 1280 px also the view "Everything". Smaller Turzx USB displays
  (e.g. 2.1", 2.8", 4") show the 3.5" picture scaled down.
- **Other HONGTAI / TXW818 displays** with USB vendor `33C3` (same protocol as the ES55), e.g. the Ocypus 3.5" with
  640 × 480. ASCT Mini reads the size from the display's answer.
- **Identical 3.5" displays of other brands** that report themselves like the Turzx 3.5" or XuanFang Rev. B.

With **Protokoll → Automatisch** (protocol → automatic) ASCT Mini detects the type from the USB ID and serial
number. Not supported: displays that only work as a second Windows monitor and displays with other
protocols. If a display works for you (or doesn't), please open a [GitHub issue](../../issues).

Made by **Tobias Baumann ([@RaptorSDS](https://github.com/RaptorSDS))**. Non-commercial use only, see
[License](#license).

> ⚠️ **Notice**
> * **Unofficial:** ASCT is made for Star Citizen, but *this project is unofficial and independent. It is neither
>   endorsed nor supported by Roberts Space Industries or Cloud Imperium Games.* It is not affiliated with the
>   display manufacturer either. Star Citizen® is a trademark of Cloud Imperium Rights LLC.
> * **Local only:** ASCT Mini reads the telemetry only from your own PC (`127.0.0.1`) and sends the picture only to
>   the displays connected by USB. Nothing goes to the network or the internet.
> * Contact (support and privacy): Tobias, raptorsds@googlemail.com, or [GitHub issues](../../issues).

The program UI is available in English and German (branch `main` starts in English, branch `deutsch` in
German). Further languages can be added by every user with `locales\other.ini`. Menu names below are given in German with a translation; the
same commands appear in the selected language. See [docs/LOCALIZATION.md](docs/LOCALIZATION.md).

## Features

- One program, no background service: telemetry (gRPC, `127.0.0.1:2942`) → dashboard → COM port
- Up to two displays at once, each with its own port, protocol, brightness and orientation
- Portrait 320 × 480 or landscape 480 × 320, can be turned by 180°
- After the first full picture only the changed tiles are sent
- Ship pictures for 18 ship classes, all ~300 ships and vehicles assigned; put your own pictures into the
  `ships` folder
- Unplugged displays reconnect automatically
- Stars as a screen saver when the game has been off for a while

## New with Star Citizen 5.0

- The values that showed only "-" in 4.10 are there now: **shield, hull and master mode**. The shield ring also
  shows the **shield faces** (front, back, left, right). The 3.5" layout stays as in 4.10.
- **Passphrase:** SC 5.0 needs a telemetry passphrase. The Mini reads it from the game profile itself – usually
  there is nothing to enter. Only if needed: tray › **Passphrase (SC 5.0)…** (shared by all ASCT programs).
- New notices on the display: "Passphrase falsch" (wrong passphrase), "keine Passphrase im Spiel" (the game has
  none yet), "keine neuen Daten" (no new data, game hangs).
- Details (German: game options, user.cfg, privacy): [docs/asct-5.0-einrichtung.md](docs/asct-5.0-einrichtung.md)

## Ocypus Sigma ES55 (5.5")

> Included from release [v2.2.0](../../releases/tag/v2.2.0) on. Works on one real ES55
> (`VID_33C3&PID_7789`, firmware 4.1); other firmware versions are untested. Use at your own risk.

- Supports the **Ocypus Sigma ES55** (5.5", 960 × 480, USB ID `33C3:7789`), **upright** (480 × 960) by default, e.g. next
  to the monitor; landscape works too.
- New view **Alles** (everything): ship, player and below them location, quantum target with distance and time left,
  mission, FPS, server FPS and ping (the lower values need Star Citizen 5.0).
- Close **Ocypus Display** first, then choose **Display 1 → Anschluss → `COMx (ES55)`** in the tray menu.
- To try it, get the pre-release or [build `main` yourself](#building-it-yourself). Feedback is welcome as a [GitHub issue](../../issues), ideally with the
  status line from the menu (model and firmware).
- Setup, troubleshooting and protocol (German): [docs/es55-display.md](docs/es55-display.md)

## Download

Ready-made programs are under **[Releases](../../releases/latest)**:

| File | Contents |
| --- | --- |
| `TURZX-ASCT-Mini-<version>-win-x64.zip` | `TURZX.ASCT.Mini.exe` + DLLs + `ships\` + editable `locales\` (small, needs the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)) |
| `TURZX-ASCT-Mini-<version>-win-x64-standalone.zip` | one single EXE (~50 MB, runs without .NET installed) + `ships\` + editable `locales\` |

Unzip and start `TURZX.ASCT.Mini.exe`. The `ships` folder must be next to the EXE; without it simple outlines are
drawn instead of pictures.

> Some virus scanners wrongly flag self-built, unsigned .NET programs. The EXE is built publicly by GitHub Actions
> from exactly this source code; if in doubt, build it yourself (see below).

## Preparing Star Citizen

The game's telemetry interface is off by default. In the tray menu choose
**Telemetrie in Star Citizen einschalten…** (turn on telemetry in Star Citizen) and pick the folder
`…\StarCitizen\LIVE`, or by hand:

- **4.x:** set the user environment variable `GRPC_CLIENT_SERVER_ENABLED=true`
- **5.x:** add the line `server.game.telemetry.enabled = 1` to `LIVE\user.cfg`
- **5.0:** also turn on "Game Telemetry" in the game under Options › Comms, FOIP, VR & Head Tracking and keep
  "Local Services Access" on "Local Only". The passphrase is read from the game profile automatically.

Then restart Star Citizen.

## Usage (click the tray icon, left or right)

| Menu | Effect |
| --- | --- |
| **Display 1 / Display 2 → Anschluss** (port) | Pick a COM port or `Aus` (off). Detected displays are labelled (`COM3 (Turzx)`, `COM7 (XuanFang)`), below them large Turzx USB displays (`USB 5.2 inch (1280x720)`). A port always belongs to one display only. |
| **→ Protokoll** (protocol) | `Automatisch` (automatic, from the USB serial number, otherwise Turzx), `Turzx`, `XuanFang (Rev. B)` or `Ocypus Sigma ES55` (tested on one device so far, [German notes](docs/es55-display.md)) |
| **→ Helligkeit** (brightness) | 0 (dark) to 100 %, applies immediately |
| **→ Ausrichtung** (orientation) | `Hochkant` (portrait) 320 × 480 (ship top, pilot bottom) or `Quer 90°` (landscape) 480 × 320 (ship left, pilot right) |
| **→ Um 180° drehen** (turn 180°), **Neu senden** (send again) | reopen the port and send the whole picture |
| **Vorschau** (preview) | current picture of display 1 |
| **Telemetrie in Star Citizen einschalten…** | turns on the interface as described above |
| **Schiffsbilder-Ordner öffnen** (open ship pictures folder) | the `ships` folder next to the EXE |
| **Sterne nach 15 min offline** (stars after 15 min offline) | Screen saver: when the game has been closed or only in the menu for 15 min, 4–5 small stars slowly drift outwards round the ring. On by default. |
| **Mit Windows starten** (start with Windows) | entry under `HKCU\…\Run` (an old “TURZX SC Mini” entry is taken over on first start) |

On first start a Turzx port is assigned to display 1 and a XuanFang port to display 2 automatically. Settings are
stored in `%APPDATA%\TURZX.SC.Mini\settings.json` (folder name from before the rename, so old settings are kept).
No other program (e.g. the manufacturer's software) may use the same port at the same time.

### Language

Choose **Language / Sprache** in the tray menu: **Auto**, **English**, **Deutsch** or your own language from
`other.ini`. The choice is stored as `Language` in `%APPDATA%\TURZX.SC.Mini\settings.json` and applies
immediately without a restart. `Auto` follows the Windows display language (German, otherwise English).

- Branch **`main`** (the releases) starts in **English**, branch **`deutsch`** starts in **German**. This is for
  fresh installs: **settings from an older version stay German after the update**, so the screen looks exactly as
  before; another language only when you pick it in the menu.
- **Other languages** you add yourself: translate `locales\other.ini` next to the EXE, set `locale.name` to the
  name of your language, restart. Only English and German are maintained; other languages cannot be checked by
  the author and are therefore not merged.

The interface and dashboard captions use editable UTF-8 `key=value` files in `locales\` (also embedded as a
fallback). Missing keys or files fall back to English. Format and notes: [docs/LOCALIZATION.md](docs/LOCALIZATION.md).
The language switch comes from a pull request by [@sKeepers](https://github.com/sKeepers) – thank you!

### Your own ship pictures

The `ships` folder is searched in this order (`.png`, `.jpg` or `.bmp`, first match wins):

1. the full ship class, e.g. `AEGS_Gladius.png`
2. the display name, e.g. `Gladius.png`
3. shorter parts of the class, e.g. `DRAK_Cutlass.png` for all Cutlass variants or `AEGS.png` for all Aegis ships
4. the picture of the ship kind (`_fighter.png`, `_freighter.png`, …) according to `ship-kinds.json`

Best is a transparent PNG seen from above, nose up. Details in [ships/README.txt](ships/README.txt).

### Large Turzx displays (USB)

From 4.6" (long side 960 px or more) the Mini draws the flexible layout of
[TURZX ASCT Web](https://github.com/RaptorSDS/TURZX-ASCT-Web) directly at the panel's resolution. The parts arrange
themselves by shape: side by side in landscape, stacked in portrait. In addition to the 3.5" view there are chips
for doors, limiter, gravity compensation, transform, night vision, gimbal lock, stagger and G-limit, plus the
10 cockpit warning lamps one by one (yellow/red, blinking).

| Menu | Effect |
| --- | --- |
| **→ Layout** | `Flexibel wie ASCT Web` (flexible like ASCT Web, default) or `3,5"-Bild hochskaliert` (3.5" picture scaled up, aspect ratio kept, rest black) |
| **→ View** | **Branch `multipage`:** on every display, 3.5" too: `Both` (the screen as before), `Ship`, `Player`, `Navigator`, `Flight instruments`, `Performance`, `Mission`, `Quantum travel only`, `Ship minimal` (ship picture with shield ring, shields, hull), `Player minimal` (health, O2, food, water); from 5" also `Everything`. It always starts with `Both` as before (branch `main`: flexible layout only `Both`/`Ship`/`Player`, from 5" `Everything`) |
| **→ Ausrichtung** (orientation) | `Quer` (landscape) e.g. for the 4.6" bar (960 × 320), `Hochkant` (portrait) for an upright display |

The picture is sent as JPEG whenever something changes. This needs the WinUSB driver of the Turzx software. This
support has not been tested on real hardware yet.

![4.6" landscape, flexible layout](docs/vorschau-usb-4.6-flex.png)

![5.2" portrait, flexible layout](docs/vorschau-usb-5.2-flex-hoch.png)

For comparison, the 3.5" picture scaled up:

![Scaled to a large USB display](docs/vorschau-usb-skaliert.png)

## Building it yourself

Requirement: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). It is built for Windows x64
(building also works on Linux/macOS, but the program only runs on Windows).

```powershell
git clone https://github.com/RaptorSDS/TURZX-ASCT-Mini
cd TURZX-ASCT-Mini

# EXE + DLLs + ships\ (needs the .NET 10 Desktop Runtime)
dotnet publish src/TURZX.ASCT.Mini -c Release -o out/framework

# one single EXE (~50 MB, runs without .NET) + ships\
dotnet publish src/TURZX.ASCT.Mini -c Release -p:SelfContained=true -p:PublishSingleFile=true -o out/standalone
```

### Release with a ready EXE

The workflow [`.github/workflows/release.yml`](.github/workflows/release.yml) builds both variants on a Windows
runner and attaches the ZIPs to the release:

1. On GitHub **Releases → Draft a new release**, create a new tag like `v1.0.1`, **Publish release**.
2. After a few minutes both ZIPs are attached to the release. The EXE's version number comes from the tag.

Every push and pull request is also test-built (artifacts under **Actions**).

## Project layout

| Folder | Contents |
| --- | --- |
| `src/TURZX.ASCT.Mini` | tray app: menu, settings, output to the displays |
| `src/Shared/Display` | display protocols (Turzx serial, XuanFang Rev. B, scaled USB displays), port detection |
| `src/Shared/Telemetry` | gRPC telemetry, values, dashboard drawing (3.5" and flexible), ship picture choice |
| `src/Shared/Localization` | dependency-free INI localizer with embedded and external catalogs |
| `src/TURZX.WinUsbDisplay` | WinUSB access to the large Turzx displays |
| `ships` | ship class pictures and the mapping `ship-kinds.json` |
| `locales` | editable language files, `locales/<code>.ini` |

## Sources and thanks

- **TURZX Open Source** by xushouzun ([github.com/xushouzun/TurzxOpenSource](https://github.com/xushouzun/TurzxOpenSource),
  MIT license): basis for the display protocols and the WinUSB access.
- **sc-telemetry-api** by SpartanWolf723 ([github.com/SpartanWolf723/sc-telemetry-api](https://github.com/SpartanWolf723/sc-telemetry-api)):
  description of the Star Citizen telemetry (`sc_telemetry_v1.proto`); interface and field names come from
  Cloud Imperium Games.
- **Star Citizen Wiki API** ([api.star-citizen.wiki](https://api.star-citizen.wiki), [StarCitizenWiki](https://github.com/StarCitizenWiki)):
  list of all ships and vehicles for `ships/ship-kinds.json`.
- **Ocypus Sigma ES55**: protocol details from [ocypus-screen](https://github.com/bobtale/ocypus-screen) (MIT),
  [unraid-ocypus-es55-display](https://github.com/sebaestabien/unraid-ocypus-es55-display) (MIT),
  [serial-lcd-panel-client](https://github.com/dinoyoshi/serial-lcd-panel-client) (MIT),
  [Ocypus-muzik-ekrani](https://github.com/bekirakcagoz/Ocypus-muzik-ekrani) (MIT),
  [SigmaWallpaperBridge](https://github.com/Z3r02faq/SigmaWallpaperBridge) (MIT), [EOne-Screen](https://github.com/knec14-sketch/EOne-Screen) (CC
  BY-NC-SA 4.0), [libre-panel](https://github.com/syntensa/libre-panel) (GPL-3.0-or-later), [hongtai-panel](https://github.com/kechie/hongtai-panel)
  (no license stated). Used as references only, no code taken.
- **turing-smart-screen-python** ([github.com/mathoudebine/turing-smart-screen-python](https://github.com/mathoudebine/turing-smart-screen-python),
  GPL-3.0): description of the XuanFang protocol, no code taken.
- NuGet packages: Grpc.Net.Client and Grpc.Tools (Apache 2.0), Google.Protobuf (BSD-3-Clause),
  System.IO.Ports (MIT).

Full notices and license texts of third-party parts: [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

## License

Copyright © 2026 Tobias Baumann ([@RaptorSDS](https://github.com/RaptorSDS)).

This project is licensed under the **[PolyForm Noncommercial License 1.0.0](LICENSE.md)**:

- ✅ use privately, change, share, for hobby, education, research and non-profit purposes
- ✅ condition: the notice about the author (`Required Notice` in [LICENSE.md](LICENSE.md)) must be kept with every copy
- ❌ no commercial use (e.g. selling, bundling with sold hardware, building into commercial products)

For commercial use please ask the author first. Parts taken from third parties keep their own license (see
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)).
