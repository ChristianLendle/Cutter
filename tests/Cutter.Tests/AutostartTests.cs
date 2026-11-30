using System;
using System.Linq;
using Cutter.Tests.TestSupport;
using Microsoft.Win32;
using SnipSnip;
using Xunit;

namespace Cutter.Tests
{
    public class AutostartTests : IDisposable
    {
        readonly TestDataDir dir = new();
        public void Dispose()
        {
            AppInfo.ProcessPathProvider = () => Environment.ProcessPath;
            UserRegistry.DeleteTestTree(); // braucht den Testordner noch -> vor dir.Dispose()
            dir.Dispose();
        }

        [Fact]
        public void MapPath_redirects_into_the_test_tree()
            => Assert.Equal($@"Software\Cutter.Test\{AppInfo.InstanceTag}\{Autostart.RunKey}", UserRegistry.MapPath(Autostart.RunKey));

        [Fact]
        public void MapPath_is_unchanged_in_normal_mode()
        {
            using var n = new NormalMode();
            Assert.Equal(Autostart.RunKey, UserRegistry.MapPath(Autostart.RunKey));
        }

        [Fact]
        public void Set_true_writes_a_tray_command()
        {
            Autostart.Set(true);
            using var key = UserRegistry.Open(Autostart.RunKey);
            Assert.NotNull(key);
            Assert.EndsWith("--tray", (string)key!.GetValue(AppInfo.Name)!);
            Assert.True(Autostart.IsEnabled(AppInfo.Name));
        }

        [Fact]
        public void Set_true_writes_the_seam_path()
        {
            AppInfo.ProcessPathProvider = () => @"C:\Programme\Cutter\Cutter.exe";
            Autostart.Set(true);
            using var key = UserRegistry.Open(Autostart.RunKey);
            Assert.Equal("\"C:\\Programme\\Cutter\\Cutter.exe\" --tray", (string)key!.GetValue(AppInfo.Name)!);
        }

        [Fact]
        public void Set_false_removes_the_value()
        {
            Autostart.Set(true);
            Autostart.Set(false);
            Assert.False(Autostart.IsEnabled(AppInfo.Name));
        }

        [Fact]
        public void Set_replaces_a_legacy_SnipSnip_value()
        {
            using (var k = UserRegistry.Create(Autostart.RunKey)) k.SetValue("SnipSnip", "\"C:\\alt\\SnipSnip.exe\" --tray");
            Autostart.Set(true);
            Assert.False(Autostart.IsEnabled("SnipSnip"));
            Assert.True(Autostart.IsEnabled("Cutter"));
        }

        [Fact]
        public void The_real_run_key_is_never_touched()
        {
            static string Snapshot()
            {
                using var k = Registry.CurrentUser.OpenSubKey(Autostart.RunKey);
                if (k == null) return "<kein Run-Schlüssel>";
                return string.Join("\n", k.GetValueNames().OrderBy(n => n, StringComparer.Ordinal)
                    .Select(n => $"{n}|{k.GetValueKind(n)}|{FormatValue(k.GetValue(n, null, RegistryValueOptions.DoNotExpandEnvironmentNames))}"));
            }
            static string FormatValue(object? v) => v switch
            {
                byte[] b => Convert.ToHexString(b),
                string[] a => string.Join("\u0001", a),
                _ => v?.ToString() ?? ""
            };
            var before = Snapshot();
            Autostart.Set(true);
            Assert.Equal(before, Snapshot());
            Autostart.Set(false);
            Assert.Equal(before, Snapshot());
        }

        [Fact]
        public void DeleteTestTree_removes_everything_of_this_run()
        {
            Autostart.Set(true);
            UserRegistry.DeleteTestTree();
            using var k = Registry.CurrentUser.OpenSubKey($@"{UserRegistry.TestBase}\{AppInfo.InstanceTag}");
            Assert.Null(k);
        }
    }
}
