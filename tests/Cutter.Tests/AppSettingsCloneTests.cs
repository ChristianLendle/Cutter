using SnipSnip;
using Xunit;

namespace Cutter.Tests
{
    public class AppSettingsCloneTests
    {
        [Fact]
        public void Clone_is_a_deep_independent_copy()
        {
            var a = new AppSettings { HotkeyVk = 0x2C };
            a.StudioPresets["Vorlage"] = new StudioStyle();

            var b = a.Clone();
            b.HotkeyVk = 0x13;
            b.StudioPresets.Clear();

            Assert.Equal(0x2C, a.HotkeyVk);
            Assert.Single(a.StudioPresets);
        }
    }
}
