using System;
using System.IO;
using Cutter.Tests.TestSupport;
using SnipSnip;
using Xunit;

namespace Cutter.Tests
{
    public class TestModeTests
    {
        [Fact]
        public void LogCrash_appends_to_crash_log_in_test_mode()
        {
            using var t = new TestDataDir();
            TestMode.LogCrash("Dispatcher", new InvalidOperationException("eins"));
            TestMode.LogCrash("Task", new InvalidOperationException("zwei"));
            string log = File.ReadAllText(AppInfo.CrashLogPath);
            Assert.Contains("Dispatcher", log);
            Assert.Contains("eins", log);
            Assert.Contains("zwei", log);
        }

        [Fact]
        public void LogCrash_does_nothing_in_normal_mode()
        {
            using var n = new NormalMode();
            TestMode.LogCrash("Dispatcher", new Exception("x")); // darf nicht werfen
        }

        [Theory]
        [InlineData(true, "hotkey-ok")]
        [InlineData(false, "hotkey-failed")]
        public void SignalReady_writes_marker(bool ok, string expected)
        {
            using var t = new TestDataDir();
            TestMode.SignalReady(ok);
            Assert.Equal(expected, File.ReadAllText(AppInfo.ReadyMarkerPath));
        }
    }
}
