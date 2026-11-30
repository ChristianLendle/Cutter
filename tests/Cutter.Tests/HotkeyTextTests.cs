using System.Windows.Input;
using SnipSnip;
using Xunit;

namespace Cutter.Tests
{
    public class HotkeyTextTests
    {
        const int Alt = 0x1, Ctrl = 0x2, Shift = 0x4, Win = 0x8;

        [Theory]
        [InlineData(0x13, 0, "Pause")]
        [InlineData(0x2C, 0, "Druck")]
        [InlineData(0x53, Ctrl | Shift, "Strg + Umschalt + S")]
        [InlineData(0x31, Alt, "Alt + 1")]
        [InlineData(0x21, 0, "Bild ↑")]
        [InlineData(0x7B, Ctrl | Alt | Shift | Win, "Strg + Alt + Umschalt + Win + F12")]
        public void Describe_uses_german_key_names(int vk, int mods, string expected)
            => Assert.Equal(expected, HotkeyText.Describe(vk, mods));

        [Fact]
        public void ModsFromKeyboard_maps_wpf_modifiers()
            => Assert.Equal(Ctrl | Alt, HotkeyText.ModsFromKeyboard(ModifierKeys.Control | ModifierKeys.Alt));
    }
}
