using System;
using System.IO;
using System.Text.Json;
using Cutter.Tests.TestSupport;
using SnipSnip;
using Xunit;

namespace Cutter.Tests
{
    public class SettingsMigrationTests : IDisposable
    {
        readonly TestDataDir dir = new();
        public void Dispose()
        {
            AppInfo.ProcessPathProvider = () => Environment.ProcessPath;
            UserRegistry.DeleteTestTree();
            dir.Dispose();
        }

        static void WriteLegacy(string file, string content)
        {
            Directory.CreateDirectory(AppInfo.LegacyDataDir);
            File.WriteAllText(Path.Combine(AppInfo.LegacyDataDir, file), content);
        }

        static string Json(Action<AppSettings> change)
        {
            var s = new AppSettings();
            change(s);
            return JsonSerializer.Serialize(s, AppSettings.Json);
        }

        [Fact]
        public void Copies_everything_when_the_target_is_missing()
        {
            WriteLegacy("settings.json", Json(s => s.HotkeyVk = 0x2C));
            WriteLegacy("uploads.json", "[]");
            Assert.True(SettingsMigration.Run());
            Assert.True(File.Exists(Path.Combine(AppInfo.DataDir, "uploads.json")));
            Assert.Equal(0x2C, AppSettings.Load().HotkeyVk);
            Assert.True(File.Exists(Path.Combine(AppInfo.LegacyDataDir, "settings.json")), "Quelle muss erhalten bleiben");
        }

        [Fact]
        public void Never_overwrites_an_existing_target()
        {
            Directory.CreateDirectory(AppInfo.DataDir);
            File.WriteAllText(Path.Combine(AppInfo.DataDir, "settings.json"), Json(s => s.HotkeyVk = 0x13));
            WriteLegacy("settings.json", Json(s => s.HotkeyVk = 0x2C));
            Assert.False(SettingsMigration.Run());
            Assert.Equal(0x13, AppSettings.Load().HotkeyVk);
        }

        [Fact]
        public void Second_run_does_nothing()
        {
            WriteLegacy("settings.json", Json(_ => { }));
            Assert.True(SettingsMigration.Run());
            Assert.False(SettingsMigration.Run());
        }

        static string[] TempFolders() =>
            Directory.GetDirectories(Path.GetDirectoryName(AppInfo.DataDir)!, "*.migrating-*");

        [Fact]
        public void Successful_run_leaves_no_temp_folder()
        {
            WriteLegacy("settings.json", Json(_ => { }));
            Assert.True(SettingsMigration.Run());
            Assert.Empty(TempFolders());
        }

        [Fact]
        public void Losing_the_race_keeps_the_existing_target_and_removes_the_temp_folder()
        {
            WriteLegacy("settings.json", Json(s => s.HotkeyVk = 0x2C));
            WriteLegacy("uploads.json", "[]");
            SettingsMigration.BeforeMove = () =>
            {
                Directory.CreateDirectory(AppInfo.DataDir);
                File.WriteAllText(Path.Combine(AppInfo.DataDir, "marker.txt"), "andere Instanz");
            };
            try { Assert.False(SettingsMigration.Run()); }
            finally { SettingsMigration.BeforeMove = null; }
            Assert.Equal("andere Instanz", File.ReadAllText(Path.Combine(AppInfo.DataDir, "marker.txt")));
            Assert.False(File.Exists(Path.Combine(AppInfo.DataDir, "settings.json")));
            Assert.Empty(TempFolders());
        }

        [Fact]
        public void Missing_source_does_nothing()
        {
            Assert.False(SettingsMigration.Run());
            Assert.False(Directory.Exists(AppInfo.DataDir));
        }

        [Fact]
        public void Corrupt_settings_are_copied_and_loading_falls_back_to_defaults()
        {
            WriteLegacy("settings.json", "{ kaputt");
            Assert.True(SettingsMigration.Run());
            Assert.Equal(0x13, AppSettings.Load().HotkeyVk);
        }

        [Fact]
        public void Locked_source_file_leaves_no_half_copied_target()
        {
            WriteLegacy("settings.json", Json(_ => { }));
            WriteLegacy("uploads.json", "[]");
            using (new FileStream(Path.Combine(AppInfo.LegacyDataDir, "uploads.json"), FileMode.Open, FileAccess.Read, FileShare.None))
                Assert.False(SettingsMigration.Run());
            Assert.False(Directory.Exists(AppInfo.DataDir));
            Assert.Empty(TempFolders());
        }

        [Fact]
        public void Empty_legacy_default_folders_switch_to_the_new_defaults()
        {
            WriteLegacy("settings.json", Json(s =>
            {
                s.SaveFolder = AppInfo.LegacyDefaultPicturesDir;
                s.VideoFolder = AppInfo.LegacyDefaultVideosDir;
            }));
            SettingsMigration.Run();
            var l = AppSettings.Load();
            Assert.Equal(AppInfo.DefaultPicturesDir, l.SaveFolder);
            Assert.Equal(AppInfo.DefaultVideosDir, l.VideoFolder);
        }

        [Fact]
        public void Legacy_default_folder_with_content_is_kept()
        {
            Directory.CreateDirectory(Path.Combine(AppInfo.LegacyDefaultVideosDir, "Projekte"));
            WriteLegacy("settings.json", Json(s => s.VideoFolder = AppInfo.LegacyDefaultVideosDir));
            SettingsMigration.Run();
            Assert.Equal(AppInfo.LegacyDefaultVideosDir, AppSettings.Load().VideoFolder);
        }

        [Fact]
        public void Custom_folders_are_kept()
        {
            WriteLegacy("settings.json", Json(s => s.SaveFolder = @"D:\Meine Bilder"));
            SettingsMigration.Run();
            Assert.Equal(@"D:\Meine Bilder", AppSettings.Load().SaveFolder);
        }

        [Fact]
        public void Legacy_autostart_is_replaced_by_Cutter()
        {
            AppInfo.ProcessPathProvider = () => @"C:\Programme\Cutter\Cutter.exe";
            using (var k = UserRegistry.Create(Autostart.RunKey)) k.SetValue(AppInfo.LegacyName, "\"C:\\alt\\SnipSnip.exe\" --tray");
            WriteLegacy("settings.json", Json(s => s.StartWithWindows = true));
            SettingsMigration.Run();
            Assert.False(Autostart.IsEnabled(AppInfo.LegacyName));
            Assert.True(Autostart.IsEnabled(AppInfo.Name));
        }

        [Fact]
        public void Legacy_autostart_is_kept_when_running_from_temp()
        {
            AppInfo.ProcessPathProvider = () => Path.Combine(Path.GetTempPath(), "zip", "Cutter.exe");
            using (var k = UserRegistry.Create(Autostart.RunKey)) k.SetValue(AppInfo.LegacyName, "\"C:\\alt\\SnipSnip.exe\" --tray");
            WriteLegacy("settings.json", Json(s => s.StartWithWindows = true));
            Assert.True(SettingsMigration.Run());
            Assert.True(Autostart.IsEnabled(AppInfo.LegacyName));
            Assert.False(Autostart.IsEnabled(AppInfo.Name));
        }
    }
}
