using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using SnipSnip;
using Xunit;
using Xunit.Abstractions;

namespace Cutter.Tests
{
    public class TempDetectionTests : IDisposable
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetShortPathNameW")]
        static extern uint GetShortPathName(string longPath, StringBuilder shortPath, uint size);

        readonly ITestOutputHelper output;
        string? folder;
        public TempDetectionTests(ITestOutputHelper output) => this.output = output;

        public void Dispose()
        {
            AppInfo.ProcessPathProvider = () => Environment.ProcessPath;
            if (folder != null && Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        [Fact]
        public void Short_and_long_forms_of_a_temp_path_are_both_detected()
        {
            folder = Path.Combine(Path.GetTempPath(), "CutterShortPathTest_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            string longExe = Path.Combine(folder, "Cutter.exe");
            File.WriteAllText(longExe, "dummy");

            var sb = new StringBuilder(1024);
            uint n = GetShortPathName(folder, sb, (uint)sb.Capacity);
            string shortDir = n > 0 ? sb.ToString() : folder;
            string shortExe = Path.Combine(shortDir, "Cutter.exe");
            bool differ = !string.Equals(shortExe, longExe, StringComparison.OrdinalIgnoreCase);
            output.WriteLine($"8.3 generiert: {differ} (lang={longExe}, kurz={shortExe})");

            AppInfo.ProcessPathProvider = () => longExe;
            Assert.True(AppInfo.IsRunningFromTemp, "lange Form");
            AppInfo.ProcessPathProvider = () => shortExe;
            Assert.True(AppInfo.IsRunningFromTemp, "kurze Form");
        }

        [Fact]
        public void Program_files_path_is_not_temp()
        {
            AppInfo.ProcessPathProvider = () => @"C:\Program Files\Cutter\Cutter.exe";
            Assert.False(AppInfo.IsRunningFromTemp);
        }

        [Fact]
        public void Unknown_path_counts_as_temp()
        {
            AppInfo.ProcessPathProvider = () => null;
            Assert.True(AppInfo.IsRunningFromTemp);
        }
    }
}
