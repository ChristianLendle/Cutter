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
