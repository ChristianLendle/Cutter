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
        public const string Name = "Cutter";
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

        /// <summary>Nur für Unit-Tests: Pfad der laufenden EXE.</summary>
        internal static Func<string?> ProcessPathProvider { get; set; } = () => Environment.ProcessPath;

        public static string? ExePath => ProcessPathProvider();

        /// <summary>
        /// true, wenn der Pfad der EXE unbekannt ist oder unter %TEMP% liegt (z. B. direkt aus einem ZIP gestartet).
        /// Solche Pfade verschwinden wieder und dürfen nirgends dauerhaft eingetragen werden.
        /// </summary>
        public static bool IsRunningFromTemp
        {
            get
            {
                string? exe = ExePath;
                if (exe == null) return true;
                string dir = LongPath(Path.GetDirectoryName(Path.GetFullPath(exe)) ?? exe);
                string temp = LongPath(Path.GetTempPath());
                return (dir + Path.DirectorySeparatorChar).StartsWith(
                    temp.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
            }
        }

        /// <summary>Löst 8.3-Kurznamen (z. B. CHRIST~1) auf; bei Fehlern (Pfad existiert nicht) nur vollqualifiziert.</summary>
        static string LongPath(string path)
        {
            string full = Path.GetFullPath(path);
            var sb = new StringBuilder(1024);
            uint n = Native.GetLongPathName(full, sb, (uint)sb.Capacity);
            return n > 0 && n < sb.Capacity ? sb.ToString() : full;
        }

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
