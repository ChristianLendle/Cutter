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
            string marker = File.ReadAllText(ready).Trim();
            if (marker != "hotkey-ok") Fail($"Bereit-Marker ist \"{marker}\" statt \"hotkey-ok\" (Kürzel nicht registriert?). {Describe()}");
        }

        public void PressHotkey() =>
            Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.ALT, VirtualKeyShort.F12);

        IntPtr Find(string title) => Win32.VisibleWindows(Process!.Id).FirstOrDefault(w => w.Title == title).Hwnd;

        public IntPtr WaitForWindow(string title, TimeSpan timeout)
        {
            IntPtr h = IntPtr.Zero;
            Until(() => (h = Find(title)) != IntPtr.Zero, timeout, $"Fenster „{title}“ ist nicht erschienen. {Describe()}");
            return h;
        }

        /// <summary>Zustand der Instanz für Fehlermeldungen: lebt sie noch, welche Fenster sind sichtbar?</summary>
        string Describe()
        {
            try
            {
                Process!.Refresh();
                if (Process.HasExited) return $"Prozess beendet (Exit-Code {Process.ExitCode}).";
                var titles = Win32.VisibleWindows(Process.Id).Select(w => $"„{w.Title}“ (Klasse {w.Class})");
                string dpi = Win32.DpiAwarenessSet ? "" : " WARNUNG: Testprozess konnte nicht PerMonitorV2-DPI-aware gemacht werden, Koordinaten evtl. virtualisiert.";
                return "Sichtbare Fenster: [" + string.Join(", ", titles) + $"]. Meldungsfenster (Klasse {Win32.DialogClass}) offen: {HasDialog()}." + dpi;
            }
            catch (Exception e) { return "Zustand unbekannt: " + e.Message; }
        }

        /// <summary>
        /// Wartet, bis das Auswahl-Fenster auf allen Monitoren sichtbar ist. Die Fenster erscheinen nacheinander;
        /// ein Klick, bevor das Fenster des Monitors unter der Maus steht, träfe die Anwendung darunter.
        /// </summary>
        public void WaitForOverlay(TimeSpan timeout) =>
            Until(() => Win32.VisibleWindows(Process!.Id).Count(w => w.Title == AppUnderTest.OverlayTitle) >= Win32.MonitorCount(),
                timeout, $"Auswahl-Fenster nicht auf allen {Win32.MonitorCount()} Monitoren erschienen. {Describe()}");

        public void WaitForNoWindow(string title, TimeSpan timeout) =>
            Until(() => Find(title) == IntPtr.Zero, timeout, $"Fenster „{title}“ ist offen geblieben. {Describe()}");

        bool HasDialog() => Win32.VisibleWindows(Process!.Id).Any(w => w.Class == Win32.DialogClass);

        /// <summary>
        /// Schließt ein Fenster per WM_CLOSE. Erscheint stattdessen ein Meldungsfenster (z. B. „ungespeicherte Änderungen“,
        /// gleicher Titel wie der Editor), schlägt der Test sofort mit klarer Ursache fehl statt im Timeout zu enden.
        /// </summary>
        public void CloseWindowExpectingNoPrompt(IntPtr hwnd, string title, TimeSpan timeout)
        {
            Win32.PostMessage(hwnd, Win32.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
            Until(() => HasDialog() || Find(title) == IntPtr.Zero, timeout, $"Fenster „{title}“ ist offen geblieben. {Describe()}");
            if (HasDialog())
                Fail($"Editor meldet ungespeicherte Änderungen direkt nach der Aufnahme – Eingaben der Auswahl sind im Editor gelandet. {Describe()}");
        }

        public void AssertAliveAndResponsive()
        {
            Process!.Refresh();
            if (Process.HasExited) Fail($"Cutter ist unerwartet beendet (Exit-Code {Process.ExitCode})");
            foreach (var (h, t, _) in Win32.VisibleWindows(Process.Id))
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
