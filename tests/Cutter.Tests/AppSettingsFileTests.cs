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
