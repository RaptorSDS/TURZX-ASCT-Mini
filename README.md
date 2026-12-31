# TURZX ASCT Mini – Advanced Ship & Character Telemetry

🇩🇪 Deutsch · 🇬🇧 [English version](README.en.md)

**ASCT** = **A**dvanced **S**hip & **C**haracter **T**elemetry. Früher hieß das Projekt *TURZX SC Mini*
(alte Links auf `TURZX-SC-Mini` leitet GitHub hierher weiter).

**Star Citizen auf dem 3,5"-Zusatzdisplay.** Eine kleine Windows-Tray-App, die die lokale Star-Citizen-Telemetrie
liest, daraus ein Cockpit-Dashboard malt (Schiff oben, Pilot unten) und es direkt über USB an ein oder zwei
günstige 3,5"-Displays schickt (Turzx, XuanFang / Turing Rev. B). Größere Turzx-USB-Displays (ab 4,6", z. B. 5,2")
bekommen ein flexibles Layout in voller Auflösung mit mehr Werten (wie TURZX ASCT Web).

![Dashboard im Querformat](docs/vorschau-quer.png)

## Unterstützte Displays

**Getestet** (laufen am eigenen PC im Alltag):

| Display | Größe / Auflösung | Anschluss | Protokoll im Menü |
|---|---|---|---|
| **Turzx 3,5"** (USB-Seriennummer `USB35INCHIPS…`) | 3,5", 320 × 480 | USB, COM-Port | `Turzx` |
| **XuanFang / Turing Smart Screen Rev. B 3,5"** („Flagship“, USB `1A86:5722`) | 3,5", 320 × 480 | USB, COM-Port | `XuanFang (Rev. B)` |
| **Ocypus Sigma ES55** (USB `33C3:7789`, Firmware 4.1) | 5,5", 960 × 480, hochkant oder quer | USB, COM-Port | `Ocypus Sigma ES55` |

**Wahrscheinlich funktionierend** (gleiches Protokoll, aber von mir nicht an echter Hardware getestet):

- **Größere Turzx-USB-Displays** (USB-Hersteller `1CBE`, „Win207“), z. B. 4,6" 960 × 320, 5" / 5,2" 1280 × 720,
  6,2", 6,5", 7" / 8" 1280 × 800, 8,8" und 9,2" 1920 × 480, 12,3" 1920 × 720. Ab einer langen Seite von 960 px gibt es
  das flexible Layout mit mehr Werten, ab 1280 px zusätzlich die Ansicht „Alles“. Kleinere Turzx-USB-Displays
  (z. B. 2,1", 2,8", 4") bekommen das 3,5"-Bild verkleinert.
- **Andere HONGTAI / TXW818-Displays** mit USB-Hersteller `33C3` (Protokoll wie ES55), z. B. das Ocypus 3,5" mit
  640 × 480. Die Größe liest ASCT Mini aus der Antwort des Displays.
- **Baugleiche 3,5"-Displays anderer Marken**, die sich wie Turzx 3,5" oder XuanFang Rev. B melden.

Unter **Protokoll → Automatisch** erkennt ASCT Mini den Typ aus USB-ID und Seriennummer. Nicht unterstützt sind
Displays, die nur als zweiter Windows-Monitor laufen, und Displays mit anderen Protokollen.
Funktioniert ein Display bei dir (oder nicht), freue ich mich über ein [GitHub-Issue](../../issues).

Erstellt von **Tobias Baumann ([@RaptorSDS](https://github.com/RaptorSDS))**. Nur für nicht-kommerzielle Nutzung,
siehe [Lizenz](#lizenz).

> ⚠️ **Hinweis**
> * **Inoffiziell:** ASCT ist für Star Citizen, aber inoffiziell und unabhängig; weder von Roberts Space Industries
>   noch von Cloud Imperium Games unterstützt oder befürwortet. *This project is unofficial and independent. It is
>   neither endorsed nor supported by Roberts Space Industries or Cloud Imperium Games.* Auch nicht verbunden mit
>   dem Hersteller der Displays. Star Citizen® ist eine Marke von Cloud Imperium Rights LLC.
> * **Nur lokal:** ASCT Mini liest die Telemetrie nur vom eigenen PC (`127.0.0.1`) und schickt das Bild nur an die
>   per USB angeschlossenen Displays. Nichts geht ins Netz oder ins Internet.
> * Kontakt (Support und Datenschutz): Tobias, raptorsds@googlemail.com, oder [GitHub-Issues](../../issues).

## Sprache

Die Oberfläche gibt es auf **Englisch und Deutsch**. Im Tray-Menü unter **Sprache / Language** wählst du
**Automatisch**, **English**, **Deutsch** oder deine eigene Sprache aus `other.ini`. Die Auswahl wird als
`Language` in `%APPDATA%\TURZX.SC.Mini\settings.json` gespeichert und wirkt sofort ohne Neustart.

- Branch **`main`** (die Releases) startet auf **Englisch**, Branch **`deutsch`** startet auf **Deutsch**;
  sonst sind beide gleich und können jederzeit umschalten. Das gilt für Neuinstallationen: **wer schon
  Einstellungen einer älteren Version hat, bleibt nach dem Update auf Deutsch** und sieht dasselbe Bild wie vorher;
  eine andere Sprache nur, wenn man im Menü umschaltet.
- **Weitere Sprachen** fügst du selbst hinzu: `locales\other.ini` neben der EXE übersetzen, `locale.name` auf
  den Namen der Sprache setzen, neu starten. Gepflegt werden nur Englisch und Deutsch, andere Sprachen kann ich
  nicht kontrollieren und nehme sie deshalb nicht auf.

Die Texte liegen als editierbare UTF-8-Dateien `key=value` in `locales\` (zusätzlich als eingebettete
Rückfallebene). Fehlende Schlüssel oder Dateien fallen auf Englisch zurück. Format und Hinweise:
[docs/LOCALIZATION.md](docs/LOCALIZATION.md). Die Sprachumschaltung stammt aus einem Pull Request von
[@sKeepers](https://github.com/sKeepers) – danke!

## Funktionen

- Ein Programm, kein Hintergrunddienst: Telemetrie (gRPC, `127.0.0.1:2942`) → Dashboard → COM-Port
- Bis zu zwei Displays gleichzeitig, pro Display eigener Anschluss, Protokoll, Helligkeit und Ausrichtung
- Hochkant 320 × 480 oder quer 480 × 320, um 180° drehbar
- Nach dem ersten ganzen Bild werden nur noch geänderte Bildkacheln gesendet
- Schiffsbilder für 18 Schiffsklassen, alle ~300 Schiffe und Fahrzeuge zugeordnet; eigene Bilder einfach in
  den Ordner `ships` legen
- Abgesteckte Displays werden automatisch wieder verbunden
- Sterne als Bildschirmschoner, wenn das Spiel länger aus ist

## Neu mit Star Citizen 5.0

- Die Werte, die in 4.10 nur „-“ zeigten, sind jetzt da: **Schild, Hülle und Master Mode**. Der Schildring zeigt
  dazu die **Schildseiten** (vorne, hinten, links, rechts). Das 3,5"-Layout bleibt wie in 4.10.
- **Passphrase:** SC 5.0 verlangt eine Passphrase. Die Mini liest sie selbst aus dem Spielprofil – normalerweise
  ist nichts einzutragen. Nur falls nötig: Tray › **Passphrase (SC 5.0)…** (gilt für alle ASCT-Programme).
- Neue Hinweise auf dem Display: „Passphrase falsch“, „keine Passphrase im Spiel“, „keine neuen Daten“ (Spiel hängt).
- Ausführlich (Spieloptionen, user.cfg, Datenschutz): [docs/asct-5.0-einrichtung.md](docs/asct-5.0-einrichtung.md)

## Ocypus Sigma ES55 (5,5")

> Enthalten ab Release [v2.2.0](../../releases/tag/v2.2.0). Läuft an einem echten ES55
> (`VID_33C3&PID_7789`, Firmware 4.1), andere Firmware-Stände sind nicht getestet. Benutzung auf eigenes Risiko.

- Unterstützt das **Ocypus Sigma ES55** (5,5", 960 × 480, USB-ID `33C3:7789`), standardmäßig **hochkant** (480 × 960),
  z. B. neben dem Bildschirm; quer geht auch.
- Neue Ansicht **Alles**: Schiff, Spieler und darunter Standort, Quantum-Ziel mit Distanz und Restzeit, Mission,
  FPS, Server-FPS und Ping (die unteren Werte ab Star Citizen 5.0).
- Vorher **Ocypus Display** beenden, dann im Tray-Menü **Display 1 → Anschluss → `COMx (ES55)`** wählen.
- Ausprobieren: Vorabversion laden oder `main` [selbst bauen](#selbst-bauen). Rückmeldungen gern als [GitHub-Issue](../../issues), am besten mit
  der Statuszeile aus dem Menü (Modell und Firmware).
- Einrichtung, Fehlersuche und Protokoll: [docs/es55-display.md](docs/es55-display.md)

## Download

Fertige Programme gibt es unter **[Releases](../../releases/latest)**:

| Datei | Inhalt |
| --- | --- |
| `TURZX-ASCT-Mini-<version>-win-x64.zip` | `TURZX.ASCT.Mini.exe` + DLLs + `ships\` + editierbares `locales\` (klein, braucht die [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)) |
| `TURZX-ASCT-Mini-<version>-win-x64-standalone.zip` | eine einzelne EXE (~50 MB, läuft ohne installiertes .NET) + `ships\` + editierbares `locales\` |

ZIP entpacken, `TURZX.ASCT.Mini.exe` starten. Der Ordner `ships` muss neben der EXE liegen; ohne ihn werden
einfache Umrisse statt Bilder gezeichnet.

> Manche Virenscanner melden selbst gebaute, unsignierte .NET-Programme fälschlich. Die EXE wird
> öffentlich per GitHub Actions aus genau diesem Quellcode gebaut; im Zweifel selbst bauen (siehe unten).

## Star Citizen vorbereiten

Die Telemetrie-Schnittstelle des Spiels ist standardmäßig aus. Im Tray-Menü
**Telemetrie in Star Citizen einschalten…** wählen und den Ordner `…\StarCitizen\LIVE` angeben, oder von Hand:

- **4.x:** Benutzer-Umgebungsvariable `GRPC_CLIENT_SERVER_ENABLED=true` setzen
- **5.x:** in `LIVE\user.cfg` die Zeile `server.game.telemetry.enabled = 1` eintragen
- **5.0:** zusätzlich im Spiel unter Optionen › Comms, FOIP, VR & Head Tracking „Game Telemetry“ einschalten und
  „Local Services Access“ auf „Local Only“ lassen. Die Passphrase kommt automatisch aus dem Spielprofil.

Danach Star Citizen neu starten.

## Bedienung (Klick aufs Tray-Symbol, links oder rechts)

| Menü | Wirkung |
| --- | --- |
| **Display 1 / Display 2 → Anschluss** | COM-Port wählen oder `Aus`. Erkannte Displays stehen dabei (`COM3 (Turzx)`, `COM7 (XuanFang)`), darunter große Turzx-USB-Displays (`USB 5.2 inch (1280x720)`). Ein Anschluss gehört immer nur einem Display. |
| **→ Protokoll** | `Automatisch` (aus der USB-Seriennummer, sonst Turzx), `Turzx`, `XuanFang (Rev. B)` oder `Ocypus Sigma ES55` (bisher an einem Gerät getestet, siehe [docs/es55-display.md](docs/es55-display.md)) |
| **→ Helligkeit** | 0 (dunkel) bis 100 %, wirkt sofort |
| **→ Ausrichtung** | `Hochkant` 320 × 480 (Schiff oben, Pilot unten) oder `Quer 90°` 480 × 320 (Schiff links, Pilot rechts) |
| **→ Um 180° drehen**, **Neu senden** | Anschluss neu öffnen und ganzes Bild senden |
| **Vorschau** | aktuelles Bild von Display 1 |
| **Telemetrie in Star Citizen einschalten…** | schaltet die Schnittstelle wie oben beschrieben ein |
| **Schiffsbilder-Ordner öffnen** | Ordner `ships` neben der EXE |
| **Sterne nach 15 min offline** | Bildschirmschoner: Ist das Spiel 15 min zu oder nur im Menü, ziehen 4–5 kleine Sterne um den Ring langsam nach außen. Ab Werk an. |
| **Mit Windows starten** | Eintrag unter `HKCU\…\Run` (ein alter Eintrag „TURZX SC Mini“ wird beim ersten Start übernommen) |

Beim ersten Start wird ein Turzx-Port automatisch Display 1 und ein XuanFang-Port Display 2 zugeordnet.
Einstellungen liegen in `%APPDATA%\TURZX.SC.Mini\settings.json` (Ordnername von vor der Umbenennung,
alte Einstellungen bleiben so erhalten). Ein anderes Programm (z. B. die
Hersteller-Software) darf nicht gleichzeitig denselben Anschluss benutzen.

### Eigene Schiffsbilder

Im Ordner `ships` wird in dieser Reihenfolge gesucht (`.png`, `.jpg` oder `.bmp`, erster Treffer gewinnt):

1. die volle Schiffsklasse, z. B. `AEGS_Gladius.png`
2. der Anzeigename, z. B. `Gladius.png`
3. kürzere Teile der Klasse, z. B. `DRAK_Cutlass.png` für alle Cutlass-Varianten oder `AEGS.png` für alle Aegis-Schiffe
4. das Bild der Schiffsart (`_fighter.png`, `_freighter.png`, …) laut `ship-kinds.json`

Am besten ein transparentes PNG von oben, Nase nach oben. Details in [ships/README.txt](ships/README.txt).

### Große Turzx-Displays (USB)

Ab 4,6" (lange Seite ab 960 px) malt die Mini das flexible Layout von
[TURZX ASCT Web](https://github.com/RaptorSDS/TURZX-ASCT-Web) direkt in der Auflösung des Panels. Die Teile ordnen
sich nach der Form: quer nebeneinander, hochkant untereinander. Zusätzlich zur 3,5"-Ansicht gibt es Chips für
Türen, Begrenzer, Schwerkraft-Ausgleich, Umbau, Nachtsicht, Gimbal Lock, Stagger und G-Limit sowie die
10 Cockpit-Warnlampen einzeln (gelb/rot, blinkend).

| Menü | Wirkung |
| --- | --- |
| **→ Layout** | `Flexibel wie ASCT Web` (Standard) oder `3,5"-Bild hochskaliert` (Seitenverhältnis bleibt, Rest schwarz) |
| **→ Ansicht** | **Branch `multipage`:** auf jedem Display, auch 3,5": `Beides` (das bisherige Bild), `Schiff`, `Spieler`, `Navigator`, `Fluginstrumente`, `Performance`, `Mission`, `Nur Quantenreise`, `Schiff minimal` (Schiffsbild mit Schildring, Schilde, Hülle), `Spieler minimal` (Gesundheit, O2, Essen, Trinken); ab 5" zusätzlich `Alles`. Start ist immer `Beides` wie bisher (Branch `main`: nur beim flexiblen Layout `Beides`/`Schiff`/`Spieler`, ab 5" `Alles`) |
| **→ Ausrichtung** | `Quer` z. B. für die 4,6"-Leiste (960 × 320), `Hochkant` für ein stehendes Display |

Das Bild geht als JPEG raus, sobald sich etwas ändert. Voraussetzung ist der WinUSB-Treiber der
Turzx-Software. Diese Unterstützung ist noch nicht an echter Hardware getestet.

![4,6" quer, flexibles Layout](docs/vorschau-usb-4.6-flex.png)

![5,2" hochkant, flexibles Layout](docs/vorschau-usb-5.2-flex-hoch.png)

Zum Vergleich das hochskalierte 3,5"-Bild:

![Skaliert auf ein großes USB-Display](docs/vorschau-usb-skaliert.png)

## Selbst bauen

Voraussetzung: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Gebaut wird für Windows x64
(auch unter Linux/macOS möglich, das Programm läuft aber nur unter Windows).

```powershell
git clone https://github.com/RaptorSDS/TURZX-ASCT-Mini
cd TURZX-ASCT-Mini

# EXE + DLLs + ships\ (braucht die .NET 10 Desktop Runtime)
dotnet publish src/TURZX.ASCT.Mini -c Release -o out/framework

# eine einzelne EXE (~50 MB, ohne .NET lauffähig) + ships\
dotnet publish src/TURZX.ASCT.Mini -c Release -p:SelfContained=true -p:PublishSingleFile=true -o out/standalone
```

### Release mit fertiger EXE

Der Workflow [`.github/workflows/release.yml`](.github/workflows/release.yml) baut beide Varianten auf einem
Windows-Runner und hängt die ZIPs an den Release:

1. Auf GitHub **Releases → Draft a new release**, neuen Tag wie `v1.0.1` anlegen, **Publish release**.
2. Nach ein paar Minuten liegen beide ZIPs unter dem Release. Die Versionsnummer der EXE kommt aus dem Tag.

Jeder Push und Pull Request wird außerdem probeweise gebaut (Artefakte unter **Actions**).

## Projektaufbau

| Ordner | Inhalt |
| --- | --- |
| `src/TURZX.ASCT.Mini` | Tray-App: Menü, Einstellungen, Ausgabe an die Displays |
| `src/Shared/Display` | Display-Protokolle (Turzx seriell, XuanFang Rev. B, skalierte USB-Displays), Port-Erkennung |
| `src/Shared/Telemetry` | gRPC-Telemetrie, Werte, Dashboard-Zeichnung (3,5" und flexibel), Schiffsbilder-Auswahl |
| `src/Shared/Localization` | schlanker INI-Localizer mit eingebetteten und externen Katalogen |
| `src/TURZX.WinUsbDisplay` | WinUSB-Zugriff auf die großen Turzx-Displays |
| `ships` | Schiffsklassen-Bilder und Zuordnung `ship-kinds.json` |
| `locales` | editierbare Sprachdateien, `locales/<code>.ini` |

## Quellen und Danksagung

- **TURZX Open Source** von xushouzun ([github.com/xushouzun/TurzxOpenSource](https://github.com/xushouzun/TurzxOpenSource),
  MIT-Lizenz): Grundlage für die Display-Protokolle und den WinUSB-Zugriff.
- **sc-telemetry-api** von SpartanWolf723 ([github.com/SpartanWolf723/sc-telemetry-api](https://github.com/SpartanWolf723/sc-telemetry-api)):
  Beschreibung der Star-Citizen-Telemetrie (`sc_telemetry_v1.proto`); Schnittstelle und Feldnamen stammen von
  Cloud Imperium Games.
- **Star Citizen Wiki API** ([api.star-citizen.wiki](https://api.star-citizen.wiki), [StarCitizenWiki](https://github.com/StarCitizenWiki)):
  Liste aller Schiffe und Fahrzeuge für `ships/ship-kinds.json`.
- **Ocypus Sigma ES55**: Protokollangaben aus [ocypus-screen](https://github.com/bobtale/ocypus-screen) (MIT),
  [unraid-ocypus-es55-display](https://github.com/sebaestabien/unraid-ocypus-es55-display) (MIT),
  [serial-lcd-panel-client](https://github.com/dinoyoshi/serial-lcd-panel-client) (MIT),
  [Ocypus-muzik-ekrani](https://github.com/bekirakcagoz/Ocypus-muzik-ekrani) (MIT),
  [SigmaWallpaperBridge](https://github.com/Z3r02faq/SigmaWallpaperBridge) (MIT), [EOne-Screen](https://github.com/knec14-sketch/EOne-Screen) (CC
  BY-NC-SA 4.0), [libre-panel](https://github.com/syntensa/libre-panel) (GPL-3.0-or-later), [hongtai-panel](https://github.com/kechie/hongtai-panel)
  (keine Lizenz angegeben). Nur als Nachschlagequelle benutzt, kein Code übernommen.
- **turing-smart-screen-python** ([github.com/mathoudebine/turing-smart-screen-python](https://github.com/mathoudebine/turing-smart-screen-python),
  GPL-3.0): Beschreibung des XuanFang-Protokolls, kein Code übernommen.
- NuGet-Pakete: Grpc.Net.Client und Grpc.Tools (Apache 2.0), Google.Protobuf (BSD-3-Clause),
  System.IO.Ports (MIT).

Vollständige Hinweise und Lizenztexte der Fremdteile: [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

## Lizenz

Copyright © 2026 Tobias Baumann ([@RaptorSDS](https://github.com/RaptorSDS)).

Dieses Projekt steht unter der **[PolyForm Noncommercial License 1.0.0](LICENSE.md)**:

- ✅ privat nutzen, ändern, weitergeben, für Hobby, Bildung, Forschung und gemeinnützige Zwecke
- ✅ Bedingung: der Hinweis auf den Ersteller (`Required Notice` in [LICENSE.md](LICENSE.md)) muss bei jeder Weitergabe erhalten bleiben
- ❌ keine kommerzielle Nutzung (z. B. Verkauf, Beilage zu verkaufter Hardware, Einbau in kommerzielle Produkte)

Für eine kommerzielle Nutzung bitte vorher den Ersteller fragen. Übernommene Teile von Dritten behalten ihre
eigene Lizenz (siehe [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)).
