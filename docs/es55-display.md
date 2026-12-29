# Ocypus Sigma ES55 (5,5", 960 x 480) – Alpha

ASCT Mini kann Bilder an das ES55 schicken. Status: **Alpha**. Windows erkennt ein echtes ES55 unter
`USB\VID_33C3&PID_7789`, die Bildausgabe ist bisher nur gegen ein simuliertes Display getestet. Das Protokoll selbst ist gesichert: Zwei unabhängige Projekte für das ES55
([ocypus-screen](https://github.com/bobtale/ocypus-screen), [unraid-ocypus-es55-display](https://github.com/sebaestabien/unraid-ocypus-es55-display))
nennen dieselbe USB-ID `33C3:7789` und dieselbe Übertragung (COM-Port, JPEG-Vollbilder mit Längen-Header und Prüfsumme).

## Zuerst prüfen

1. **Ocypus Display** ganz beenden (auch im Tray), der COM-Port lässt sich nur einmal öffnen.
2. Geräte-Manager → Anschlüsse (COM & LPT) → Eigenschaften → Details → Hardware-IDs: Dort sollte
   `VID_33C3&PID_7789` stehen. Fehlt ein COM-Port mit dieser ID, funktioniert die Alpha mit diesem Display nicht.

## ASCT Mini

1. **Display 1 / 2 → Anschluss**: Der Port steht als `COMx (ES55)` in der Liste. Das Protokoll `Automatisch` reicht.
2. Beim ersten Auswählen steht es auf **Hochkant** (480 x 960, z. B. rechts neben dem Bildschirm) und **Ansicht → Alles**:
   Schiff, Spieler und darunter Standort, Quantum-Ziel, Mission, FPS, Server-FPS und Ping. Diese unteren Werte kommen nur
   mit Star Citizen 5.0, FPS und Ping nur mit eingeschalteter Option „Debug Info“. Steht das Bild auf dem Kopf: **Um 180° drehen**.
   Liegt das Display: **Ausrichtung → Quer**.
3. **Layout**: flexibel in 960 x 480 (Standard) oder das 3,5"-Bild hochskaliert (720 x 480, Rand links und rechts schwarz).

## Wenn etwas nicht stimmt

Schalter dafür stehen im Menü **ES55 (Alpha)**; es steht beim jeweiligen Display.

| Beobachtung | Versuch |
| --- | --- |
| Bild schwarz oder gestört | `Bilder mit Längen-Header` und `Bilder ohne Längen-Header` durchprobieren. Automatisch heißt: mit Header ab Firmware über 2.8. |
| Helligkeit ändert nichts | `Helligkeit im Bild abdunkeln` |
| „Keine Antwort auf die ES55-Abfrage“ | Ocypus Display beenden, Anschluss prüfen. Ohne gültige Antwort wird nie ein Bild gesendet. |

Für die Rückmeldung hilft die Statuszeile im Menü: Sie nennt Modell, Auflösung, Firmware und ob mit Header gesendet wird.

## Technik

`src/Shared/Display/Es55SerialSession.cs`

- 2.000.000 Baud, 8N1, DTR und RTS an. Befehl: `55 AA | Länge (2) | Befehl | Daten | Bytesumme (2)`, Little Endian.
- Start: `FF D9 FF D9 00 00 00 00`, dann Info-Abfrage (`06`). Modell, Auflösung und Firmware kommen als JSON.
- Ein eigener Thread sendet alles nacheinander: neue Bilder sofort (höchstens 25/s), das letzte Bild sonst alle 0,75 s
  noch einmal, den Live-Befehl (`11`) alle 1,5 s und nur zwischen zwei Bildern. Verwandte Displays fallen etwa 3 s nach
  dem letzten Bild auf ihr Startbild zurück.
- JPEG: Baseline, 4:2:0, höchstens 80 KB; die Qualität sinkt, bis es passt.
- Befehl `0C` startet ein Firmware-Update und wird nie gesendet.
- Kleine SPI-Modelle der Familie (RGB565 statt JPEG) werden erkannt und abgelehnt.

## Quellen und Lizenzen

Die Protokollangaben stammen aus diesen Projekten. Sie dienten nur zum Nachschlagen; der Code hier ist selbst
geschrieben und enthält keine Dateien oder Codeteile daraus. Danke an alle Autoren.

| Projekt | Lizenz | Urheber |
| --- | --- | --- |
| [bobtale/ocypus-screen](https://github.com/bobtale/ocypus-screen) | MIT | © 2026 BobTale |
| [sebaestabien/unraid-ocypus-es55-display](https://github.com/sebaestabien/unraid-ocypus-es55-display) | MIT | © 2026 Unraid Ocypus ES55 Contributors |
| [dinoyoshi/serial-lcd-panel-client](https://github.com/dinoyoshi/serial-lcd-panel-client) | MIT | © 2026 dinoyoshi |
| [bekirakcagoz/Ocypus-muzik-ekrani](https://github.com/bekirakcagoz/Ocypus-muzik-ekrani) | MIT | © 2026 Müzik Ekranı contributors |
| [Z3r02faq/SigmaWallpaperBridge](https://github.com/Z3r02faq/SigmaWallpaperBridge) | MIT | © 2026 Z3r02faq |
| [knec14-sketch/EOne-Screen](https://github.com/knec14-sketch/EOne-Screen) | CC BY-NC-SA 4.0 | © 2026 EOne |
| [syntensa/libre-panel](https://github.com/syntensa/libre-panel) | GPL-3.0-or-later | syntensa |
| [kechie/hongtai-panel](https://github.com/kechie/hongtai-panel) | keine Lizenz angegeben | kechie |

## Offen

- Bildausgabe am echten Display, Modell und Firmware des ES55 (die USB-ID ist bestätigt)
- Wirkt der Helligkeitsbefehl (`03`)? Ein ES55-Projekt benutzt ihn, das andere dunkelt das Bild ab.
