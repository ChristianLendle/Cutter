# Schritt 0 – Fundament: Testinfrastruktur, Testmodus, Umbenennung in Cutter

Stand: 27.11.2026 · Status: abgestimmt, Umsetzung noch nicht begonnen

## Ziel und Einordnung

Cutter basiert auf SnipSnip 1.6.0 (Nils Kleinert, MIT) und soll in sieben Schritten erweitert werden
(Tastenkombinationen, Galerie, Schrittaufzeichnung, PDF-Anleitung, Ganzseiten-Screenshot, Texterkennung/Anheften,
Hilfe/Tour/Installer). Das Repo hat heute **keine Tests**; die CI baut nur und rendert die Oberflächen.

Schritt 0 schafft das Fundament, bevor neue Funktionen kommen:

1. Git-Historie bereinigen, damit PRs gegen `ChristianLendle/Cutter` und Updates von Nils funktionieren.
2. Testprojekte für drei Ebenen (Unit, Komponenten, End-to-End) und CI, die sie ausführt.
3. Ein Testmodus, der echte Einstellungen, Registry und laufende Instanzen nie berührt.
4. Umbenennung SnipSnip → Cutter inkl. einmaliger Übernahme vorhandener Einstellungen.

Jeder spätere Schritt (1–7) bekommt eine eigene Spezifikation und bringt seine Tests selbst mit.
**Nicht** Teil von Schritt 0: flächendeckende Tests für den vorhandenen SnipSnip-Code, Logo, neue Funktionen.

## Vorbedingung

Christian prüft, dass das **unveränderte SnipSnip 1.6.0** (Release-ZIP, `SnipSnip.exe`, Pause drücken) auf seinem
Laptop stabil läuft. Läuft es nicht, wird die Planung neu bewertet, bevor Code entsteht.

## 1. Git-Bereinigung

Befund: Das lokale `main` besteht aus einem einzigen Commit `d698a83 „Push: Cutter (SnipSnap)“`. Er ist inhaltlich
identisch mit `upstream/main` = `d528554`, hat aber **keine gemeinsame Historie** damit. Die Remotes weichen von
der Übergabe ab (`upstream` zeigt auf `ChristianLendle/Cutter`).

Entscheidung:
- Lokales `main` auf `d528554` (GitHub-Stand mit Nils' Historie) setzen; der Einzel-Commit wird verworfen.
- Remotes: `origin` = `https://github.com/ChristianLendle/Cutter.git`, `upstream` = `https://github.com/nils-kt/SnipSnip.git`.
- Schritt 0 läuft auf einem eigenen Branch mit einem PR.

## 2. Projektaufbau

```
Cutter.slnx                  neue Projektmappe (App + Tests)
Cutter.csproj                bisher SnipSnip.csproj; AssemblyName/Product = Cutter, RootNamespace bleibt SnipSnip
tests/Cutter.Tests/          Unit- und Komponententests (xUnit), schnell
tests/Cutter.E2E/            End-to-End-Tests (xUnit + FlaUI.UIA3), startet die gebaute Cutter.exe
tools/test.ps1               lokales Testskript
```

- Die App bleibt im Wurzelordner, damit Merges mit Nils' Updates klein bleiben (Ansatz A; keine Aufteilung in
  Bibliotheken). Ob neue Logik späterer Schritte in eine eigene Bibliothek gehört, entscheidet die jeweilige Spezifikation.
- `Cutter.csproj` erhält `<Compile Remove="tests/**" />` (und entsprechend für `Page`/`None`), weil das SDK
  sonst den Testcode mitkompiliert.
- `InternalsVisibleTo("Cutter.Tests")` für Zugriff auf interne Klassen.
- Komponententests laufen über einen eigenen kleinen `WpfHost`: ein STA-Thread mit Dispatcher und der echten
  `App` (Ressourcen aus `App.xaml`), da WPF nur eine Application pro Prozess erlaubt. Kein Zusatzpaket.
- E2E nutzt `FlaUI.Core` (Tastatur/Maus per `SendInput`, Screenshots); Fenster werden per Win32 (`EnumWindows`) gefunden.
- Der C#-Namespace `SnipSnip` bleibt in allen Dateien unverändert.

## 3. Testmodus und Nahtstellen

Der Testmodus ist aktiv, wenn die Umgebungsvariable **`CUTTER_DATA_DIR`** gesetzt ist. Er wird zentral in
`AppInfo` ausgewertet. Es gibt genau drei Nahtstellen:

| Nahtstelle | Normalbetrieb | Testmodus |
|---|---|---|
| Pfade | `%APPDATA%\Cutter`, `%LOCALAPPDATA%\Cutter`, `Bilder\Cutter`, `Videos\Cutter` | `<CUTTER_DATA_DIR>\roaming`, `\local`, `\pictures`, `\videos` |
| Registry (Schreiben/Lesen eigener Werte) | `HKCU\<Pfad>` | `HKCU\Software\Cutter.Test\<Pfad>` |
| Einzelinstanz (Mutex, Signal-Event) | `Cutter.SingleInstance.v1`, `Cutter.Signal.v1` | Namen + Suffix aus dem Testordner (Hash) |

- **`AppInfo`** (neu, `Core/AppInfo.cs`): Produktname „Cutter“, alle Ordner, Autostart-Name, Mutex-/Signal-Namen,
  `IsTestMode`. Alle bisherigen Fundstellen (`AppSettings.DataDir`, `FFmpeg`-Ordner, Standard-Bilder-/Videoordner,
  `ImageUtil`, Mutex in `App.xaml.cs`) lesen von dort.
- **`UserRegistry`** (neu): kleiner Helfer zum Öffnen/Anlegen von HKCU-Schlüsseln, im Testmodus umgelenkt.
  Wird von Autostart und Dateizuordnung genutzt, ab Schritt 1 auch für `PrintScreenKeyForSnippingEnabled`.
- **Absturz-Log:** Im Testmodus schreibt Cutter unbehandelte Ausnahmen (Dispatcher, AppDomain, Tasks) nach
  `<CUTTER_DATA_DIR>\crash.log` und zeigt **kein** Meldungsfenster, das einen Test blockieren würde.
  Im Normalbetrieb bleibt das bisherige Verhalten.
- Sonst wird im Bestand nichts umgebaut.

## 4. Umbenennung SnipSnip → Cutter

Befund: 183 Vorkommen in 61 Dateien, überwiegend Namespace-Deklarationen.

**Umgestellt (über `AppInfo` oder direkt):**
- EXE `Cutter.exe`, Produktname, Fenstertitel („Cutter – Einstellungen“ usw.), Tray-Text, Meldungen, Toasts.
- Datenordner `%APPDATA%\Cutter`, `%LOCALAPPDATA%\Cutter` (FFmpeg), `Bilder\Cutter`, `Videos\Cutter`.
- Dateinamen `Cutter_yyyy-MM-dd_HH-mm-ss.<ext>`.
- Mutex, Signal-Event, Hotkey-Fensterklasse, Thread-Namen, User-Agent `Cutter/<version>`.
- Autostart-Wert „Cutter“ unter `…\CurrentVersion\Run`.
- MCP-Servername und -Beschreibungen.
- README (SnipSnip als Basis genannt), Release-ZIP-Namen, Release-Titel, CI-Pfade.
- LICENSE: Nils' Copyright-Zeile bleibt, Zeile für Christian Lendle kommt dazu.

**Bleibt bewusst:**
- C#-Namespace `SnipSnip`.
- Projektdatei-Endung `.snipsnip` (vorhandene Studio-Projekte bleiben öffnbar); sie wird mit der neuen ProgID
  `Cutter.Project` („Cutter-Projekt“) verknüpft.
- Logo/Icon (spätere, optionale Aufgabe).

**Einmalige Übernahme beim Start** (`SettingsMigration`; im Testmodus ist die Quelle `<CUTTER_DATA_DIR>\legacy`
statt `%APPDATA%\SnipSnip`):
- Existiert `%APPDATA%\Cutter` noch nicht, aber `%APPDATA%\SnipSnip`, wird dessen gesamter Inhalt kopiert
  (u. a. `settings.json` mit Studio-Vorlagen, `uploads.json`). Ein bestehender Cutter-Ordner wird nie überschrieben.
  Der alte Ordner bleibt unangetastet.
- In übernommenen Einstellungen werden Standardordner, die auf `…\SnipSnip` zeigen, auf `…\Cutter` umgestellt –
  **aber nur, wenn der alte Ordner fehlt oder leer ist**. Liegen dort schon Bilder oder Studio-Projekte, bleibt der
  alte Ordner eingestellt, damit nichts „verschwindet“. Vom Nutzer gewählte andere Ordner bleiben immer.
- Ein vorhandener Autostart-Wert „SnipSnip“ wird entfernt und – falls Autostart aktiv war – als „Cutter“ neu gesetzt.
- Fehler bei der Übernahme (fehlende/kaputte Quelle, Zugriffsfehler) führen zu Standardwerten, nie zum Absturz.
- Hinweis: Laufen SnipSnip und Cutter gleichzeitig, kollidiert die Pause-Taste; Cutter zeigt wie bisher „Kürzel belegt“.

## 5. Testumfang von Schritt 0

### Unit-Tests (`Cutter.Tests`)
- `AppInfo`: Testmodus lenkt alle Pfade unter `CUTTER_DATA_DIR`; Normalbetrieb ergibt die Cutter-Ordner.
- `SettingsMigration`: kopiert bei fehlendem Ziel; überschreibt nie ein vorhandenes Ziel; zweiter Lauf tut nichts;
  kaputte/fehlende Quelle → keine Ausnahme; Standardordner werden umgestellt, eigene Ordner bleiben.
- `AppSettings`: fehlende oder kaputte `settings.json` → Standardwerte; Speichern + Laden ergibt gleiche Werte;
  `Clone` ist unabhängig.
- `UploadHistory`: neuester Eintrag zuerst, höchstens 500 Einträge.
- `HotkeyText.Describe`: deutsche Namen (`Pause`, `Druck`, `Strg + Umschalt + S`, Ziffern, `Bild ↑`).
- `UserRegistry`/`Autostart`: schreibt im Testmodus nur unter `Software\Cutter.Test`; ersetzt „SnipSnip“ durch
  „Cutter“; Entfernen funktioniert. Tests räumen ihren Testschlüssel auf.

### Komponententests (`Cutter.Tests`, STA)
- `EditorWindow` mit Testbild: `RenderImage()` ohne Markierungen = gleiches Bild, gleiche Größe;
  eine Schwärzung verändert genau den markierten Bereich; Rückgängig stellt den Ausgangszustand her.
  (Für den Zugriff auf Werkzeuge/Annotationen ggf. interne Testzugänge, keine Umbauten.)
- `SettingsWindow`: öffnen, einen Wert ändern, speichern → `settings.json` im Testordner enthält den Wert.

### End-to-End (`Cutter.E2E`, FlaUI, echte `Cutter.exe` im Testmodus)
Vorbereitung je Test: frischer Testordner, `settings.json` mit Test-Kürzel (z. B. Strg + Alt + F12), damit ein
laufendes echtes Cutter (Pause) nicht stört. Jeder Test hat ein hartes Zeitlimit; danach wird der Prozess
in jedem Fall beendet (auch bei Fehlschlag).

1. Start mit `--tray`; Test-Kürzel per `SendInput` → Auswahl-Overlay erscheint binnen 3 s.
2. Esc schließt das Overlay binnen 2 s; Rechtsklick ebenso; danach ist kein Vollbildfenster mehr offen.
3. Rechteck aufziehen → Editor öffnet sich; Editor schließen → Prozess läuft weiter, kein Hänger.
4. Zweiter Start beendet sich sofort; erste Instanz läuft weiter.
5. Hänger-Wächter in allen Tests: Jedes sichtbare Cutter-Fenster muss binnen 2 s auf `WM_NULL` antworten
   (`SendMessageTimeout`; `Process.Responding` taugt für eine Tray-App ohne Hauptfenster nicht). Sonst schlägt der
   Test mit Screenshot fehl. Zusätzlich bricht `dotnet test --blame-hang-timeout 3m` einen hängenden Testlauf ab.
   Startbereitschaft meldet Cutter im Testmodus über `<CUTTER_DATA_DIR>\ready.txt` (`hotkey-ok`/`hotkey-failed`).
6. Nach jedem Test muss `crash.log` fehlen oder leer sein.

Bei Fehlschlag werden Screenshot und `crash.log` als Testanhang abgelegt.

## 6. CI und Release

`ci.yml` (PR, Push auf `main`, windows-latest, Zeitlimit 20 min):
1. `dotnet build Cutter.slnx -c Release`
2. `dotnet test tests/Cutter.Tests` (TRX-Ergebnis)
3. `dotnet test tests/Cutter.E2E` gegen die gebaute `Cutter.exe`
4. `Cutter.exe --render-docs <ordner>` wie bisher
5. Artefakte: **`Cutter-PR-<nr>.zip` (lauffähige EXE zum Testen)**, Testergebnisse, gerenderte Oberflächen,
   bei Fehlschlag E2E-Screenshots und `crash.log`.

Jeder fehlgeschlagene Test macht den PR rot.

`release.yml`: `dotnet publish Cutter.csproj` (explizit, da im Wurzelordner jetzt auch `Cutter.slnx` liegt);
vorher `dotnet test tests/Cutter.Tests`; ZIPs `Cutter-<version>-win-x64.zip`, `…-win-arm64.zip`,
`…-win-x64-requires-dotnet10.zip`; Release-Titel „Cutter <version>“.

## 7. Lokales Arbeiten

- .NET 10 SDK per `winget install Microsoft.DotNet.SDK.10` (lokal ist bisher nur .NET 8 installiert).
- `tools/test.ps1`: ohne Parameter Unit- + Komponententests; `-E2E` zusätzlich End-to-End.
  E2E bewegt echt Maus und Tastatur – währenddessen nicht am Rechner arbeiten.

## 8. Umsetzung und Abnahme

Ein Branch, ein PR, drei Phasen (je Aufgabe ein Commit, Details im Umsetzungsplan
`docs/superpowers/plans/2026-11-27-schritt-0-fundament.md`):
1. Git bereinigen, Testprojekte, `Cutter.slnx`, CI-Erweiterung (noch ohne Umbenennung, erste Unit-Tests auf Bestand).
2. Testmodus (`AppInfo`, `UserRegistry`, Absturz-Log) + Komponenten- und E2E-Tests.
3. Umbenennung in Cutter + `SettingsMigration` + zugehörige Tests, README, LICENSE, Release-Workflow.

Schritt 0 ist fertig, wenn:
- die CI grün ist,
- die gerenderten Oberflächen angesehen wurden,
- Christian die EXE aus dem PR-Artefakt getestet hat: Start, Pause-Taste, Esc, Editor, alte SnipSnip-Einstellungen übernommen.

Erst danach beginnt Schritt 1 (mehrere Tastenkombinationen).

## Risiken

- **E2E auf GitHub-Runnern:** Globale Kürzel und `SendInput` brauchen eine interaktive Sitzung; die
  windows-latest-Runner haben eine. Falls E2E dort instabil ist, wird zuerst die Ursache untersucht; als
  Notlösung kann der E2E-Job vorübergehend als nicht blockierend markiert werden – nur nach Rücksprache.
- **Merges mit Nils:** Die Umbenennung berührt viele Dateien (Strings). Durch den unveränderten Namespace und
  `AppInfo` bleibt der Konfliktumfang begrenzt.
