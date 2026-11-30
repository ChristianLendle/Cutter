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
