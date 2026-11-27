# Schritt 0 – Fundament: Umsetzungsplan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Cutter (Fork von SnipSnip 1.6.0) bekommt Testprojekte für drei Ebenen, eine CI, die sie ausführt, einen Testmodus, der echte Nutzerdaten nie berührt, und heißt danach überall sichtbar „Cutter“.

**Architecture:** Die WPF-App bleibt ein einziges Projekt im Repo-Wurzelordner (Namespace `SnipSnip` bleibt). Eine neue statische Klasse `AppInfo` bündelt Produktname, Ordner und Instanz-Namen; die Umgebungsvariable `CUTTER_DATA_DIR` schaltet den Testmodus (Pfade, Registry, Mutex umgelenkt). `tests/Cutter.Tests` (xUnit, inkl. WPF auf eigenem STA-Thread) referenziert die App direkt über `InternalsVisibleTo`; `tests/Cutter.E2E` startet die gebaute EXE als Blackbox und steuert sie per `SendInput` (FlaUI.Core).

**Tech Stack:** .NET 10 (`net10.0-windows`), WPF + WinForms, xUnit 2.9.3, FlaUI.Core, GitHub Actions (windows-latest).

**Spec:** `docs/superpowers/specs/2026-11-27-schritt-0-fundament-design.md`

## Global Constraints

- Ziel-Framework überall `net10.0-windows`; Build nur mit .NET 10 SDK.
- C#-Namespace bleibt `SnipSnip`; `ImplicitUsings` bleibt `disable` (WPF und WinForms kollidieren sonst).
- Testmodus genau dann, wenn `CUTTER_DATA_DIR` gesetzt ist (oder in Unit-Tests `AppInfo.TestRootOverride`).
- Testmodus-Pfade: `<root>\roaming`, `\local`, `\pictures`, `\videos`, `\legacy`, `\legacy-pictures`, `\legacy-videos`, `\crash.log`, `\ready.txt`.
- Registry im Testmodus: `HKCU\Software\Cutter.Test\<InstanceTag>\<Originalpfad>`.
- Projektdatei-Endung `.snipsnip` bleibt.
- LICENSE: Nils Kleinerts Copyright-Zeile bleibt unverändert.
- UI-Texte auf Deutsch; nach UI-Änderungen `--render-docs` ausführen.
- Keine Änderung darf ein Meldungsfenster im Testmodus auslösen, das einen Test blockiert.
- Commits enden mit `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- Push, PR und jede Aktion auf GitHub nur nach ausdrücklichem OK von Christian.
- Arbeitsverzeichnis: der Worktree `X:\Workspace\Cutter\.claude\worktrees\repo-refactor-tests-f6b67a` (Branch `claude/repo-refactor-tests-f6b67a`, basiert bereits auf `d528554`). Haupt-Checkout `X:\Workspace\Cutter` nur in Task 1 anfassen.

## Dateiübersicht

| Datei | Neu/Ändern | Verantwortung |
|---|---|---|
| `Cutter.slnx` | neu | Projektmappe (App + 2 Testprojekte) |
| `SnipSnip.csproj` → `Cutter.csproj` | ändern/umbenennen (T10) | App; `DefaultItemExcludes` für `tests/**`, `InternalsVisibleTo` |
| `Core/AppInfo.cs` | neu | Produktname, alle Ordner, Instanz-Namen, Testmodus |
| `Core/UserRegistry.cs` | neu | HKCU-Zugriff, im Testmodus umgelenkt |
| `Core/TestMode.cs` | neu | Absturz-Log und Bereit-Meldung (nur Testmodus) |
| `Core/SettingsMigration.cs` | neu (T11) | einmalige Übernahme SnipSnip → Cutter |
| `Core/Settings.cs`, `Core/Hotkey.cs`, `Core/FFmpeg.cs`, `Core/ImageUtil.cs` | ändern | Pfade/Namen über `AppInfo`, Autostart über `UserRegistry` |
| `App.xaml.cs` | ändern | Mutex/Signal/Absturz/Bereit/Migration/Dateizuordnung |
| `Editor/EditorWindow.Docs.cs` | ändern | `DocsUndo()` für Tests |
| `UI/SettingsWindow.xaml.cs` | ändern | `CollectSettings()` aus `Save_Click` herausgelöst |
| viele `.cs`/`.xaml` | ändern (T10) | sichtbarer Name „Cutter“ |
| `tests/Cutter.Tests/**` | neu | Unit- und Komponententests |
| `tests/Cutter.E2E/**` | neu | End-to-End-Tests |
| `tools/test.ps1` | neu | lokaler Testlauf |
| `.github/workflows/ci.yml`, `release.yml` | ändern | Tests, Test-EXE-Artefakt, Cutter-Namen |
| `README.md`, `LICENSE`, `docs/images/*` | ändern (T12) | Doku |

---

## Phase A – Arbeitsumgebung und Testgerüst

### Task 1: Arbeitsumgebung und Git bereinigen

Keine Codeänderung. Ergebnis: lokales `main` = `origin/main` = `d528554`, Remotes korrekt, .NET 10 SDK installiert, unveränderter Stand baut und rendert lokal.

**Files:** keine

- [ ] **Step 1: .NET 10 SDK installieren**

```powershell
winget install --id Microsoft.DotNet.SDK.10 -e
dotnet --list-sdks
```
Expected: eine Zeile `10.0.x [C:\Program Files\dotnet\sdk]`. Fragt Windows nach Adminrechten und Christian lehnt ab → anhalten und melden.

- [ ] **Step 2: Remotes korrigieren** (gelten für alle Worktrees desselben Repos)

```powershell
git remote set-url origin https://github.com/ChristianLendle/Cutter.git
git remote set-url upstream https://github.com/nils-kt/SnipSnip.git
git fetch origin
git fetch upstream
git rev-parse origin/main
```
Expected: `d528554a58a9fe1bf9540ebb58f9c58232d9c2e2`. Abweichung → anhalten und melden.

- [ ] **Step 3: Lokales `main` im Haupt-Checkout auf `origin/main` setzen**

```powershell
git -C X:/Workspace/Cutter status --porcelain
```
Expected: keine Ausgabe. Gibt es Ausgabe → anhalten, Christian fragen.

```powershell
git -C X:/Workspace/Cutter branch backup/lokaler-einzelcommit main
git -C X:/Workspace/Cutter reset --hard origin/main
git -C X:/Workspace/Cutter branch --set-upstream-to=origin/main main
git -C X:/Workspace/Cutter log --oneline -1
```
Expected: `d528554 Tonspuren in der Zeitleiste: …`. Der Sicherungs-Branch `backup/lokaler-einzelcommit` hält den alten Einzel-Commit.

- [ ] **Step 4: Arbeitsbranch prüfen**

```powershell
git merge-base --is-ancestor origin/main HEAD; "ancestor=$LASTEXITCODE"
```
Expected: `ancestor=0`.

- [ ] **Step 5: Ausgangsstand lokal bauen und rendern**

```powershell
dotnet build SnipSnip.csproj -c Release
$p = Start-Process bin/Release/net10.0-windows/SnipSnip.exe -ArgumentList '--render-docs', "$PWD/artifacts/docs-baseline" -PassThru -Wait
$p.ExitCode
```
Expected: Build ohne Fehler, ExitCode `0`, PNGs in `artifacts/docs-baseline` (Ordner ist in `.gitignore`).

---

### Task 2: Testgerüst mit ersten Unit-Tests

**Files:**
- Create: `Cutter.slnx`, `tests/Cutter.Tests/Cutter.Tests.csproj`, `tests/Cutter.Tests/AssemblyInfo.cs`, `tests/Cutter.Tests/HotkeyTextTests.cs`, `tests/Cutter.Tests/AppSettingsCloneTests.cs`, `tools/test.ps1`
- Modify: `SnipSnip.csproj`

**Interfaces:**
- Consumes: `SnipSnip.HotkeyText.Describe(int vk, int mods) : string`, `HotkeyText.ModsFromKeyboard(ModifierKeys) : int`, `AppSettings.Clone() : AppSettings` (alle vorhanden)
- Produces: Testprojekt `tests/Cutter.Tests` (Assembly `Cutter.Tests`), Lösung `Cutter.slnx`, Skript `tools/test.ps1`

- [ ] **Step 1: App-Projekt vorbereiten** – in `SnipSnip.csproj` in der ersten `PropertyGroup` nach `<NoWarn>…</NoWarn>` ergänzen:

```xml
    <!-- Testprojekte liegen unter tests/ und dürfen nicht in die App kompiliert werden -->
    <DefaultItemExcludes>$(DefaultItemExcludes);tests/**;artifacts/**</DefaultItemExcludes>
```
und vor `</Project>` eine neue `ItemGroup`:

```xml
  <ItemGroup>
    <InternalsVisibleTo Include="Cutter.Tests" />
  </ItemGroup>
```

- [ ] **Step 2: Testprojekt anlegen** – `tests/Cutter.Tests/Cutter.Tests.csproj`:

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
    <UseWindowsForms>true</UseWindowsForms>
    <Nullable>enable</Nullable>
    <ImplicitUsings>disable</ImplicitUsings>
    <IsPackable>false</IsPackable>
    <RootNamespace>Cutter.Tests</RootNamespace>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="..\..\SnipSnip.csproj" />
  </ItemGroup>

</Project>
```

```powershell
dotnet add tests/Cutter.Tests/Cutter.Tests.csproj package Microsoft.NET.Test.Sdk
dotnet add tests/Cutter.Tests/Cutter.Tests.csproj package xunit --version 2.9.3
dotnet add tests/Cutter.Tests/Cutter.Tests.csproj package xunit.runner.visualstudio
```
(Die beiden ohne `--version` holen die aktuelle stabile Version und tragen sie fest ein.)

`tests/Cutter.Tests/AssemblyInfo.cs`:

```csharp
// Tests verändern statische Zustände (Testordner, App.Settings) – deshalb nacheinander ausführen.
[assembly: Xunit.CollectionBehavior(DisableTestParallelization = true)]
```

- [ ] **Step 3: Projektmappe anlegen**

```powershell
dotnet new sln --format slnx -n Cutter
dotnet sln Cutter.slnx add SnipSnip.csproj
dotnet sln Cutter.slnx add tests/Cutter.Tests/Cutter.Tests.csproj --solution-folder tests
```

- [ ] **Step 4: Ersten Test schreiben** – `tests/Cutter.Tests/HotkeyTextTests.cs`:

```csharp
using System.Windows.Input;
using SnipSnip;
using Xunit;

namespace Cutter.Tests
{
    public class HotkeyTextTests
    {
        const int Alt = 0x1, Ctrl = 0x2, Shift = 0x4, Win = 0x8;

        [Theory]
        [InlineData(0x13, 0, "Pause")]
        [InlineData(0x2C, 0, "Druck")]
        [InlineData(0x53, Ctrl | Shift, "Strg + Umschalt + S")]
        [InlineData(0x31, Alt, "Alt + 1")]
        [InlineData(0x21, 0, "Bild ↑")]
        [InlineData(0x7B, Ctrl | Alt | Shift | Win, "Strg + Alt + Umschalt + Win + F12")]
        public void Describe_uses_german_key_names(int vk, int mods, string expected)
            => Assert.Equal(expected, HotkeyText.Describe(vk, mods));

        [Fact]
        public void ModsFromKeyboard_maps_wpf_modifiers()
            => Assert.Equal(Ctrl | Alt, HotkeyText.ModsFromKeyboard(ModifierKeys.Control | ModifierKeys.Alt));
    }
}
```

`tests/Cutter.Tests/AppSettingsCloneTests.cs`:

```csharp
using SnipSnip;
using Xunit;

namespace Cutter.Tests
{
    public class AppSettingsCloneTests
    {
        [Fact]
        public void Clone_is_a_deep_independent_copy()
        {
            var a = new AppSettings { HotkeyVk = 0x2C };
            a.StudioPresets["Vorlage"] = new StudioStyle();

            var b = a.Clone();
            b.HotkeyVk = 0x13;
            b.StudioPresets.Clear();

            Assert.Equal(0x2C, a.HotkeyVk);
            Assert.Single(a.StudioPresets);
        }
    }
}
```

- [ ] **Step 5: Tests laufen lassen**

```powershell
dotnet build Cutter.slnx
dotnet test tests/Cutter.Tests/Cutter.Tests.csproj --no-build
```
Expected: Build ok, 8 Tests PASS. Das sind Charakterisierungstests auf vorhandenem Code: Schlägt einer fehl (z. B. `Bild ↑` wegen Dateikodierung), **nicht den Test anpassen**, sondern anhalten und den Befund melden.

- [ ] **Step 6: Lokales Testskript** – `tools/test.ps1`:

```powershell
<#
  Lokaler Testlauf für Cutter.
  .\tools\test.ps1          Unit- und Komponententests
  .\tools\test.ps1 -E2E     zusätzlich End-to-End (steuert Maus und Tastatur!)
#>
param([switch]$E2E, [string]$Configuration = 'Debug')
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    dotnet build Cutter.slnx -c $Configuration
    if ($LASTEXITCODE -ne 0) { throw 'Build fehlgeschlagen' }
    dotnet test tests/Cutter.Tests/Cutter.Tests.csproj -c $Configuration --no-build --blame-hang-timeout 3m
    if ($LASTEXITCODE -ne 0) { throw 'Unit-/Komponententests fehlgeschlagen' }
} finally { Pop-Location }
```

```powershell
powershell -ExecutionPolicy Bypass -File tools/test.ps1
```
Expected: Build ok, 8 Tests PASS, Exit-Code 0.

- [ ] **Step 7: Commit**

```powershell
git add Cutter.slnx SnipSnip.csproj tests/Cutter.Tests tools/test.ps1
git commit -m "Testgerüst: Cutter.slnx, tests/Cutter.Tests und erste Unit-Tests" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 3: CI führt Tests aus und liefert eine Test-EXE

**Files:**
- Modify: `.github/workflows/ci.yml` (komplett ersetzen)

**Interfaces:**
- Consumes: `Cutter.slnx`, `tests/Cutter.Tests` aus Task 2
- Produces: Artefakte `test-results`, `docs-images`, `Cutter-PR-<nr>` (bzw. `Cutter-<branch>-<lauf>`)

- [ ] **Step 1: `ci.yml` ersetzen**

```yaml
name: CI

on:
  push:
    branches: [main]
  pull_request:
  workflow_dispatch:

permissions:
  contents: read

jobs:
  build:
    runs-on: windows-latest
    timeout-minutes: 20
    steps:
      - uses: actions/checkout@v4

      - uses: actions/setup-dotnet@v4
        with:
          dotnet-version: 10.0.x

      - name: Build
        run: dotnet build Cutter.slnx -c Release

      - name: Unit- und Komponententests
        run: >
          dotnet test tests/Cutter.Tests/Cutter.Tests.csproj -c Release --no-build
          --logger "trx;LogFileName=unit.trx" --results-directory artifacts/test-results
          --blame-hang-timeout 3m

      # Rendert die README-Bilder aus den echten UI-Komponenten (zusätzlicher Smoke-Test).
      - name: Render documentation images
        shell: pwsh
        run: |
          $out = Join-Path $PWD 'artifacts/docs'
          $p = Start-Process 'bin/Release/net10.0-windows/SnipSnip.exe' -ArgumentList '--render-docs', "`"$out`"" -PassThru
          if (-not $p.WaitForExit(180000)) { $p.Kill(); throw 'Rendering timed out' }
          if ($p.ExitCode -ne 0) {
            Get-Content (Join-Path $out 'render-error.txt') -ErrorAction SilentlyContinue
            throw "Rendering failed with exit code $($p.ExitCode)"
          }
          Get-ChildItem $out | Format-Table Name, Length

      # Eigenständige EXE (keine .NET-Installation nötig) zum Testen des PRs.
      - name: Publish test build
        run: >
          dotnet publish SnipSnip.csproj -c Release -r win-x64 --self-contained true
          -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none
          -o artifacts/build

      - uses: actions/upload-artifact@v4
        if: always()
        with:
          name: test-results
          path: artifacts/test-results
          if-no-files-found: ignore

      - uses: actions/upload-artifact@v4
        with:
          name: docs-images
          path: artifacts/docs

      - uses: actions/upload-artifact@v4
        with:
          name: ${{ github.event_name == 'pull_request' && format('Cutter-PR-{0}', github.event.pull_request.number) || format('Cutter-{0}-{1}', github.ref_name, github.run_number) }}
          path: artifacts/build
```

- [ ] **Step 2: YAML lokal auf Syntax prüfen**

```powershell
python -c "import sys,yaml; yaml.safe_load(open('.github/workflows/ci.yml',encoding='utf-8')); print('ok')"
```
Expected: `ok` (ist Python/PyYAML nicht vorhanden, Schritt überspringen und in Task 13 die CI-Ausführung abwarten).

- [ ] **Step 3: Publish-Befehl lokal prüfen**

```powershell
dotnet publish SnipSnip.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o artifacts/build
Get-ChildItem artifacts/build
```
Expected: `SnipSnip.exe` (rund 100+ MB) in `artifacts/build`, keine Fehler. Hinweis: `dotnet publish` mit expliziter `.csproj`, weil im Wurzelordner jetzt auch `Cutter.slnx` liegt.

- [ ] **Step 4: Commit**

```powershell
git add .github/workflows/ci.yml
git commit -m "CI: Tests ausführen, Testergebnisse und lauffähige Test-EXE als Artefakt" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

## Phase B – Testmodus und Nahtstellen

### Task 4: `AppInfo` – zentrale Namen, Ordner und Testmodus

**Files:**
- Create: `Core/AppInfo.cs`, `tests/Cutter.Tests/TestSupport/TestDataDir.cs`, `tests/Cutter.Tests/TestSupport/NormalMode.cs`, `tests/Cutter.Tests/TestSupport/TestModuleInit.cs`, `tests/Cutter.Tests/AppInfoTests.cs`
- Modify: `Core/Settings.cs:25-26,65-71`, `Core/FFmpeg.cs:25-26`, `Core/ImageUtil.cs:88,94-96`, Temp-Ordner in `App.xaml.cs:467`, `Mcp/McpServer.cs:538`, `Recording/ScreenRecorder.cs:326`, `Rendering/DocRenderer.cs:175,385`, `Studio/StudioExporter.cs:31`, `Studio/StudioWindow.xaml.cs:1472`, `Video/VideoExporter.cs:88,109`

**Interfaces:**
- Produces (alle `internal static` in `SnipSnip.AppInfo`):
  - `const string Name` (in Phase B noch `"SnipSnip"`, ab Task 10 `"Cutter"`), `const string LegacyName = "SnipSnip"`, `const string TestDirVariable = "CUTTER_DATA_DIR"`
  - `string? TestRootOverride { get; set; }`, `string? TestRoot`, `bool IsTestMode`
  - `string DataDir`, `LocalDataDir`, `DefaultPicturesDir`, `DefaultVideosDir`, `TempDir`
  - `string LegacyDataDir`, `LegacyDefaultPicturesDir`, `LegacyDefaultVideosDir`
  - `string InstanceTag`, `MutexName`, `SignalName`, `CrashLogPath`, `ReadyMarkerPath`
  - Testhilfen: `Cutter.Tests.TestSupport.TestDataDir` (`Root`, `IDisposable`), `NormalMode` (`IDisposable`)

- [ ] **Step 1: Testhilfen anlegen**

`tests/Cutter.Tests/TestSupport/TestModuleInit.cs`:

```csharp
using System;
using System.IO;
using System.Runtime.CompilerServices;

namespace Cutter.Tests.TestSupport
{
    internal static class TestModuleInit
    {
        /// <summary>Sicherheitsnetz: Die gesamte Testassembly läuft im Testmodus, auch wenn ein Test TestDataDir vergisst.</summary>
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Init()
        {
            string root = Path.Combine(Path.GetTempPath(), "Cutter.Tests", "_fallback_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            Environment.SetEnvironmentVariable("CUTTER_DATA_DIR", root);
        }
    }
}
```

`tests/Cutter.Tests/TestSupport/TestDataDir.cs`:

```csharp
using System;
using System.IO;
using SnipSnip;

namespace Cutter.Tests.TestSupport
{
    /// <summary>Frischer Testordner; schaltet AppInfo für die Dauer des Tests darauf um.</summary>
    public sealed class TestDataDir : IDisposable
    {
        readonly string? previous;
        public string Root { get; }

        public TestDataDir()
        {
            Root = Path.Combine(Path.GetTempPath(), "Cutter.Tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Root);
            previous = AppInfo.TestRootOverride;
            AppInfo.TestRootOverride = Root;
        }

        public void Dispose()
        {
            AppInfo.TestRootOverride = previous;
            try { Directory.Delete(Root, true); } catch { /* Aufräumen ist nicht kritisch */ }
        }
    }
}
```

`tests/Cutter.Tests/TestSupport/NormalMode.cs`:

```csharp
using System;
using SnipSnip;

namespace Cutter.Tests.TestSupport
{
    /// <summary>Simuliert den Normalbetrieb – NUR für reine Pfad-/Namensberechnungen, nie für Schreibzugriffe.</summary>
    public sealed class NormalMode : IDisposable
    {
        readonly string? env = Environment.GetEnvironmentVariable(AppInfo.TestDirVariable);
        readonly string? over = AppInfo.TestRootOverride;

        public NormalMode()
        {
            Environment.SetEnvironmentVariable(AppInfo.TestDirVariable, null);
            AppInfo.TestRootOverride = null;
        }

        public void Dispose()
        {
            Environment.SetEnvironmentVariable(AppInfo.TestDirVariable, env);
            AppInfo.TestRootOverride = over;
        }
    }
}
```

- [ ] **Step 2: Fehlschlagende Tests schreiben** – `tests/Cutter.Tests/AppInfoTests.cs`:

```csharp
using System;
using System.IO;
using Cutter.Tests.TestSupport;
using SnipSnip;
using Xunit;

namespace Cutter.Tests
{
    public class AppInfoTests
    {
        static string Folder(Environment.SpecialFolder f) => Environment.GetFolderPath(f);

        [Fact]
        public void TestMode_puts_all_folders_under_the_test_root()
        {
            using var t = new TestDataDir();
            Assert.True(AppInfo.IsTestMode);
            Assert.Equal(Path.Combine(t.Root, "roaming"), AppInfo.DataDir);
            Assert.Equal(Path.Combine(t.Root, "local"), AppInfo.LocalDataDir);
            Assert.Equal(Path.Combine(t.Root, "pictures"), AppInfo.DefaultPicturesDir);
            Assert.Equal(Path.Combine(t.Root, "videos"), AppInfo.DefaultVideosDir);
            Assert.Equal(Path.Combine(t.Root, "legacy"), AppInfo.LegacyDataDir);
            Assert.Equal(Path.Combine(t.Root, "legacy-pictures"), AppInfo.LegacyDefaultPicturesDir);
            Assert.Equal(Path.Combine(t.Root, "legacy-videos"), AppInfo.LegacyDefaultVideosDir);
            Assert.Equal(Path.Combine(t.Root, "crash.log"), AppInfo.CrashLogPath);
            Assert.Equal(Path.Combine(t.Root, "ready.txt"), AppInfo.ReadyMarkerPath);
        }

        [Fact]
        public void NormalMode_uses_the_user_folders_with_the_product_name()
        {
            using var n = new NormalMode();
            Assert.False(AppInfo.IsTestMode);
            Assert.Equal(Path.Combine(Folder(Environment.SpecialFolder.ApplicationData), AppInfo.Name), AppInfo.DataDir);
            Assert.Equal(Path.Combine(Folder(Environment.SpecialFolder.LocalApplicationData), AppInfo.Name), AppInfo.LocalDataDir);
            Assert.Equal(Path.Combine(Folder(Environment.SpecialFolder.MyPictures), AppInfo.Name), AppInfo.DefaultPicturesDir);
            Assert.Equal(Path.Combine(Folder(Environment.SpecialFolder.MyVideos), AppInfo.Name), AppInfo.DefaultVideosDir);
            Assert.Equal(Path.Combine(Folder(Environment.SpecialFolder.ApplicationData), AppInfo.LegacyName), AppInfo.LegacyDataDir);
            Assert.Equal(Path.Combine(Path.GetTempPath(), AppInfo.Name), AppInfo.TempDir);
        }

        [Fact]
        public void Settings_and_ffmpeg_defaults_follow_AppInfo()
        {
            using var t = new TestDataDir();
            var s = new AppSettings();
            Assert.Equal(AppInfo.DefaultPicturesDir, s.SaveFolder);
            Assert.Equal(AppInfo.DefaultVideosDir, s.VideoFolder);
            Assert.Equal(AppInfo.DataDir, AppSettings.DataDir);
            Assert.Equal(Path.Combine(t.Root, "local", "ffmpeg"), FFmpeg.ManagedDir);
        }

        [Fact]
        public void Default_file_name_starts_with_the_product_name()
            => Assert.StartsWith(AppInfo.Name + "_", ImageUtil.DefaultFileName("png"));

        [Fact]
        public void Instance_names_are_plain_in_normal_mode()
        {
            using var n = new NormalMode();
            Assert.Equal(AppInfo.Name + ".SingleInstance.v1", AppInfo.MutexName);
            Assert.Equal(AppInfo.Name + ".Signal.v1", AppInfo.SignalName);
            Assert.Equal("", AppInfo.InstanceTag);
        }

        [Fact]
        public void Instance_names_differ_per_test_root()
        {
            string a, b;
            using (new TestDataDir()) a = AppInfo.MutexName;
            using (new TestDataDir()) b = AppInfo.MutexName;
            Assert.StartsWith(AppInfo.Name + ".SingleInstance.v1.", a);
            Assert.NotEqual(a, b);
        }
    }
}
```

- [ ] **Step 3: Test ausführen, Fehlschlag prüfen**

```powershell
dotnet build Cutter.slnx
```
Expected: Build FAIL mit `CS0103`/`CS0246` „AppInfo“ nicht gefunden.

- [ ] **Step 4: `Core/AppInfo.cs` anlegen**

```csharp
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace SnipSnip
{
    /// <summary>
    /// Produktname, Ordner und Instanz-Namen an einer Stelle.
    /// Ist die Umgebungsvariable CUTTER_DATA_DIR gesetzt, läuft die App im Testmodus:
    /// Alle Daten liegen dann unter diesem Ordner, echte Einstellungen bleiben unberührt.
    /// </summary>
    internal static class AppInfo
    {
        public const string Name = "SnipSnip";        // ab Task 10: "Cutter"
        public const string LegacyName = "SnipSnip";
        public const string TestDirVariable = "CUTTER_DATA_DIR";

        /// <summary>Nur für Unit-Tests: hat Vorrang vor der Umgebungsvariable.</summary>
        internal static string? TestRootOverride { get; set; }

        public static string? TestRoot
        {
            get
            {
                string? v = TestRootOverride ?? Environment.GetEnvironmentVariable(TestDirVariable);
                return string.IsNullOrWhiteSpace(v) ? null : Path.GetFullPath(v);
            }
        }

        public static bool IsTestMode => TestRoot != null;

        static string Folder(Environment.SpecialFolder f) => Environment.GetFolderPath(f);
        static string InTest(string sub) => Path.Combine(TestRoot ?? throw new InvalidOperationException("Nur im Testmodus verfügbar."), sub);

        // ---- Ordner
        public static string DataDir => IsTestMode ? InTest("roaming") : Path.Combine(Folder(Environment.SpecialFolder.ApplicationData), Name);
        public static string LocalDataDir => IsTestMode ? InTest("local") : Path.Combine(Folder(Environment.SpecialFolder.LocalApplicationData), Name);
        public static string DefaultPicturesDir => IsTestMode ? InTest("pictures") : Path.Combine(Folder(Environment.SpecialFolder.MyPictures), Name);
        public static string DefaultVideosDir => IsTestMode ? InTest("videos") : Path.Combine(Folder(Environment.SpecialFolder.MyVideos), Name);
        public static string TempDir => Path.Combine(Path.GetTempPath(), Name);

        // ---- Altbestand (SnipSnip) für die einmalige Übernahme
        public static string LegacyDataDir => IsTestMode ? InTest("legacy") : Path.Combine(Folder(Environment.SpecialFolder.ApplicationData), LegacyName);
        public static string LegacyDefaultPicturesDir => IsTestMode ? InTest("legacy-pictures") : Path.Combine(Folder(Environment.SpecialFolder.MyPictures), LegacyName);
        public static string LegacyDefaultVideosDir => IsTestMode ? InTest("legacy-videos") : Path.Combine(Folder(Environment.SpecialFolder.MyVideos), LegacyName);

        // ---- Einzelinstanz: im Testmodus eindeutig pro Testordner, damit ein laufendes echtes Programm nicht stört
        public static string InstanceTag => IsTestMode ? Hash(TestRoot!.ToLowerInvariant()) : "";
        public static string MutexName => $"{Name}.SingleInstance.v1" + (IsTestMode ? "." + InstanceTag : "");
        public static string SignalName => $"{Name}.Signal.v1" + (IsTestMode ? "." + InstanceTag : "");

        // ---- Nur Testmodus
        public static string CrashLogPath => InTest("crash.log");
        public static string ReadyMarkerPath => InTest("ready.txt");

        static string Hash(string s) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s)))[..12];
    }
}
```

- [ ] **Step 5: Fundstellen auf `AppInfo` umstellen**

`Core/Settings.cs`:
```csharp
        public string SaveFolder { get; set; } = AppInfo.DefaultPicturesDir;
```
(ersetzt die zweizeilige Initialisierung mit `Path.Combine(...MyPictures), "SnipSnip")`)
```csharp
        public string VideoFolder { get; set; } = AppInfo.DefaultVideosDir;
```
```csharp
        public static string DataDir => AppInfo.DataDir;
```

`Core/FFmpeg.cs`:
```csharp
        public static string ManagedDir => Path.Combine(AppInfo.LocalDataDir, "ffmpeg");
```

`Core/ImageUtil.cs`:
```csharp
        public static string DefaultFileName(string ext) => $"{AppInfo.Name}_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.{ext}";
```
```csharp
            string folder = string.IsNullOrWhiteSpace(s.SaveFolder) ? AppInfo.DefaultPicturesDir : s.SaveFolder;
```

Temp-Ordner – an jeder dieser Stellen `Path.Combine(Path.GetTempPath(), "SnipSnip"` bzw. `IOPath.Combine(IOPath.GetTempPath(), "SnipSnip"` ersetzen durch `Path.Combine(AppInfo.TempDir` bzw. `IOPath.Combine(AppInfo.TempDir` (Rest des Aufrufs unverändert): `App.xaml.cs:467`, `Mcp/McpServer.cs:538`, `Recording/ScreenRecorder.cs:326`, `Rendering/DocRenderer.cs:175`, `Rendering/DocRenderer.cs:385`, `Studio/StudioExporter.cs:31`, `Studio/StudioWindow.xaml.cs:1472`, `Video/VideoExporter.cs:88`, `Video/VideoExporter.cs:109`. Beispiel `Recording/ScreenRecorder.cs:326`:
```csharp
                var root = new DirectoryInfo(AppInfo.TempDir);
```
Kontrolle:
```powershell
rg -n 'GetTempPath\(\), "SnipSnip"' --glob '*.cs'
```
Expected: keine Treffer.

- [ ] **Step 6: Tests ausführen**

```powershell
powershell -ExecutionPolicy Bypass -File tools/test.ps1
```
Expected: alle Tests PASS (8 alte + 6 neue).

- [ ] **Step 7: Commit**

```powershell
git add Core/AppInfo.cs Core/Settings.cs Core/FFmpeg.cs Core/ImageUtil.cs App.xaml.cs Mcp/McpServer.cs Recording/ScreenRecorder.cs Rendering/DocRenderer.cs Studio/StudioExporter.cs Studio/StudioWindow.xaml.cs Video/VideoExporter.cs tests/Cutter.Tests
git commit -m "AppInfo: zentrale Namen und Ordner, Testmodus über CUTTER_DATA_DIR" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 5: Einstellungen und Upload-Verlauf absichern

Charakterisierungstests für vorhandenes Verhalten (jetzt möglich, weil der Testmodus echte Dateien schützt).

**Files:**
- Create: `tests/Cutter.Tests/AppSettingsFileTests.cs`, `tests/Cutter.Tests/UploadHistoryTests.cs`

**Interfaces:**
- Consumes: `AppSettings.Load()`, `AppSettings.Save()`, `UploadHistory.Load/Save/Add`, `TestDataDir`

- [ ] **Step 1: Tests schreiben** – `tests/Cutter.Tests/AppSettingsFileTests.cs`:

```csharp
using System;
using System.IO;
using Cutter.Tests.TestSupport;
using SnipSnip;
using Xunit;

namespace Cutter.Tests
{
    public class AppSettingsFileTests : IDisposable
    {
        readonly TestDataDir dir = new();
        public void Dispose() => dir.Dispose();

        static string SettingsFile => Path.Combine(AppInfo.DataDir, "settings.json");

        [Fact]
        public void Load_without_file_returns_defaults()
        {
            var s = AppSettings.Load();
            Assert.Equal(0x13, s.HotkeyVk);
            Assert.Equal(0, s.HotkeyMods);
            Assert.Equal(CaptureMode.Rectangle, s.Mode);
            Assert.Equal(AfterCapture.Editor, s.Action);
        }

        [Fact]
        public void Load_with_corrupt_file_returns_defaults()
        {
            Directory.CreateDirectory(AppInfo.DataDir);
            File.WriteAllText(SettingsFile, "{ kaputt");
            Assert.Equal(0x13, AppSettings.Load().HotkeyVk);
        }

        [Fact]
        public void Save_then_Load_returns_the_same_values()
        {
            new AppSettings { HotkeyVk = 0x2C, HotkeyMods = 2, Mode = CaptureMode.Window, ImageFormat = "jpg", VideoFps = 60 }.Save();
            var l = AppSettings.Load();
            Assert.Equal(0x2C, l.HotkeyVk);
            Assert.Equal(2, l.HotkeyMods);
            Assert.Equal(CaptureMode.Window, l.Mode);
            Assert.Equal("jpg", l.ImageFormat);
            Assert.Equal(60, l.VideoFps);
        }

        [Fact]
        public void Save_writes_into_the_test_folder_with_enums_as_text()
        {
            new AppSettings { Mode = CaptureMode.Fullscreen }.Save();
            Assert.True(File.Exists(SettingsFile));
            Assert.StartsWith(dir.Root, SettingsFile);
            Assert.Contains("\"Fullscreen\"", File.ReadAllText(SettingsFile));
        }
    }
}
```

`tests/Cutter.Tests/UploadHistoryTests.cs`:

```csharp
using System;
using System.Linq;
using Cutter.Tests.TestSupport;
using SnipSnip;
using Xunit;

namespace Cutter.Tests
{
    public class UploadHistoryTests : IDisposable
    {
        readonly TestDataDir dir = new();
        public void Dispose() => dir.Dispose();

        [Fact]
        public void Add_puts_the_newest_entry_first()
        {
            UploadHistory.Add(new UploadRecord { Url = "a" });
            UploadHistory.Add(new UploadRecord { Url = "b" });
            Assert.Equal(new[] { "b", "a" }, UploadHistory.Load().Select(r => r.Url));
        }

        [Fact]
        public void Add_keeps_at_most_500_entries()
        {
            UploadHistory.Save(Enumerable.Range(0, 500).Select(i => new UploadRecord { Url = $"u{i}" }).ToList());
            UploadHistory.Add(new UploadRecord { Url = "neu" });
            var l = UploadHistory.Load();
            Assert.Equal(500, l.Count);
            Assert.Equal("neu", l[0].Url);
            Assert.Equal("u498", l[^1].Url);
        }

        [Fact]
        public void Load_without_file_is_empty() => Assert.Empty(UploadHistory.Load());
    }
}
```

- [ ] **Step 2: Tests ausführen**

```powershell
powershell -ExecutionPolicy Bypass -File tools/test.ps1
```
Expected: alle PASS. Schlägt einer fehl, ist das ein Befund im Bestand → anhalten und melden, nicht den Test anpassen.

- [ ] **Step 3: Commit**

```powershell
git add tests/Cutter.Tests
git commit -m "Tests: Einstellungen und Upload-Verlauf im Testmodus" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 6: `UserRegistry` – Registry im Testmodus umlenken

**Files:**
- Create: `Core/UserRegistry.cs`, `tests/Cutter.Tests/AutostartTests.cs`
- Modify: `Core/Hotkey.cs:104-119` (Klasse `Autostart`), `App.xaml.cs:661-680` (`RegisterFileType`)

**Interfaces:**
- Consumes: `AppInfo.IsTestMode`, `AppInfo.InstanceTag`, `AppInfo.Name`, `AppInfo.LegacyName`
- Produces:
  - `UserRegistry.TestBase = @"Software\Cutter.Test"`, `UserRegistry.MapPath(string subKey) : string`, `UserRegistry.Open(string subKey, bool writable = false) : RegistryKey?`, `UserRegistry.Create(string subKey) : RegistryKey`, `UserRegistry.DeleteTestTree() : void`
  - `Autostart.RunKey` (internal const), `Autostart.Set(bool enabled)`, `Autostart.IsEnabled(string valueName) : bool`

- [ ] **Step 1: Fehlschlagende Tests** – `tests/Cutter.Tests/AutostartTests.cs`:

```csharp
using System;
using Cutter.Tests.TestSupport;
using Microsoft.Win32;
using SnipSnip;
using Xunit;

namespace Cutter.Tests
{
    public class AutostartTests : IDisposable
    {
        readonly TestDataDir dir = new();
        public void Dispose()
        {
            UserRegistry.DeleteTestTree(); // braucht den Testordner noch -> vor dir.Dispose()
            dir.Dispose();
        }

        [Fact]
        public void MapPath_redirects_into_the_test_tree()
            => Assert.Equal($@"Software\Cutter.Test\{AppInfo.InstanceTag}\{Autostart.RunKey}", UserRegistry.MapPath(Autostart.RunKey));

        [Fact]
        public void MapPath_is_unchanged_in_normal_mode()
        {
            using var n = new NormalMode();
            Assert.Equal(Autostart.RunKey, UserRegistry.MapPath(Autostart.RunKey));
        }

        [Fact]
        public void Set_true_writes_a_tray_command()
        {
            Autostart.Set(true);
            using var key = UserRegistry.Open(Autostart.RunKey);
            Assert.NotNull(key);
            Assert.EndsWith("--tray", (string)key!.GetValue(AppInfo.Name)!);
            Assert.True(Autostart.IsEnabled(AppInfo.Name));
        }

        [Fact]
        public void Set_false_removes_the_value()
        {
            Autostart.Set(true);
            Autostart.Set(false);
            Assert.False(Autostart.IsEnabled(AppInfo.Name));
        }

        [Fact]
        public void The_real_run_key_is_never_touched()
        {
            object? Read() { using var k = Registry.CurrentUser.OpenSubKey(Autostart.RunKey); return k?.GetValue(AppInfo.Name); }
            var before = Read();
            Autostart.Set(before == null);
            Assert.Equal(before, Read());
        }

        [Fact]
        public void DeleteTestTree_removes_everything_of_this_run()
        {
            Autostart.Set(true);
            UserRegistry.DeleteTestTree();
            using var k = Registry.CurrentUser.OpenSubKey($@"{UserRegistry.TestBase}\{AppInfo.InstanceTag}");
            Assert.Null(k);
        }
    }
}
```

- [ ] **Step 2: Fehlschlag prüfen**

```powershell
dotnet build Cutter.slnx
```
Expected: FAIL – `UserRegistry`, `Autostart.RunKey`, `Autostart.IsEnabled` fehlen.

- [ ] **Step 3: `Core/UserRegistry.cs` anlegen**

```csharp
using Microsoft.Win32;

namespace SnipSnip
{
    /// <summary>HKCU-Zugriff für eigene Werte. Im Testmodus landet alles unter Software\Cutter.Test\&lt;Testlauf&gt;.</summary>
    internal static class UserRegistry
    {
        public const string TestBase = @"Software\Cutter.Test";

        public static string MapPath(string subKey) =>
            AppInfo.IsTestMode ? $@"{TestBase}\{AppInfo.InstanceTag}\{subKey}" : subKey;

        public static RegistryKey? Open(string subKey, bool writable = false) =>
            Registry.CurrentUser.OpenSubKey(MapPath(subKey), writable);

        public static RegistryKey Create(string subKey) =>
            Registry.CurrentUser.CreateSubKey(MapPath(subKey));

        /// <summary>Nur Testmodus: entfernt alle Registry-Werte dieses Testlaufs.</summary>
        public static void DeleteTestTree()
        {
            if (!AppInfo.IsTestMode) return;
            Registry.CurrentUser.DeleteSubKeyTree($@"{TestBase}\{AppInfo.InstanceTag}", false);
        }
    }
}
```

- [ ] **Step 4: `Autostart` in `Core/Hotkey.cs` ersetzen** (gesamte Klasse):

```csharp
    internal static class Autostart
    {
        internal const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public static void Set(bool enabled)
        {
            try
            {
                using var key = UserRegistry.Create(RunKey);
                if (AppInfo.LegacyName != AppInfo.Name) key.DeleteValue(AppInfo.LegacyName, false); // SnipSnip-Eintrag ersetzen
                if (enabled) key.SetValue(AppInfo.Name, $"\"{Environment.ProcessPath}\" --tray");
                else key.DeleteValue(AppInfo.Name, false);
            }
            catch { }
        }

        public static bool IsEnabled(string valueName)
        {
            try
            {
                using var key = UserRegistry.Open(RunKey);
                return key?.GetValue(valueName) != null;
            }
            catch { return false; }
        }
    }
```
Danach `using Microsoft.Win32;` in `Core/Hotkey.cs` entfernen, falls der Compiler ihn als ungenutzt meldet (sonst lassen).

- [ ] **Step 5: `RegisterFileType` in `App.xaml.cs` umstellen** (gesamte Methode):

```csharp
        /// <summary>.snipsnip-Dateien für den aktuellen Benutzer verknüpfen (ohne Administratorrechte). Im Testmodus nie.</summary>
        static void RegisterFileType()
        {
            if (AppInfo.IsTestMode) return;
            try
            {
                string? exe = Environment.ProcessPath;
                if (exe == null || exe.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase)) return;
                string progId = $"{AppInfo.Name}.Project";
                string command = $"\"{exe}\" \"%1\"";
                using var cmdKey = UserRegistry.Create($@"Software\Classes\{progId}\shell\open\command");
                if (cmdKey.GetValue("") as string == command) return;
                cmdKey.SetValue("", command);
                using (var k = UserRegistry.Create($@"Software\Classes\{progId}"))
                    k.SetValue("", $"{AppInfo.Name}-Projekt");
                using (var k = UserRegistry.Create($@"Software\Classes\{progId}\DefaultIcon"))
                    k.SetValue("", $"\"{exe}\",0");
                using (var k = UserRegistry.Create(@"Software\Classes\" + ProjectArchive.Extension))
                    k.SetValue("", progId);
                SHChangeNotify(0x08000000 /* SHCNE_ASSOCCHANGED */, 0, IntPtr.Zero, IntPtr.Zero);
            }
            catch { /* nicht kritisch */ }
        }
```

- [ ] **Step 6: Tests ausführen**

```powershell
powershell -ExecutionPolicy Bypass -File tools/test.ps1
```
Expected: alle PASS.

- [ ] **Step 7: Commit**

```powershell
git add Core/UserRegistry.cs Core/Hotkey.cs App.xaml.cs tests/Cutter.Tests
git commit -m "UserRegistry: Autostart und Dateizuordnung im Testmodus umgelenkt" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 7: Einzelinstanz-Namen, Absturz-Log und Bereit-Meldung

**Files:**
- Create: `Core/TestMode.cs`, `tests/Cutter.Tests/TestModeTests.cs`
- Modify: `App.xaml.cs:16-17,138-190`, `Mcp/McpServer.cs:1002,1007`

**Interfaces:**
- Consumes: `AppInfo.MutexName`, `AppInfo.SignalName`, `AppInfo.CrashLogPath`, `AppInfo.ReadyMarkerPath`
- Produces: `TestMode.LogCrash(string source, Exception ex)`, `TestMode.SignalReady(bool hotkeyOk)`; Datei `<root>\ready.txt` mit Inhalt `hotkey-ok` oder `hotkey-failed` (wird von Task 9 gelesen)

- [ ] **Step 1: Fehlschlagende Tests** – `tests/Cutter.Tests/TestModeTests.cs`:

```csharp
using System;
using System.IO;
using Cutter.Tests.TestSupport;
using SnipSnip;
using Xunit;

namespace Cutter.Tests
{
    public class TestModeTests
    {
        [Fact]
        public void LogCrash_appends_to_crash_log_in_test_mode()
        {
            using var t = new TestDataDir();
            TestMode.LogCrash("Dispatcher", new InvalidOperationException("eins"));
            TestMode.LogCrash("Task", new InvalidOperationException("zwei"));
            string log = File.ReadAllText(AppInfo.CrashLogPath);
            Assert.Contains("Dispatcher", log);
            Assert.Contains("eins", log);
            Assert.Contains("zwei", log);
        }

        [Fact]
        public void LogCrash_does_nothing_in_normal_mode()
        {
            using var n = new NormalMode();
            TestMode.LogCrash("Dispatcher", new Exception("x")); // darf nicht werfen
        }

        [Theory]
        [InlineData(true, "hotkey-ok")]
        [InlineData(false, "hotkey-failed")]
        public void SignalReady_writes_marker(bool ok, string expected)
        {
            using var t = new TestDataDir();
            TestMode.SignalReady(ok);
            Assert.Equal(expected, File.ReadAllText(AppInfo.ReadyMarkerPath));
        }
    }
}
```

- [ ] **Step 2: Fehlschlag prüfen**

```powershell
dotnet build Cutter.slnx
```
Expected: FAIL – `TestMode` fehlt.

- [ ] **Step 3: `Core/TestMode.cs` anlegen**

```csharp
using System;
using System.IO;

namespace SnipSnip
{
    /// <summary>Nur im Testmodus aktiv: Fehler protokollieren statt Meldungsfenster, Startbereitschaft melden.</summary>
    internal static class TestMode
    {
        public static void LogCrash(string source, Exception ex)
        {
            if (!AppInfo.IsTestMode) return;
            try
            {
                Directory.CreateDirectory(AppInfo.TestRoot!);
                File.AppendAllText(AppInfo.CrashLogPath,
                    $"[{DateTime.Now:O}] {source}: {ex}{Environment.NewLine}{Environment.NewLine}");
            }
            catch { }
        }

        public static void SignalReady(bool hotkeyOk)
        {
            if (!AppInfo.IsTestMode) return;
            try { File.WriteAllText(AppInfo.ReadyMarkerPath, hotkeyOk ? "hotkey-ok" : "hotkey-failed"); }
            catch { }
        }
    }
}
```

- [ ] **Step 4: `App.xaml.cs` anpassen**

a) Zeilen 16–17 (`MutexName`, `SignalName`) löschen.

b) `mutex = new Mutex(true, MutexName, out bool created);` → `mutex = new Mutex(true, AppInfo.MutexName, out bool created);`
`EventWaitHandle.OpenExisting(SignalName).Set();` → `EventWaitHandle.OpenExisting(AppInfo.SignalName).Set();`
`signal = new EventWaitHandle(false, EventResetMode.AutoReset, SignalName);` → `… AppInfo.SignalName);`

c) Den Block `DispatcherUnhandledException += …` ersetzen durch:

```csharp
            DispatcherUnhandledException += (_, a) =>
            {
                a.Handled = true;
                if (AppInfo.IsTestMode) { TestMode.LogCrash("Dispatcher", a.Exception); return; }
                MessageBox.Show(a.Exception.Message, "SnipSnip – Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
            };
            if (AppInfo.IsTestMode)
            {
                AppDomain.CurrentDomain.UnhandledException += (_, a) =>
                    TestMode.LogCrash("AppDomain", a.ExceptionObject as Exception ?? new Exception(a.ExceptionObject?.ToString()));
                TaskScheduler.UnobservedTaskException += (_, a) => { TestMode.LogCrash("Task", a.Exception); a.SetObserved(); };
            }
```

d) Direkt nach `bool ok = RegisterHotkey();` einfügen:

```csharp
            TestMode.SignalReady(ok);
```

`Mcp/McpServer.cs:1002` `App.MutexName` → `AppInfo.MutexName`; Zeile 1007 `App.SignalName` → `AppInfo.SignalName`.

- [ ] **Step 5: Tests und Smoke-Test**

```powershell
powershell -ExecutionPolicy Bypass -File tools/test.ps1
rg -n 'App\.(MutexName|SignalName)' --glob '*.cs'
```
Expected: alle Tests PASS; `rg` ohne Treffer.

Manuell im Testmodus starten und Bereit-Meldung prüfen:
```powershell
$root = Join-Path $env:TEMP "cutter-smoke-$(Get-Random)"
$env:CUTTER_DATA_DIR = $root
$p = Start-Process bin/Debug/net10.0-windows/SnipSnip.exe -ArgumentList '--tray' -PassThru
Start-Sleep -Seconds 5
Get-Content "$root/ready.txt"
Stop-Process $p
Remove-Item Env:CUTTER_DATA_DIR
```
Expected: `hotkey-ok` (oder `hotkey-failed`, wenn ein echtes SnipSnip/Cutter die Pause-Taste hält – dann ebenfalls ok, die Datei muss existieren).

- [ ] **Step 6: Commit**

```powershell
git add Core/TestMode.cs App.xaml.cs Mcp/McpServer.cs tests/Cutter.Tests
git commit -m "Testmodus: eigene Instanz-Namen, Absturz-Log statt Meldungsfenster, Bereit-Meldung" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 8: Komponententests für Editor und Einstellungsfenster

**Files:**
- Create: `tests/Cutter.Tests/TestSupport/WpfHost.cs`, `tests/Cutter.Tests/TestSupport/TestImages.cs`, `tests/Cutter.Tests/EditorWindowTests.cs`, `tests/Cutter.Tests/SettingsWindowTests.cs`
- Modify: `App.xaml.cs:19` (Setter `internal`), `Editor/EditorWindow.Docs.cs` (neue Methode), `UI/SettingsWindow.xaml.cs:254-304` (`CollectSettings` herauslösen)

**Interfaces:**
- Consumes: `EditorWindow(BitmapSource)`, `EditorWindow.RenderImage()`, `DocsCensor(Rect, Tool, int)`, `DocsClose()`, `SettingsWindow()`, `TestDataDir`
- Produces: `WpfHost.Run(Action)`, `WpfHost.Run<T>(Func<T>)`; `TestImages.Pattern(int,int)`, `TestImages.MeanDiff(...)`, `TestImages.AllDark(...)`; `EditorWindow.DocsUndo()`; `SettingsWindow.CollectSettings() : AppSettings`; `App.Settings` mit `internal set`

- [ ] **Step 1: WPF-Testhost** – `tests/Cutter.Tests/TestSupport/WpfHost.cs`:

```csharp
using System;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using SnipSnip;

namespace Cutter.Tests.TestSupport
{
    /// <summary>
    /// Ein STA-Thread mit laufendem Dispatcher und der echten App (Ressourcen aus App.xaml).
    /// WPF erlaubt nur eine Application pro Prozess – deshalb einmalig für alle Tests.
    /// </summary>
    public static class WpfHost
    {
        static readonly Lazy<Dispatcher> dispatcher = new(Start, LazyThreadSafetyMode.ExecutionAndPublication);
        static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

        static Dispatcher Start()
        {
            Dispatcher? d = null;
            Exception? error = null;
            using var ready = new ManualResetEventSlim();
            var t = new Thread(() =>
            {
                try
                {
                    Application.ResourceAssembly = typeof(App).Assembly; // sonst zeigen pack://application-URIs auf den Testhost
                    var app = new App();
                    app.InitializeComponent();
                    d = Dispatcher.CurrentDispatcher;
                }
                catch (Exception ex) { error = ex; }
                ready.Set();
                if (error == null) Dispatcher.Run();
            }) { IsBackground = true, Name = "WPF-Testhost" };
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            ready.Wait();
            if (error != null) throw new InvalidOperationException("WPF-Testhost konnte nicht starten.", error);
            return d!;
        }

        public static void Run(Action action) => Run(() => { action(); return 0; });

        public static T Run<T>(Func<T> func)
        {
            var task = dispatcher.Value.InvokeAsync(func).Task;
            if (!((IAsyncResult)task).AsyncWaitHandle.WaitOne(Timeout))
                throw new TimeoutException($"WPF-Aktion hängt (länger als {Timeout.TotalSeconds:0} s).");
            return task.GetAwaiter().GetResult();
        }
    }
}
```

- [ ] **Step 2: Bildhilfen** – `tests/Cutter.Tests/TestSupport/TestImages.cs`:

```csharp
using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Xunit;

namespace Cutter.Tests.TestSupport
{
    public static class TestImages
    {
        /// <summary>Deterministisches Testbild (Verläufe + 16-px-Schachbrett), 96 DPI.</summary>
        public static BitmapSource Pattern(int w, int h)
        {
            var px = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = (y * w + x) * 4;
                    px[i] = (byte)(x * 255 / w);
                    px[i + 1] = (byte)(y * 255 / h);
                    px[i + 2] = (byte)((x / 16 + y / 16) % 2 == 0 ? 200 : 60);
                    px[i + 3] = 255;
                }
            var b = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, px, w * 4);
            b.Freeze();
            return b;
        }

        public static byte[] Bgra(BitmapSource b)
        {
            var c = new FormatConvertedBitmap(b, PixelFormats.Bgra32, null, 0);
            var buf = new byte[c.PixelWidth * c.PixelHeight * 4];
            c.CopyPixels(buf, c.PixelWidth * 4, 0);
            return buf;
        }

        /// <summary>Mittlere absolute Abweichung der Farbkanäle (0–255), optional ohne einen Bereich.</summary>
        public static double MeanDiff(BitmapSource a, BitmapSource b, Int32Rect? exclude = null)
        {
            Assert.Equal(a.PixelWidth, b.PixelWidth);
            Assert.Equal(a.PixelHeight, b.PixelHeight);
            byte[] pa = Bgra(a), pb = Bgra(b);
            int w = a.PixelWidth, h = a.PixelHeight;
            double sum = 0; long n = 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (exclude is Int32Rect e && x >= e.X && x < e.X + e.Width && y >= e.Y && y < e.Y + e.Height) continue;
                    int i = (y * w + x) * 4;
                    for (int c = 0; c < 3; c++) sum += Math.Abs(pa[i + c] - pb[i + c]);
                    n += 3;
                }
            return n == 0 ? 0 : sum / n;
        }

        public static bool AllDark(BitmapSource b, Int32Rect r, byte max = 16)
        {
            byte[] p = Bgra(b);
            int w = b.PixelWidth;
            for (int y = r.Y; y < r.Y + r.Height; y++)
                for (int x = r.X; x < r.X + r.Width; x++)
                {
                    int i = (y * w + x) * 4;
                    if (p[i] > max || p[i + 1] > max || p[i + 2] > max) return false;
                }
            return true;
        }
    }
}
```

- [ ] **Step 3: Fehlschlagende Editor-Tests** – `tests/Cutter.Tests/EditorWindowTests.cs`:

```csharp
using System;
using System.Windows;
using System.Windows.Media.Imaging;
using Cutter.Tests.TestSupport;
using SnipSnip;
using Xunit;

namespace Cutter.Tests
{
    public class EditorWindowTests : IDisposable
    {
        readonly TestDataDir dir = new();
        public void Dispose() => dir.Dispose();

        static readonly Rect Box = new(40, 30, 100, 50);

        /// <summary>Editor ohne Anzeige aufbauen und layouten (wie DocRenderer), Aktion ausführen, schließen.</summary>
        static T WithEditor<T>(BitmapSource img, Func<EditorWindow, T> act) => WpfHost.Run(() =>
        {
            var ed = new EditorWindow(img);
            try
            {
                var root = (FrameworkElement)ed.Content;
                ed.Content = null;
                root.Measure(new Size(1600, 1000));
                root.Arrange(new Rect(0, 0, 1600, 1000));
                root.UpdateLayout();
                return act(ed);
            }
            finally { ed.DocsClose(); }
        });

        [Fact]
        public void Render_without_annotations_returns_the_same_image()
        {
            var img = WpfHost.Run(() => TestImages.Pattern(320, 200));
            var output = WithEditor(img, ed => ed.RenderImage());
            WpfHost.Run(() =>
            {
                Assert.Equal(320, output.PixelWidth);
                Assert.Equal(200, output.PixelHeight);
                Assert.True(TestImages.MeanDiff(img, output) < 1.0);
            });
        }

        [Fact]
        public void Blackout_darkens_exactly_the_marked_area()
        {
            var img = WpfHost.Run(() => TestImages.Pattern(320, 200));
            var output = WithEditor(img, ed => { ed.DocsCensor(Box, Tool.Blackout, 0); return ed.RenderImage(); });
            WpfHost.Run(() =>
            {
                Assert.True(TestImages.AllDark(output, new Int32Rect(42, 32, 96, 46)), "Innen nicht geschwärzt");
                Assert.True(TestImages.MeanDiff(img, output, exclude: new Int32Rect(37, 27, 106, 56)) < 1.0, "Außen verändert");
            });
        }

        [Fact]
        public void Undo_restores_the_original()
        {
            var img = WpfHost.Run(() => TestImages.Pattern(320, 200));
            var output = WithEditor(img, ed => { ed.DocsCensor(Box, Tool.Blackout, 0); ed.DocsUndo(); return ed.RenderImage(); });
            WpfHost.Run(() => Assert.True(TestImages.MeanDiff(img, output) < 1.0));
        }
    }
}
```

```powershell
dotnet build Cutter.slnx
```
Expected: FAIL – `DocsUndo` fehlt.

- [ ] **Step 4: `DocsUndo` ergänzen** – in `Editor/EditorWindow.Docs.cs` nach `DocsClose()`:

```csharp
        /// <summary>Für Tests: letzten Schritt rückgängig machen.</summary>
        internal void DocsUndo() => Undo();
```

- [ ] **Step 5: Editor-Tests ausführen**

```powershell
dotnet build Cutter.slnx
dotnet test tests/Cutter.Tests/Cutter.Tests.csproj --no-build --filter "FullyQualifiedName~EditorWindowTests" --blame-hang-timeout 3m
```
Expected: 3 PASS. Liegt `MeanDiff` knapp über 1.0 (Bildglättung), den tatsächlichen Wert notieren und melden – Toleranz nur mit Begründung ändern.

- [ ] **Step 6: Fehlschlagender Einstellungs-Test** – `tests/Cutter.Tests/SettingsWindowTests.cs`:

```csharp
using System;
using System.IO;
using Cutter.Tests.TestSupport;
using SnipSnip;
using Xunit;

namespace Cutter.Tests
{
    public class SettingsWindowTests : IDisposable
    {
        readonly TestDataDir dir = new();
        public void Dispose() => dir.Dispose();

        [Fact]
        public void Changing_a_field_and_saving_writes_it_to_the_test_folder()
        {
            WpfHost.Run(() =>
            {
                App.Settings = new AppSettings { CopyToClipboard = true };
                var w = new SettingsWindow();
                try
                {
                    Assert.True(w.CopyCheck.IsChecked);
                    w.CopyCheck.IsChecked = false;
                    w.CollectSettings().Save();
                }
                finally { w.Close(); }
            });

            Assert.True(File.Exists(Path.Combine(dir.Root, "roaming", "settings.json")));
            Assert.False(AppSettings.Load().CopyToClipboard);
        }
    }
}
```

```powershell
dotnet build Cutter.slnx
```
Expected: FAIL – `App.Settings` hat einen privaten Setter, `CollectSettings` fehlt.

- [ ] **Step 7: Nahtstellen einbauen**

`App.xaml.cs:19`:
```csharp
        public static AppSettings Settings { get; internal set; } = new();
```

`UI/SettingsWindow.xaml.cs` – `Save_Click` ersetzen durch:

```csharp
        /// <summary>Überträgt alle Eingaben in die Einstellungen (ohne sie anzuwenden).</summary>
        internal AppSettings CollectSettings()
        {
            s.HotkeyVk = vk;
            s.HotkeyMods = mods;
            s.Action = ACopy.IsChecked == true ? AfterCapture.Copy
                     : ASave.IsChecked == true ? AfterCapture.Save
                     : AUpload.IsChecked == true ? AfterCapture.Upload
                     : AfterCapture.Editor;
            s.CopyToClipboard = CopyCheck.IsChecked == true;
            s.AutoSave = AutoSaveCheck.IsChecked == true;
            s.ShowMagnifier = MagnifierCheck.IsChecked == true;
            s.SaveFolder = FolderBox.Text.Trim();
            s.ImageFormat = FmtJpg.IsChecked == true ? "jpg" : "png";
            s.Provider = PCatbox.IsChecked == true ? UploadProvider.Catbox : UploadProvider.Imgur;
            s.ImgurClientId = ClientIdBox.Text.Trim();
            s.CopyLinkAfterUpload = CopyLinkCheck.IsChecked == true;
            s.OpenLinkAfterUpload = OpenLinkCheck.IsChecked == true;
            s.StartWithWindows = AutostartCheck.IsChecked == true;

            s.VideoFps = Fps15.IsChecked == true ? 15 : Fps60.IsChecked == true ? 60 : 30;
            s.VideoCrf = QHigh.IsChecked == true ? 18 : QSmall.IsChecked == true ? 28 : 23;
            s.RecordSystemAudio = SysAudioCheck.IsChecked == true;
            s.RecordMicrophone = MicCheck.IsChecked == true;
            s.MicrophoneDevice = MicDevices.Children.OfType<RadioButton>().FirstOrDefault(r => r.IsChecked == true)?.Tag as string ?? s.MicrophoneDevice;
            s.HardwareEncoding = HwCheck.IsChecked == true;
            s.RecordWebcam = WebcamCheck.IsChecked == true;
            s.WebcamDevice = WebcamDevices.Children.OfType<RadioButton>().FirstOrDefault(r => r.IsChecked == true)?.Content as string ?? s.WebcamDevice;
            s.RecordingCountdown = CountdownCheck.IsChecked == true;
            s.HideDesktopIcons = IconsCheck.IsChecked == true;
            s.ShowSpeakerNotes = NotesCheck.IsChecked == true;
            s.RecordAllKeys = AllKeysCheck.IsChecked == true;
            s.RecordWindowSize = WinSize720.IsChecked == true ? "1280x720" : WinSize1080.IsChecked == true ? "1920x1080"
                               : WinSize1440.IsChecked == true ? "2560x1440" : "";
            s.SpeakerNotes = App.Settings.SpeakerNotes;
            s.StudioDefaultStyle = App.Settings.StudioDefaultStyle;
            s.StudioPresets = App.Settings.StudioPresets;
            s.VideoFolder = VideoFolderBox.Text.Trim();
            s.FfmpegPath = App.Settings.FfmpegPath; // kann im Dialog geändert worden sein
            return s;
        }

        void Save_Click(object sender, RoutedEventArgs e)
        {
            if (!App.Instance.ApplySettings(CollectSettings()))
            {
                MessageBox.Show(this,
                    $"Das Tastenkürzel „{HotkeyText.Describe(vk, mods)}“ konnte nicht registriert werden – " +
                    "es wird vermutlich schon von einem anderen Programm (oder vom Windows-Snipping-Tool) verwendet.\n\n" +
                    "Tipp: Für die Druck-Taste in den Windows-Einstellungen unter Barrierefreiheit › Tastatur " +
                    "„Druck-Taste zum Öffnen des Bildschirmausschnitts verwenden“ deaktivieren.",
                    "SnipSnip", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            Close();
        }
```

- [ ] **Step 8: Alle Tests + Doku-Render**

```powershell
powershell -ExecutionPolicy Bypass -File tools/test.ps1
$p = Start-Process bin/Debug/net10.0-windows/SnipSnip.exe -ArgumentList '--render-docs', "$PWD/artifacts/docs-t8" -PassThru -Wait; $p.ExitCode
```
Expected: alle PASS; ExitCode `0`.

- [ ] **Step 9: Commit**

```powershell
git add App.xaml.cs Editor/EditorWindow.Docs.cs UI/SettingsWindow.xaml.cs tests/Cutter.Tests
git commit -m "Komponententests: Editor (Bild, Schwärzen, Rückgängig) und Einstellungsfenster" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 9: End-to-End-Tests mit der echten EXE

**Files:**
- Create: `tests/Cutter.E2E/Cutter.E2E.csproj`, `tests/Cutter.E2E/AssemblyInfo.cs`, `tests/Cutter.E2E/AppUnderTest.cs`, `tests/Cutter.E2E/Win32.cs`, `tests/Cutter.E2E/CutterSession.cs`, `tests/Cutter.E2E/CaptureFlowTests.cs`
- Modify: `Cutter.slnx`, `tools/test.ps1`, `.github/workflows/ci.yml`

**Interfaces:**
- Consumes: Testmodus der EXE (`CUTTER_DATA_DIR`, `<root>\roaming\settings.json`, `<root>\ready.txt`, `<root>\crash.log`), Fenstertitel `SnipSnip Auswahl` (Overlay) und `SnipSnip` (Editor)
- Produces: Umgebungsvariablen `CUTTER_EXE` (Pfad zur EXE), `CUTTER_E2E_EVIDENCE` (Ordner für Screenshots); Konstanten in `AppUnderTest` (in Task 10 auf Cutter geändert)

- [ ] **Step 1: Projekt anlegen** – `tests/Cutter.E2E/Cutter.E2E.csproj`:

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0-windows</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>disable</ImplicitUsings>
    <IsPackable>false</IsPackable>
    <RootNamespace>Cutter.E2E</RootNamespace>
  </PropertyGroup>

</Project>
```

```powershell
dotnet add tests/Cutter.E2E/Cutter.E2E.csproj package Microsoft.NET.Test.Sdk
dotnet add tests/Cutter.E2E/Cutter.E2E.csproj package xunit --version 2.9.3
dotnet add tests/Cutter.E2E/Cutter.E2E.csproj package xunit.runner.visualstudio
dotnet add tests/Cutter.E2E/Cutter.E2E.csproj package FlaUI.Core
dotnet sln Cutter.slnx add tests/Cutter.E2E/Cutter.E2E.csproj --solution-folder tests
```
Die E2E-Tests referenzieren die App bewusst nicht (Blackbox); gebaut wird sie über die Projektmappe.

`tests/Cutter.E2E/AssemblyInfo.cs`:
```csharp
// Ein Desktop, eine Maus: E2E-Tests strikt nacheinander.
[assembly: Xunit.CollectionBehavior(DisableTestParallelization = true)]
```

- [ ] **Step 2: Hilfsklassen**

`tests/Cutter.E2E/AppUnderTest.cs`:
```csharp
using System;
using System.IO;
using System.Linq;

namespace Cutter.E2E
{
    internal static class AppUnderTest
    {
        public const string ExeName = "SnipSnip.exe";          // Task 10: "Cutter.exe"
        public const string OverlayTitle = "SnipSnip Auswahl"; // Task 10: "Cutter Auswahl"
        public const string EditorTitle = "SnipSnip";          // Task 10: "Cutter"

        /// <summary>CUTTER_EXE oder die zuletzt gebaute EXE unter bin/{Debug,Release}/net10.0-windows im Repo.</summary>
        public static string ExePath
        {
            get
            {
                string? env = Environment.GetEnvironmentVariable("CUTTER_EXE");
                if (!string.IsNullOrEmpty(env)) return Path.GetFullPath(env);
                // tests/Cutter.E2E/bin/<Konfig>/net10.0-windows/ -> fünf Ebenen hoch = Repo-Wurzel
                string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
                var found = new[] { "Debug", "Release" }
                    .Select(c => Path.Combine(root, "bin", c, "net10.0-windows", ExeName))
                    .Where(File.Exists)
                    .OrderByDescending(File.GetLastWriteTimeUtc)
                    .FirstOrDefault();
                return found ?? throw new FileNotFoundException($"{ExeName} nicht gefunden – erst bauen oder CUTTER_EXE setzen.");
            }
        }
    }
}
```

`tests/Cutter.E2E/Win32.cs`:
```csharp
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace Cutter.E2E
{
    internal static class Win32
    {
        delegate bool EnumProc(IntPtr hwnd, IntPtr lParam);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr lParam);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr hwnd, StringBuilder sb, int max);
        [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr hwnd, uint msg, IntPtr w, IntPtr l, uint flags, uint timeoutMs, out IntPtr result);
        [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hwnd, uint msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);

        public const uint WM_CLOSE = 0x0010;

        public static List<(IntPtr Hwnd, string Title)> VisibleWindows(int pid)
        {
            var list = new List<(IntPtr, string)>();
            EnumWindows((h, _) =>
            {
                GetWindowThreadProcessId(h, out uint p);
                if (p == pid && IsWindowVisible(h))
                {
                    var sb = new StringBuilder(256);
                    GetWindowText(h, sb, sb.Capacity);
                    list.Add((h, sb.ToString()));
                }
                return true;
            }, IntPtr.Zero);
            return list;
        }

        /// <summary>false, wenn das Fenster 2 s lang keine Nachrichten verarbeitet (hängt).</summary>
        public static bool IsResponsive(IntPtr hwnd) =>
            SendMessageTimeout(hwnd, 0 /* WM_NULL */, IntPtr.Zero, IntPtr.Zero, 0x0002 /* SMTO_ABORTIFHUNG */, 2000, out _) != IntPtr.Zero;

        public static (int Width, int Height) PrimaryScreen() => (GetSystemMetrics(0), GetSystemMetrics(1));
    }
}
```

`tests/Cutter.E2E/CutterSession.cs`:
```csharp
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using FlaUI.Core.Capturing;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using Xunit;
using Xunit.Sdk;

namespace Cutter.E2E
{
    /// <summary>Eine Cutter-Instanz im Testmodus mit eigenem Datenordner und Test-Kürzel Strg + Alt + F12.</summary>
    internal sealed class CutterSession : IDisposable
    {
        readonly string name;
        public string Root { get; }
        public Process? Process { get; private set; }

        public CutterSession([CallerMemberName] string name = "")
        {
            this.name = name;
            Root = Path.Combine(Path.GetTempPath(), "Cutter.E2E", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(Root, "roaming"));
            File.WriteAllText(Path.Combine(Root, "roaming", "settings.json"), """
                {
                  "HotkeyVk": 123,
                  "HotkeyMods": 3,
                  "Mode": "Rectangle",
                  "Action": "Editor",
                  "CopyToClipboard": false,
                  "AutoSave": false,
                  "ShowMagnifier": false,
                  "VideoMode": false,
                  "StartWithWindows": false
                }
                """);
        }

        public Process Launch(params string[] args)
        {
            var psi = new ProcessStartInfo(AppUnderTest.ExePath) { UseShellExecute = false };
            foreach (var a in args) psi.ArgumentList.Add(a);
            psi.Environment["CUTTER_DATA_DIR"] = Root;
            return Process.Start(psi) ?? throw new InvalidOperationException("Start fehlgeschlagen");
        }

        public void Start()
        {
            Process = Launch("--tray");
            string ready = Path.Combine(Root, "ready.txt");
            Until(() => File.Exists(ready), TimeSpan.FromSeconds(20), "Cutter hat sich nicht als bereit gemeldet");
            Assert.Equal("hotkey-ok", File.ReadAllText(ready).Trim());
        }

        public void PressHotkey() =>
            Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.F12);

        IntPtr Find(string title) => Win32.VisibleWindows(Process!.Id).FirstOrDefault(w => w.Title == title).Hwnd;

        public IntPtr WaitForWindow(string title, TimeSpan timeout)
        {
            IntPtr h = IntPtr.Zero;
            Until(() => (h = Find(title)) != IntPtr.Zero, timeout, $"Fenster „{title}“ ist nicht erschienen");
            return h;
        }

        public void WaitForNoWindow(string title, TimeSpan timeout) =>
            Until(() => Find(title) == IntPtr.Zero, timeout, $"Fenster „{title}“ ist offen geblieben");

        public void AssertAliveAndResponsive()
        {
            Process!.Refresh();
            if (Process.HasExited) Fail($"Cutter ist unerwartet beendet (Exit-Code {Process.ExitCode})");
            foreach (var (h, t) in Win32.VisibleWindows(Process.Id))
                if (!Win32.IsResponsive(h)) Fail($"Fenster „{t}“ reagiert nicht (hängt)");
        }

        public void AssertNoCrash()
        {
            string log = Path.Combine(Root, "crash.log");
            if (File.Exists(log) && new FileInfo(log).Length > 0) Fail("crash.log ist nicht leer:\n" + File.ReadAllText(log));
        }

        void Until(Func<bool> condition, TimeSpan timeout, string message)
        {
            var sw = Stopwatch.StartNew();
            while (sw.Elapsed < timeout)
            {
                if (condition()) return;
                Thread.Sleep(50);
            }
            if (!condition()) Fail($"{message} (nach {timeout.TotalSeconds:0.#} s)");
        }

        public void Fail(string message)
        {
            SaveEvidence();
            throw new XunitException(message);
        }

        void SaveEvidence()
        {
            try
            {
                string dir = Path.Combine(Environment.GetEnvironmentVariable("CUTTER_E2E_EVIDENCE")
                                          ?? Path.Combine(AppContext.BaseDirectory, "e2e-evidence"), name);
                Directory.CreateDirectory(dir);
                Capture.Screen().ToFile(Path.Combine(dir, "screen.png"));
                string log = Path.Combine(Root, "crash.log");
                if (File.Exists(log)) File.Copy(log, Path.Combine(dir, "crash.log"), true);
            }
            catch { /* Beweissicherung darf den eigentlichen Fehler nicht verdecken */ }
        }

        public void Dispose()
        {
            try
            {
                if (Process is { HasExited: false }) { Process.Kill(true); Process.WaitForExit(5000); }
            }
            catch { }
            Process?.Dispose();
            try { Directory.Delete(Root, true); } catch { }
        }
    }
}
```

- [ ] **Step 3: Tests schreiben** – `tests/Cutter.E2E/CaptureFlowTests.cs`:

```csharp
using System;
using System.Drawing;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using Xunit;

namespace Cutter.E2E
{
    public class CaptureFlowTests
    {
        static readonly TimeSpan OverlayTimeout = TimeSpan.FromSeconds(3);
        static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(2);

        static Point ScreenCenter()
        {
            var (w, h) = Win32.PrimaryScreen();
            return new Point(w / 2, h / 2);
        }

        [Fact]
        public void Hotkey_opens_the_overlay_and_escape_closes_it()
        {
            using var s = new CutterSession();
            s.Start();
            s.PressHotkey();
            s.WaitForWindow(AppUnderTest.OverlayTitle, OverlayTimeout);
            s.AssertAliveAndResponsive();

            Keyboard.Type(VirtualKeyShort.ESCAPE);
            s.WaitForNoWindow(AppUnderTest.OverlayTitle, CloseTimeout);
            s.AssertAliveAndResponsive();
            s.AssertNoCrash();
        }

        [Fact]
        public void Right_click_closes_the_overlay()
        {
            using var s = new CutterSession();
            s.Start();
            s.PressHotkey();
            s.WaitForWindow(AppUnderTest.OverlayTitle, OverlayTimeout);

            Mouse.Click(ScreenCenter(), MouseButton.Right);
            s.WaitForNoWindow(AppUnderTest.OverlayTitle, CloseTimeout);
            s.AssertAliveAndResponsive();
            s.AssertNoCrash();
        }

        [Fact]
        public void Dragging_a_rectangle_opens_the_editor_and_closing_it_keeps_cutter_running()
        {
            using var s = new CutterSession();
            s.Start();
            s.PressHotkey();
            s.WaitForWindow(AppUnderTest.OverlayTitle, OverlayTimeout);

            var (w, h) = Win32.PrimaryScreen();
            var from = new Point(w / 4, h / 2 - 50);
            var to = new Point(w / 4 + 300, h / 2 + 150);
            Mouse.MoveTo(from);
            Mouse.Down(MouseButton.Left);
            Mouse.MoveTo(to);
            Mouse.Up(MouseButton.Left);

            IntPtr editor = s.WaitForWindow(AppUnderTest.EditorTitle, TimeSpan.FromSeconds(5));
            s.WaitForNoWindow(AppUnderTest.OverlayTitle, CloseTimeout);
            s.AssertAliveAndResponsive();

            Win32.PostMessage(editor, Win32.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
            s.WaitForNoWindow(AppUnderTest.EditorTitle, CloseTimeout);
            s.AssertAliveAndResponsive();
            s.AssertNoCrash();
        }

        [Fact]
        public void Second_start_exits_and_signals_the_running_instance()
        {
            using var s = new CutterSession();
            s.Start();

            using var second = s.Launch("--tray");
            if (!second.WaitForExit(5000)) s.Fail("Zweite Instanz hat sich nicht beendet");
            Assert.Equal(0, second.ExitCode);
            s.AssertAliveAndResponsive();

            // Das Signal der zweiten Instanz startet in der ersten eine Aufnahme.
            // Schließen per Rechtsklick: Die erste Instanz hat keine Tastatureingabe erhalten und ist evtl. nicht im Vordergrund.
            s.WaitForWindow(AppUnderTest.OverlayTitle, OverlayTimeout);
            Mouse.Click(ScreenCenter(), MouseButton.Right);
            s.WaitForNoWindow(AppUnderTest.OverlayTitle, CloseTimeout);
            s.AssertNoCrash();
        }
    }
}
```

- [ ] **Step 4: E2E lokal ausführen** (Maus und Tastatur werden bewegt – während des Laufs nicht am Rechner arbeiten)

```powershell
dotnet build Cutter.slnx
dotnet test tests/Cutter.E2E/Cutter.E2E.csproj --no-build --blame-hang-timeout 3m
```
Expected: 4 PASS. Bei FAIL: Screenshot unter `tests/Cutter.E2E/bin/Debug/net10.0-windows/e2e-evidence/<Test>/screen.png` ansehen; Ursache mit superpowers:systematic-debugging klären, Zeitlimits nicht ohne Begründung erhöhen.

- [ ] **Step 5: `tools/test.ps1` erweitern** – vor `} finally { Pop-Location }` einfügen:

```powershell
    if ($E2E) {
        Write-Host 'E2E: Maus und Tastatur werden jetzt ferngesteuert – bitte nicht am Rechner arbeiten.' -ForegroundColor Yellow
        dotnet test tests/Cutter.E2E/Cutter.E2E.csproj -c $Configuration --no-build --blame-hang-timeout 3m
        if ($LASTEXITCODE -ne 0) { throw 'E2E-Tests fehlgeschlagen' }
    }
```

- [ ] **Step 6: CI erweitern** – in `.github/workflows/ci.yml` direkt nach dem Schritt „Unit- und Komponententests“ einfügen:

```yaml
      - name: End-to-End-Tests
        env:
          CUTTER_EXE: ${{ github.workspace }}\bin\Release\net10.0-windows\SnipSnip.exe
          CUTTER_E2E_EVIDENCE: ${{ github.workspace }}\artifacts\e2e
        run: >
          dotnet test tests/Cutter.E2E/Cutter.E2E.csproj -c Release --no-build
          --logger "trx;LogFileName=e2e.trx" --results-directory artifacts/test-results
          --blame-hang-timeout 3m
```
und nach dem Upload von `test-results` einen weiteren Upload:

```yaml
      - uses: actions/upload-artifact@v4
        if: failure()
        with:
          name: e2e-evidence
          path: artifacts/e2e
          if-no-files-found: ignore
```

- [ ] **Step 7: Volllauf und Commit**

```powershell
powershell -ExecutionPolicy Bypass -File tools/test.ps1 -E2E
git add Cutter.slnx tests/Cutter.E2E tools/test.ps1 .github/workflows/ci.yml
git commit -m "E2E-Tests: Kürzel, Esc/Rechtsklick, Rechteck→Editor, Einzelinstanz, Hänger- und Absturzprüfung" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```
Expected: Unit + Komponenten + E2E PASS, Exit-Code 0.

---

## Phase C – Umbenennung in Cutter

### Task 10: Umbenennung SnipSnip → Cutter

**Files:**
- Create: `tests/Cutter.Tests/RenameGuardTests.cs`, `tests/Cutter.Tests/ProductNameTests.cs`
- Rename/Modify: `SnipSnip.csproj` → `Cutter.csproj`; `Cutter.slnx`; `tests/Cutter.Tests/Cutter.Tests.csproj`; `Core/AppInfo.cs`; `app.manifest`; alle in Step 4 gelisteten `.cs`/`.xaml`; `tests/Cutter.E2E/AppUnderTest.cs`; `.github/workflows/ci.yml`
- Test: `tests/Cutter.Tests/AutostartTests.cs` (ein Test ergänzt)

**Interfaces:**
- Consumes: `AppInfo.Name`, `AppInfo.LegacyName`, `Autostart`, `UserRegistry`
- Produces: Assembly/EXE `Cutter`, `AppInfo.Name == "Cutter"`, Fenstertitel `Cutter Auswahl`/`Cutter`, MCP-Name `Cutter`, MCP-Tool `open_in_cutter`

- [ ] **Step 1: Fehlschlagende Tests**

`tests/Cutter.Tests/RenameGuardTests.cs`:
```csharp
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace Cutter.Tests
{
    /// <summary>Sichtbare Texte dürfen nicht mehr „SnipSnip“ heißen. Erlaubt: Namespace, x:Class, clr-namespace, AppInfo.LegacyName.</summary>
    public class RenameGuardTests
    {
        static string RepoRoot => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        static readonly Regex CsLiteral = new("\"[^\"\\r\\n]*SnipSnip[^\"\\r\\n]*\"");
        static readonly string[] SkipDirs = { "bin", "obj", "tests", "docs", ".git", ".claude", "artifacts" };

        static IEnumerable<string> SourceFiles() =>
            Directory.EnumerateFiles(RepoRoot, "*.*", SearchOption.AllDirectories)
                .Where(f => f.EndsWith(".cs") || f.EndsWith(".xaml"))
                .Where(f => !Path.GetRelativePath(RepoRoot, f).Split(Path.DirectorySeparatorChar).Any(p => SkipDirs.Contains(p)));

        [Fact]
        public void No_SnipSnip_in_visible_texts()
        {
            var hits = new List<string>();
            foreach (var file in SourceFiles())
            {
                string rel = Path.GetRelativePath(RepoRoot, file);
                var lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (file.EndsWith(".xaml"))
                    {
                        string rest = Regex.Replace(line, "x:Class=\"SnipSnip\\.\\w+\"|clr-namespace:SnipSnip", "");
                        if (rest.Contains("SnipSnip")) hits.Add($"{rel}:{i + 1}: {line.Trim()}");
                    }
                    else if (CsLiteral.IsMatch(line) && !(rel.EndsWith("AppInfo.cs") && line.Contains("LegacyName")))
                        hits.Add($"{rel}:{i + 1}: {line.Trim()}");
                }
            }
            Assert.True(hits.Count == 0, "Noch „SnipSnip“ in sichtbaren Texten:\n" + string.Join("\n", hits));
        }
    }
}
```

`tests/Cutter.Tests/ProductNameTests.cs`:
```csharp
using Cutter.Tests.TestSupport;
using SnipSnip;
using Xunit;

namespace Cutter.Tests
{
    public class ProductNameTests
    {
        [Fact] public void Product_is_called_Cutter() => Assert.Equal("Cutter", AppInfo.Name);
        [Fact] public void Exe_is_called_Cutter() => Assert.Equal("Cutter", typeof(App).Assembly.GetName().Name);

        [Fact]
        public void Mutex_name_uses_Cutter()
        {
            using var n = new NormalMode();
            Assert.Equal("Cutter.SingleInstance.v1", AppInfo.MutexName);
        }
    }
}
```

In `tests/Cutter.Tests/AutostartTests.cs` ergänzen:
```csharp
        [Fact]
        public void Set_replaces_a_legacy_SnipSnip_value()
        {
            using (var k = UserRegistry.Create(Autostart.RunKey)) k.SetValue("SnipSnip", "\"C:\\alt\\SnipSnip.exe\" --tray");
            Autostart.Set(true);
            Assert.False(Autostart.IsEnabled("SnipSnip"));
            Assert.True(Autostart.IsEnabled("Cutter"));
        }
```

```powershell
dotnet build Cutter.slnx
dotnet test tests/Cutter.Tests/Cutter.Tests.csproj --no-build --filter "FullyQualifiedName~RenameGuard|FullyQualifiedName~ProductName|FullyQualifiedName~Set_replaces"
```
Expected: FAIL – Guard listet alle Fundstellen; `AppInfo.Name` ist noch `SnipSnip`.

- [ ] **Step 2: Projektdatei umbenennen**

```powershell
git mv SnipSnip.csproj Cutter.csproj
dotnet sln Cutter.slnx remove SnipSnip.csproj
dotnet sln Cutter.slnx add Cutter.csproj
```
In `Cutter.csproj`:
```xml
    <AssemblyName>Cutter</AssemblyName>
    <RootNamespace>SnipSnip</RootNamespace>
```
```xml
    <Product>Cutter</Product>
    <Description>Snipping-Tool mit Editor, Zensur, Bildschirmvideo und Upload (basiert auf SnipSnip von Nils Kleinert)</Description>
```
In `tests/Cutter.Tests/Cutter.Tests.csproj`: `<ProjectReference Include="..\..\Cutter.csproj" />`.
In `app.manifest`: `name="SnipSnip.app"` → `name="Cutter.app"`.

- [ ] **Step 3: `AppInfo.Name` umstellen** – `Core/AppInfo.cs`:
```csharp
        public const string Name = "Cutter";
```

- [ ] **Step 4: Sichtbare Texte umstellen** (Guard-Ausgabe aus Step 1 als Checkliste). Regeln: in `.cs` `AppInfo.Name` verwenden (Interpolation), in `.xaml` „Cutter“ als Text. Konkret:

| Datei:Zeile (Stand vor Task 10) | neu |
|---|---|
| `App.xaml.cs` Thread-Name `"SnipSnip.Signal"` | `$"{AppInfo.Name}.Signal"` |
| `App.xaml.cs` `"SnipSnip – Fehler"` | `$"{AppInfo.Name} – Fehler"` |
| `App.xaml.cs` `"SnipSnip ist bereit"` | `$"{AppInfo.Name} ist bereit"` |
| `App.xaml.cs` RenderDocs: `@"C:\Users\Du\Pictures\SnipSnip"`, `@"C:\Users\Du\Videos\SnipSnip"`, `@"C:\Program Files\SnipSnip\SnipSnip.exe"` | `@"C:\Users\Du\Pictures\Cutter"`, `@"C:\Users\Du\Videos\Cutter"`, `@"C:\Program Files\Cutter\Cutter.exe"` |
| `App.xaml.cs` Tray-Text `$"SnipSnip – {HotkeyDisplay} …"` | `$"{AppInfo.Name} – {HotkeyDisplay} für neue Aufnahme"` |
| `App.xaml.cs` Filter `"|SnipSnip-Projekte|*.snipsnip|…"` | `$"|{AppInfo.Name}-Projekte|*.snipsnip|…"` (Rest gleich) |
| `App.xaml.cs` MessageBox-Titel `"SnipSnip"` (2×), `"SnipSnip – Hochladen"` | `AppInfo.Name`, `$"{AppInfo.Name} – Hochladen"` |
| `Capture/OverlayWindow.xaml` `Title="SnipSnip Auswahl"` | `Title="Cutter Auswahl"` |
| `Recording/RecordingBar.xaml` `Title="SnipSnip …"` | `SnipSnip` → `Cutter` |
| `Editor/EditorWindow.xaml` `Title="SnipSnip"` | `Title="Cutter"` |
| `Editor/EditorWindow.xaml.cs` MessageBox-Titel `"SnipSnip"` (2×) | `AppInfo.Name` |
| `Core/FFmpeg.cs` / `Core/Uploader.cs` `"SnipSnip/1.0"` | `$"{AppInfo.Name}/1.0"` |
| `Core/Uploader.cs` `new StringContent("SnipSnip")` | `new StringContent(AppInfo.Name)` |
| `Core/Hotkey.cs` `"SnipSnipHotkeySink"` | `$"{AppInfo.Name}HotkeySink"` |
| `Recording/InputTracker.cs` `"SnipSnip.Input"`, `"SnipSnip.KeyHook"`; `Recording/ScreenRecorder.cs` `"SnipSnip.Recorder"`; `Studio/StudioPlayer.cs` `"SnipSnip.Studio"`; `Mcp/McpServer.cs` `"SnipSnip.Mcp"` | `$"{AppInfo.Name}.Input"` usw. |
| `Recording/RecordingSession.cs` `"SnipSnip Notizen"` | `$"{AppInfo.Name} Notizen"` |
| `Studio/ProjectArchive.cs` `"Das ist keine SnipSnip-Projektdatei."` | `$"Das ist keine {AppInfo.Name}-Projektdatei."` |
| `Studio/StudioWindow.xaml` `Title="SnipSnip Studio"` | `Title="Cutter Studio"` |
| `Studio/StudioWindow.xaml.cs` `"SnipSnip Studio – {p.Name}"`, `"SnipSnip-Projekt (…)"`, `"… in SnipSnip wieder laden."`, Dateiname `"SnipSnip_{…}"`, `"SnipSnip – Export fehlgeschlagen"`, `"SnipSnip"` | jeweils `AppInfo.Name` per Interpolation; Dateiname über `ImageUtil.DefaultFileName(ext)` |
| `Rendering/DocRenderer.cs` `"SnipSnip"`, `"SnipSnip Studio – {p.Name}"` (3×), `"SnipSnip – Projekte"`, `"SnipSnip – Einstellungen"` | `"Cutter"`, `$"Cutter Studio – {p.Name}"`, `"Cutter – Projekte"`, `"Cutter – Einstellungen"` |
| `UI/FfmpegSetupWindow.xaml`, `UI/HistoryWindow.xaml`, `UI/ProjectsWindow.xaml`, `UI/SettingsWindow.xaml` – Titel und Fließtexte | `SnipSnip` → `Cutter` |
| `UI/ProjectsWindow.xaml.cs` Titel/Filter (5×) | `AppInfo.Name` per Interpolation |
| `UI/SettingsWindow.xaml.cs` `"SnipSnip.exe"`, MessageBox-Titel `"SnipSnip"`, `claude mcp add snipsnip`, JSON-Schlüssel `"snipsnip"` | `"Cutter.exe"`, `AppInfo.Name`, `claude mcp add cutter`, `"cutter"` |
| `Mcp/McpServer.cs` Servername `"SnipSnip"`, Beschreibungen mit „SnipSnip“, Tool `open_in_snipsnip`, `"Opened in SnipSnip: {path}"` | `AppInfo.Name` bzw. „Cutter“ im Text, Tool `open_in_cutter`, `$"Opened in {AppInfo.Name}: {path}"`; Erwähnungen der Endung `.snipsnip` bleiben |
| `Studio/StudioExporter.cs`, `Video/VideoExporter.cs` weitere `"SnipSnip"`-Literale | `AppInfo.Name` |

Danach:
```powershell
dotnet build Cutter.slnx
dotnet test tests/Cutter.Tests/Cutter.Tests.csproj --no-build --filter "FullyQualifiedName~RenameGuard"
```
Wiederholen, bis PASS. Zusätzlich prüfen, dass kein `;component/`-URI auf `SnipSnip` zeigt:
```powershell
rg -n "SnipSnip;component" --glob '*.{cs,xaml}'
```
Expected: keine Treffer.

- [ ] **Step 5: E2E-Konstanten und CI-Pfade** – `tests/Cutter.E2E/AppUnderTest.cs`:
```csharp
        public const string ExeName = "Cutter.exe";
        public const string OverlayTitle = "Cutter Auswahl";
        public const string EditorTitle = "Cutter";
```
In `.github/workflows/ci.yml`: `bin/Release/net10.0-windows/SnipSnip.exe` → `bin/Release/net10.0-windows/Cutter.exe` (Render-Schritt), `bin\Release\net10.0-windows\SnipSnip.exe` → `…\Cutter.exe` (E2E-Schritt), `dotnet publish SnipSnip.csproj` → `dotnet publish Cutter.csproj`.

- [ ] **Step 6: Alte Build-Ausgaben entfernen und Volllauf**

```powershell
Remove-Item -Recurse -Force bin, obj -ErrorAction SilentlyContinue
powershell -ExecutionPolicy Bypass -File tools/test.ps1 -E2E
$p = Start-Process bin/Debug/net10.0-windows/Cutter.exe -ArgumentList '--render-docs', "$PWD/artifacts/docs-t10" -PassThru -Wait; $p.ExitCode
```
Expected: alles PASS; ExitCode `0`; in `artifacts/docs-t10/settings.png` steht „Cutter – Einstellungen“ (ansehen).

- [ ] **Step 7: Commit**

```powershell
git add -A
git status --short   # prüfen: nur erwartete Dateien, keine bin/obj/artifacts
git commit -m "Umbenennung in Cutter: EXE, Ordner, Texte, MCP, Autostart" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 11: Einmalige Übernahme der SnipSnip-Einstellungen

**Files:**
- Create: `Core/SettingsMigration.cs`, `tests/Cutter.Tests/SettingsMigrationTests.cs`
- Modify: `App.xaml.cs` (Aufruf in `OnStartup`)

**Interfaces:**
- Consumes: `AppInfo.LegacyDataDir/DataDir/LegacyDefault*Dir/Default*Dir/LegacyName/Name`, `AppSettings.Json`, `AppSettings.Save()`, `Autostart.IsEnabled/Set`, `UserRegistry`
- Produces: `SettingsMigration.Run() : bool` (true = übernommen), `SettingsMigration.Switch(string current, string legacyDefault, string newDefault) : string`

- [ ] **Step 1: Fehlschlagende Tests** – `tests/Cutter.Tests/SettingsMigrationTests.cs`:

```csharp
using System;
using System.IO;
using System.Text.Json;
using Cutter.Tests.TestSupport;
using SnipSnip;
using Xunit;

namespace Cutter.Tests
{
    public class SettingsMigrationTests : IDisposable
    {
        readonly TestDataDir dir = new();
        public void Dispose()
        {
            UserRegistry.DeleteTestTree();
            dir.Dispose();
        }

        static void WriteLegacy(string file, string content)
        {
            Directory.CreateDirectory(AppInfo.LegacyDataDir);
            File.WriteAllText(Path.Combine(AppInfo.LegacyDataDir, file), content);
        }

        static string Json(Action<AppSettings> change)
        {
            var s = new AppSettings();
            change(s);
            return JsonSerializer.Serialize(s, AppSettings.Json);
        }

        [Fact]
        public void Copies_everything_when_the_target_is_missing()
        {
            WriteLegacy("settings.json", Json(s => s.HotkeyVk = 0x2C));
            WriteLegacy("uploads.json", "[]");
            Assert.True(SettingsMigration.Run());
            Assert.True(File.Exists(Path.Combine(AppInfo.DataDir, "uploads.json")));
            Assert.Equal(0x2C, AppSettings.Load().HotkeyVk);
            Assert.True(File.Exists(Path.Combine(AppInfo.LegacyDataDir, "settings.json")), "Quelle muss erhalten bleiben");
        }

        [Fact]
        public void Never_overwrites_an_existing_target()
        {
            Directory.CreateDirectory(AppInfo.DataDir);
            File.WriteAllText(Path.Combine(AppInfo.DataDir, "settings.json"), Json(s => s.HotkeyVk = 0x13));
            WriteLegacy("settings.json", Json(s => s.HotkeyVk = 0x2C));
            Assert.False(SettingsMigration.Run());
            Assert.Equal(0x13, AppSettings.Load().HotkeyVk);
        }

        [Fact]
        public void Second_run_does_nothing()
        {
            WriteLegacy("settings.json", Json(_ => { }));
            Assert.True(SettingsMigration.Run());
            Assert.False(SettingsMigration.Run());
        }

        [Fact]
        public void Missing_source_does_nothing()
        {
            Assert.False(SettingsMigration.Run());
            Assert.False(Directory.Exists(AppInfo.DataDir));
        }

        [Fact]
        public void Corrupt_settings_are_copied_and_loading_falls_back_to_defaults()
        {
            WriteLegacy("settings.json", "{ kaputt");
            Assert.True(SettingsMigration.Run());
            Assert.Equal(0x13, AppSettings.Load().HotkeyVk);
        }

        [Fact]
        public void Locked_source_file_leaves_no_half_copied_target()
        {
            WriteLegacy("settings.json", Json(_ => { }));
            WriteLegacy("uploads.json", "[]");
            using (new FileStream(Path.Combine(AppInfo.LegacyDataDir, "uploads.json"), FileMode.Open, FileAccess.Read, FileShare.None))
                Assert.False(SettingsMigration.Run());
            Assert.False(Directory.Exists(AppInfo.DataDir));
        }

        [Fact]
        public void Empty_legacy_default_folders_switch_to_the_new_defaults()
        {
            WriteLegacy("settings.json", Json(s =>
            {
                s.SaveFolder = AppInfo.LegacyDefaultPicturesDir;
                s.VideoFolder = AppInfo.LegacyDefaultVideosDir;
            }));
            SettingsMigration.Run();
            var l = AppSettings.Load();
            Assert.Equal(AppInfo.DefaultPicturesDir, l.SaveFolder);
            Assert.Equal(AppInfo.DefaultVideosDir, l.VideoFolder);
        }

        [Fact]
        public void Legacy_default_folder_with_content_is_kept()
        {
            Directory.CreateDirectory(Path.Combine(AppInfo.LegacyDefaultVideosDir, "Projekte"));
            WriteLegacy("settings.json", Json(s => s.VideoFolder = AppInfo.LegacyDefaultVideosDir));
            SettingsMigration.Run();
            Assert.Equal(AppInfo.LegacyDefaultVideosDir, AppSettings.Load().VideoFolder);
        }

        [Fact]
        public void Custom_folders_are_kept()
        {
            WriteLegacy("settings.json", Json(s => s.SaveFolder = @"D:\Meine Bilder"));
            SettingsMigration.Run();
            Assert.Equal(@"D:\Meine Bilder", AppSettings.Load().SaveFolder);
        }

        [Fact]
        public void Legacy_autostart_is_replaced_by_Cutter()
        {
            using (var k = UserRegistry.Create(Autostart.RunKey)) k.SetValue(AppInfo.LegacyName, "\"C:\\alt\\SnipSnip.exe\" --tray");
            WriteLegacy("settings.json", Json(s => s.StartWithWindows = true));
            SettingsMigration.Run();
            Assert.False(Autostart.IsEnabled(AppInfo.LegacyName));
            Assert.True(Autostart.IsEnabled(AppInfo.Name));
        }
    }
}
```

```powershell
dotnet build Cutter.slnx
```
Expected: FAIL – `SettingsMigration` fehlt.

- [ ] **Step 2: `Core/SettingsMigration.cs` anlegen**

```csharp
using System;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace SnipSnip
{
    /// <summary>Übernimmt beim ersten Start einmalig den SnipSnip-Datenordner (Einstellungen, Upload-Verlauf).</summary>
    internal static class SettingsMigration
    {
        /// <returns>true, wenn übernommen wurde.</returns>
        public static bool Run()
        {
            string source = AppInfo.LegacyDataDir, target = AppInfo.DataDir;
            if (SamePath(source, target) || Directory.Exists(target) || !Directory.Exists(source)) return false;

            try
            {
                CopyDirectory(source, target);
            }
            catch
            {
                try { Directory.Delete(target, true); } catch { } // nichts Halbes zurücklassen; nächster Start versucht es erneut
                return false;
            }

            try { AdjustSettings(); } catch { /* Ordner-Anpassung ist nicht kritisch */ }
            try { if (Autostart.IsEnabled(AppInfo.LegacyName)) Autostart.Set(true); } catch { }
            return true;
        }

        static void CopyDirectory(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (var file in Directory.GetFiles(from))
                File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
            foreach (var dir in Directory.GetDirectories(from))
                CopyDirectory(dir, Path.Combine(to, Path.GetFileName(dir)));
        }

        static void AdjustSettings()
        {
            string file = Path.Combine(AppInfo.DataDir, "settings.json");
            if (!File.Exists(file)) return;
            AppSettings? s;
            try { s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(file), AppSettings.Json); }
            catch (JsonException) { return; } // kaputte Datei bleibt; AppSettings.Load nimmt dann Standardwerte
            if (s == null) return;
            s.SaveFolder = Switch(s.SaveFolder, AppInfo.LegacyDefaultPicturesDir, AppInfo.DefaultPicturesDir);
            s.VideoFolder = Switch(s.VideoFolder, AppInfo.LegacyDefaultVideosDir, AppInfo.DefaultVideosDir);
            s.Save();
        }

        /// <summary>
        /// Alter Standardordner -> neuer Standardordner, aber nur, wenn im alten nichts liegt.
        /// Sonst wären vorhandene Bilder oder Studio-Projekte plötzlich „verschwunden“.
        /// </summary>
        internal static string Switch(string current, string legacyDefault, string newDefault)
        {
            if (string.IsNullOrWhiteSpace(current) || !SamePath(current, legacyDefault)) return current;
            bool hasContent = Directory.Exists(legacyDefault) && Directory.EnumerateFileSystemEntries(legacyDefault).Any();
            return hasContent ? current : newDefault;
        }

        static bool SamePath(string a, string b) =>
            string.Equals(Path.GetFullPath(a).TrimEnd('\\'), Path.GetFullPath(b).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
    }
}
```

- [ ] **Step 3: Aufruf beim Start** – in `App.xaml.cs` `OnStartup`, direkt nach dem `--render-docs`-Block (vor `// MCP-Server …`):

```csharp
            SettingsMigration.Run(); // einmalig: SnipSnip-Daten übernehmen (vor jedem Laden der Einstellungen)
```

- [ ] **Step 4: Tests**

```powershell
powershell -ExecutionPolicy Bypass -File tools/test.ps1 -E2E
```
Expected: alle PASS (E2E unberührt, weil dort `roaming` schon existiert).

- [ ] **Step 5: Commit**

```powershell
git add Core/SettingsMigration.cs App.xaml.cs tests/Cutter.Tests
git commit -m "Einstellungen von SnipSnip einmalig übernehmen" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 12: README, LICENSE, Release-Workflow und Doku-Bilder

**Files:**
- Modify: `README.md`, `LICENSE`, `.github/workflows/release.yml`, `docs/images/*.png` (neu gerendert)

- [ ] **Step 1: LICENSE** – nach `Copyright (c) 2026 Nils Kleinert` eine Zeile ergänzen:

```
Copyright (c) 2026 Christian Lendle
```

- [ ] **Step 2: README**
  - Überschrift `# SnipSnip` → `# Cutter`; Logo-/Bild-Alt-Texte `SnipSnip` → `Cutter`.
  - Direkt unter der Überschrift einfügen:
    ```markdown
    > Cutter basiert auf [SnipSnip](https://github.com/nils-kt/SnipSnip) von Nils Kleinert (MIT-Lizenz).
    ```
  - Alle übrigen „SnipSnip“ → „Cutter“, **außer** der Endung `.snipsnip` und dem Basis-Hinweis.
  - MCP: `claude mcp add cutter -- "C:\Pfad\zu\Cutter.exe" --mcp`, JSON-Schlüssel `"cutter"`, Tool `open_in_cutter`.
  - Download-ZIPs: `Cutter-x.y.z-win-x64.zip`, `Cutter-x.y.z-win-arm64.zip`, `Cutter-x.y.z-win-x64-requires-dotnet10.zip`.
  - Datenordner: `%APPDATA%\Cutter` (bei erster Nutzung werden Einstellungen aus `%APPDATA%\SnipSnip` übernommen).
  - Bauen-Abschnitt ersetzen durch:
    ````markdown
    ```powershell
    git clone https://github.com/ChristianLendle/Cutter.git
    cd Cutter
    dotnet build Cutter.slnx
    dotnet run --project Cutter.csproj
    ```

    Tests:

    ```powershell
    .\tools\test.ps1          # Unit- und Komponententests (Sekunden)
    .\tools\test.ps1 -E2E     # zusätzlich End-to-End – steuert Maus und Tastatur
    ```

    Im Testmodus (Umgebungsvariable `CUTTER_DATA_DIR`) nutzt Cutter nur diesen Ordner und `HKCU\Software\Cutter.Test` – echte Einstellungen, Autostart und Druck-Taste bleiben unberührt.
    ````
  - Publish-Befehl: `dotnet publish Cutter.csproj -c Release -r win-x64 …` (Rest gleich).
  - Doku-Bilder: `dotnet run --project Cutter.csproj -- --render-docs docs/images`.
  - Ordnerübersicht um `tests/  Unit-, Komponenten- und E2E-Tests` und `tools/test.ps1` ergänzen; CI-Zeile: „CI (Build, Tests, Render, Test-EXE) und Release“.
  - „vor einem PR `dotnet build` ausführen“ → „vor einem PR `.\tools\test.ps1 -E2E` ausführen“.

Kontrolle:
```powershell
rg -n "SnipSnip" README.md
```
Expected: nur noch der Basis-Hinweis.

- [ ] **Step 3: `release.yml`** – den Schritt „Publish“ und „Create GitHub release“ ersetzen; vor „Publish“ einen Testschritt einfügen:

```yaml
      - name: Unit- und Komponententests
        run: dotnet test tests/Cutter.Tests/Cutter.Tests.csproj -c Release --blame-hang-timeout 3m

      - name: Publish
        shell: pwsh
        run: |
          $v = '${{ steps.version.outputs.version }}'
          New-Item -ItemType Directory -Force dist | Out-Null
          $common = @('-c', 'Release', '-p:PublishSingleFile=true', "-p:Version=$v", '-p:DebugType=none')

          # Eigenständig (keine .NET-Installation nötig)
          foreach ($rid in 'win-x64', 'win-arm64') {
            dotnet publish Cutter.csproj @common -r $rid --self-contained true `
              -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o "out/$rid"
            if ($LASTEXITCODE -ne 0) { throw "publish $rid failed" }
            Compress-Archive -Path "out/$rid/Cutter.exe" -DestinationPath "dist/Cutter-$v-$rid.zip"
          }

          # Klein (benötigt die .NET 10 Desktop Runtime)
          dotnet publish Cutter.csproj @common -r win-x64 --self-contained false -o out/fd
          if ($LASTEXITCODE -ne 0) { throw 'publish framework-dependent failed' }
          Compress-Archive -Path out/fd/Cutter.exe -DestinationPath "dist/Cutter-$v-win-x64-requires-dotnet10.zip"

          Get-ChildItem dist/*.zip | ForEach-Object {
            "$((Get-FileHash $_ -Algorithm SHA256).Hash.ToLower())  $($_.Name)"
          } | Set-Content dist/SHA256SUMS.txt
          Get-Content dist/SHA256SUMS.txt

      - name: Create GitHub release
        uses: softprops/action-gh-release@v2
        with:
          name: Cutter ${{ steps.version.outputs.version }}
          files: dist/*
          generate_release_notes: true
          prerelease: ${{ contains(github.ref_name, '-') }}
```

- [ ] **Step 4: Doku-Bilder neu rendern und ansehen**

```powershell
dotnet run --project Cutter.csproj -c Release -- --render-docs docs/images
git status --short docs/images
```
Expected: geänderte PNGs; `settings.png`, `editor.png`, `studio.png` mit dem Read-Werkzeug ansehen – Titel zeigen „Cutter“, sonst keine Layoutfehler.

- [ ] **Step 5: Commit**

```powershell
git add README.md LICENSE .github/workflows/release.yml docs/images
git commit -m "Doku und Release auf Cutter umgestellt, Basis SnipSnip genannt" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 13: Abschluss und Übergabe zur Abnahme

- [ ] **Step 1: Volllauf aus sauberem Zustand**

```powershell
Remove-Item -Recurse -Force bin, obj, tests/*/bin, tests/*/obj -ErrorAction SilentlyContinue
powershell -ExecutionPolicy Bypass -File tools/test.ps1 -E2E -Configuration Release
git status --short
```
Expected: alles PASS, Arbeitsverzeichnis sauber. Mit superpowers:verification-before-completion die Ausgabe belegen.

- [ ] **Step 2: Code-Review** – superpowers:requesting-code-review für den gesamten Branch gegen `origin/main`; Befunde mit superpowers:receiving-code-review bearbeiten.

- [ ] **Step 3: Christian fragen**, ob Branch gepusht und der PR gegen `ChristianLendle/Cutter` `main` geöffnet werden darf. Erst nach „ja“:

```powershell
git push -u origin HEAD:schritt-0-fundament
gh pr create --repo ChristianLendle/Cutter --base main --head schritt-0-fundament --title "Schritt 0: Testinfrastruktur, Testmodus, Umbenennung in Cutter" --body-file artifacts/pr-body.md
```
Vorher `artifacts/pr-body.md` schreiben (Ordner ist ignoriert): Ziel, die drei Phasen, wie man testet (`tools/test.ps1 -E2E`), Abnahme-Checkliste aus Step 4, letzte Zeile `🤖 Generated with [Claude Code](https://claude.com/claude-code)`.

- [ ] **Step 4: CI prüfen und Abnahme durch Christian**
  - CI grün (Build, Unit/Komponenten, E2E, Render, Publish).
  - Artefakt `docs-images` ansehen.
  - Christian lädt `Cutter-PR-<nr>` herunter und prüft: Start, Pause-Taste → Overlay, Esc schließt, Rechteck → Editor, alte SnipSnip-Einstellungen übernommen (z. B. eigenes Kürzel).
  - Erst nach seinem OK ist Schritt 0 fertig; danach Spezifikation für Schritt 1.
