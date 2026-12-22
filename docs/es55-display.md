# Ocypus Sigma ES55 (5,5", 960 x 480) – Alpha

ASCT Mini kann Bilder an das ES55 schicken. Status: **Alpha, noch nicht an echter Hardware getestet.**
Dass das ES55 dieses Protokoll spricht (HONGTAI/TXW818, USB-Hersteller-ID `33C3`, COM-Port, JPEG-Vollbilder), ist eine
Annahme. Getestet ist nur gegen ein simuliertes Display.

## Zuerst prüfen

1. **Ocypus Display** ganz beenden (auch im Tray), der COM-Port lässt sich nur einmal öffnen.
2. Geräte-Manager → Anschlüsse (COM & LPT) → Eigenschaften → Details → Hardware-IDs: Steht dort `VID_33C3`, passt die Annahme.
   Fehlt ein COM-Port mit dieser ID, funktioniert die Alpha mit diesem Display nicht.

## ASCT Mini

1. **Display 1 / 2 → Anschluss**: Der Port steht als `COMx (ES55)` in der Liste. Das Protokoll `Automatisch` reicht.
2. **Ausrichtung → Quer**, wenn das Display liegt (beim ersten Start schon so eingestellt).
3. **Layout**: flexibel in 960 x 480 (Standard) oder das 3,5"-Bild hochskaliert (720 x 480, Rand links und rechts schwarz).

## Wenn etwas nicht stimmt

Im Menü **ES55 (Alpha)** gibt es zwei Schalter; es steht beim jeweiligen Display.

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

Protokollangaben aus [serial-lcd-panel-client](https://github.com/dinoyoshi/serial-lcd-panel-client),
[EOne-Screen](https://github.com/knec14-sketch/EOne-Screen), [Ocypus-muzik-ekrani](https://github.com/bekirakcagoz/Ocypus-muzik-ekrani)
und [hongtai-panel](https://github.com/kechie/hongtai-panel); der Code ist selbst geschrieben.

## Offen

- USB-ID, Modell und Firmware des ES55
- Bilder mit oder ohne Längen-Header
- Wirkt der Helligkeitsbefehl (`03`)?
