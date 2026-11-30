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
