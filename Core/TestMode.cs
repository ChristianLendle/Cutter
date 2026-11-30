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
            try
            {
                Directory.CreateDirectory(AppInfo.TestRoot!);
                File.WriteAllText(AppInfo.ReadyMarkerPath, hotkeyOk ? "hotkey-ok" : "hotkey-failed");
            }
            catch { }
        }
    }
}
