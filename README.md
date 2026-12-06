# Spectre Clicker

Zeichnet Mausbewegungen, Klicks (links, rechts, mittel, Seitentasten) und das Mausrad auf und spielt den Lauf 1:1 im Original-Timing wieder ab.

## Bedienung

| Button | Funktion |
|---|---|
| ● Record | Aufnahme starten (überschreibt nach Rückfrage einen vorhandenen Lauf) |
| ■ Stop | Aufnahme oder Wiedergabe beenden |
| ▶ Repeat | Lauf abspielen, *Wiederholungen* mal (0 = endlos) |

**Notstopp: `Strg + Alt + Q`.** Diese Kombination funktioniert immer, auch wenn das Fenster minimiert ist. Ist die Kombination schon von einem anderen Programm belegt, bleibt Repeat aus Sicherheitsgründen deaktiviert.

Klicks auf das Programmfenster selbst (z. B. auf Stop) werden nicht mit aufgezeichnet.

## Sicherheit und Datenschutz

- Keine Admin-Rechte nötig, kein Netzwerkzugriff, keine Telemetrie.
- Es werden **keine Tastatureingaben** aufgezeichnet, nur die Notstopp-Kombination wird als Hotkey registriert.
- Der Lauf liegt nur im Arbeitsspeicher. Beim Schließen ist er weg, es wird nichts auf die Festplatte geschrieben.
- Aufnahmelimit: 2 Mio. Ereignisse (über 30 Minuten), damit der Speicherverbrauch begrenzt bleibt.
- Windows-Einschränkung: In Fenstern, die als Administrator laufen, funktioniert die Wiedergabe nicht (UIPI).

## Bauen

Voraussetzungen: .NET SDK 10 und für den Installer Inno Setup 6 (`winget install --id JRSoftware.InnoSetup -e`).

```powershell
.\build.ps1
```

Ergebnis: `publish\SpectreClicker.exe` (eigenständig, kein .NET auf dem Zielrechner nötig) und `dist\Spectre-Clicker-Setup-1.0.0.exe`.

## Installation / Deinstallation

Das Setup installiert pro Benutzer nach `%LocalAppData%\Programs\Spectre Clicker` und legt einen Startmenü-Eintrag an (Desktop-Verknüpfung optional). Die Deinstallation über *Einstellungen → Apps → Installierte Apps* entfernt Programmordner, Verknüpfungen und den Uninstall-Eintrag vollständig. Das Programm selbst legt keine Dateien oder Registry-Einträge an.

Das Icon wird mit `tools\make-icon.ps1` erzeugt.
