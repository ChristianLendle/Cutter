using System;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace SnipSnip
{
    /// <summary>Übernimmt beim ersten Start einmalig den SnipSnip-Datenordner (Einstellungen, Upload-Verlauf).</summary>
    internal static class SettingsMigration
    {
        /// <summary>Test-Naht: wird zwischen Kopieren und Verschieben aufgerufen.</summary>
        internal static Action? BeforeMove;

        /// <returns>true, wenn übernommen wurde.</returns>
        public static bool Run()
        {
            try
            {
                string source = AppInfo.LegacyDataDir, target = AppInfo.DataDir;
                if (SamePath(source, target) || Directory.Exists(target) || !Directory.Exists(source)) return false;

                // In einen eigenen Nachbarordner kopieren und erst am Ende atomar umbenennen:
                // gleichzeitige Starts teilen sich nie einen Zwischenstand, und der Zielordner wird nie gelöscht.
                string temp = target.TrimEnd('\\', '/') + ".migrating-" + Guid.NewGuid().ToString("N");
                try
                {
                    CopyDirectory(source, temp);
                    BeforeMove?.Invoke();
                    Directory.Move(temp, target); // scheitert, wenn das Ziel inzwischen existiert (anderer Prozess war schneller)
                }
                catch
                {
                    try { Directory.Delete(temp, true); } catch { } // nur den eigenen Zwischenordner; nächster Start versucht es erneut
                    return false;
                }

                try { AdjustSettings(); } catch { /* Ordner-Anpassung ist nicht kritisch */ }
                // Nicht aus %TEMP% heraus: Der Pfad verschwindet, und der alte SnipSnip-Eintrag ginge verloren.
                try { if (!AppInfo.IsRunningFromTemp && Autostart.IsEnabled(AppInfo.LegacyName)) Autostart.Set(true); } catch { }
                return true;
            }
            catch
            {
                return false;
            }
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
