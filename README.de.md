# Spectre Clicker

[English](README.md) | **Deutsch**

Zeichnet Mausbewegungen, Klicks (links, rechts, mittel, Seitentasten) und das Mausrad auf und spielt den Lauf 1:1 im Original-Timing wieder ab.

Die Programmoberfläche ist auf Englisch.

## Download

1. Das [neueste Release](https://github.com/matluck/spectre-clicker/releases/latest) öffnen und `Spectre-Clicker-Setup-x.y.z.exe` herunterladen.
2. Optional: Die SHA-256-Prüfsumme der Datei mit `SHA256SUMS.txt` aus demselben Release vergleichen:
   ```powershell
   Get-FileHash .\Spectre-Clicker-Setup-1.0.0.exe -Algorithm SHA256
   ```
3. Das Setup ausführen. Es braucht keine Admin-Rechte. Die Datei ist nicht signiert, daher kann Windows SmartScreen beim ersten Start warnen: *Weitere Informationen → Trotzdem ausführen*.

Voraussetzung: Windows 10 oder 11 (64 Bit). Die Releases werden von GitHub Actions aus genau diesem Quellcode gebaut (siehe `.github/workflows/build.yml`).

## Bedienung

| Button | Funktion |
|---|---|
| ● Record | Aufnahme starten (fragt nach, bevor ein vorhandener Lauf überschrieben wird) |
| ■ Stop | Aufnahme oder Wiedergabe beenden |
| ▶ Repeat | Lauf so oft abspielen, wie bei *Repeats* eingestellt (∞ = endlos) |

**Notstopp: `Strg + Alt + Q`** (im Programm als `Ctrl + Alt + Q` angezeigt). Funktioniert jederzeit, auch wenn das Fenster minimiert ist. Ist die Kombination schon von einem anderen Programm belegt, bleibt Repeat aus Sicherheitsgründen deaktiviert.

Klicks auf das Programmfenster selbst (z. B. auf Stop) werden nicht aufgezeichnet.

Für eine Endlosschleife *Repeats* auf ∞ stellen. Die Pause zwischen der letzten Aktion und dem Klick auf Stop bleibt als Pause zwischen den Durchläufen erhalten. Jeder Durchlauf beginnt an der Mausposition, an der die Aufnahme gestartet wurde.

## Sicherheit und Datenschutz

- Keine Admin-Rechte, kein Netzwerkzugriff, keine Telemetrie.
- **Es werden keine Tastatureingaben aufgezeichnet.** Nur die Notstopp-Kombination ist als Hotkey registriert.
- Der Lauf liegt nur im Arbeitsspeicher. Beim Schließen ist er weg, es wird nichts auf die Festplatte geschrieben.
- Windows-Bibliotheken werden nur aus System32 geladen.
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

## Verantwortungsvolle Nutzung

Spectre Clicker nur auf dem eigenen Computer und für eigene Aufgaben verwenden. Automatisierte Eingaben können gegen die Nutzungsbedingungen mancher Spiele oder Online-Dienste verstoßen, deshalb vorher die Regeln prüfen. Die Wiedergabe im Blick behalten und an `Strg + Alt + Q` denken.

## Lizenz

[MIT](LICENSE). Bereitgestellt ohne Gewährleistung. Rechtlich verbindlich ist der englische Lizenztext.
