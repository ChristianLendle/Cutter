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
