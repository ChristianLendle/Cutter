using System;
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
            object? Read() { using var k = Registry.CurrentUser.OpenSubKey(Autostart.RunKey); return k?.GetValue(AppInfo.Name); }
            var before = Read();
            Autostart.Set(before == null);
            Assert.Equal(before, Read());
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
