using System;
using System.IO;
using Cutter.Tests.TestSupport;
using SnipSnip;
using Xunit;

namespace Cutter.Tests
{
    public class SettingsWindowTests : IDisposable
    {
        readonly TestDataDir dir = new();
        public void Dispose() => dir.Dispose();

        [Fact]
        public void Changing_a_field_and_saving_writes_it_to_the_test_folder()
        {
            WpfHost.Run(() =>
            {
                App.Settings = new AppSettings { CopyToClipboard = true };
                var w = new SettingsWindow();
                try
                {
                    Assert.True(w.CopyCheck.IsChecked);
                    w.CopyCheck.IsChecked = false;
                    w.CollectSettings().Save();
                }
                finally { w.Close(); }
            });

            Assert.True(File.Exists(Path.Combine(dir.Root, "roaming", "settings.json")));
            Assert.False(AppSettings.Load().CopyToClipboard);
        }
    }
}
