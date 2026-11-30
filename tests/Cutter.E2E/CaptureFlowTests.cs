using System;
using System.Drawing;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using Xunit;

namespace Cutter.E2E
{
    public class CaptureFlowTests
    {
        static readonly TimeSpan OverlayTimeout = TimeSpan.FromSeconds(3);
        static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(2);

        static Point ScreenCenter()
        {
            var (w, h) = Win32.PrimaryScreen();
            return new Point(w / 2, h / 2);
        }

        [Fact]
        public void Hotkey_opens_the_overlay_and_escape_closes_it()
        {
            using var s = new CutterSession();
            s.Start();
            s.PressHotkey();
            s.WaitForOverlay(OverlayTimeout);
            s.AssertAliveAndResponsive();

            Keyboard.Type(VirtualKeyShort.ESCAPE);
            s.WaitForNoWindow(AppUnderTest.OverlayTitle, CloseTimeout);
            s.AssertAliveAndResponsive();
            s.AssertNoCrash();
        }

        [Fact]
        public void Right_click_closes_the_overlay()
        {
            using var s = new CutterSession();
            s.Start();
            s.PressHotkey();
            s.WaitForOverlay(OverlayTimeout);

            Mouse.Click(ScreenCenter(), MouseButton.Right);
            s.WaitForNoWindow(AppUnderTest.OverlayTitle, CloseTimeout);
            s.AssertAliveAndResponsive();
            s.AssertNoCrash();
        }

        [Fact]
        public void Dragging_a_rectangle_opens_the_editor_and_closing_it_keeps_cutter_running()
        {
            using var s = new CutterSession();
            s.Start();
            s.PressHotkey();
            s.WaitForOverlay(OverlayTimeout);

            var (w, h) = Win32.PrimaryScreen();
            var from = new Point(w / 4, h / 2 - 50);
            var to = new Point(w / 4 + 300, h / 2 + 150);
            Mouse.MoveTo(from);
            Mouse.Down(MouseButton.Left);
            Mouse.MoveTo(to);
            Mouse.Up(MouseButton.Left);

            IntPtr editor = s.WaitForWindow(AppUnderTest.EditorTitle, TimeSpan.FromSeconds(5));
            s.WaitForNoWindow(AppUnderTest.OverlayTitle, CloseTimeout);
            s.AssertAliveAndResponsive();

            s.CloseWindowExpectingNoPrompt(editor, AppUnderTest.EditorTitle, CloseTimeout);
            s.AssertAliveAndResponsive();
            s.AssertNoCrash();
        }

        [Fact]
        public void Second_start_exits_and_signals_the_running_instance()
        {
            using var s = new CutterSession();
            s.Start();

            using var second = s.Launch("--tray");
            if (!second.WaitForExit(5000))
            {
                try { second.Kill(true); } catch { }
                s.Fail("Zweite Instanz hat sich nicht beendet");
            }
            if (second.ExitCode != 0) s.Fail($"Zweite Instanz endete mit Exit-Code {second.ExitCode} statt 0");
            s.AssertAliveAndResponsive();

            // Das Signal der zweiten Instanz startet in der ersten eine Aufnahme.
            // Schließen per Rechtsklick: Die erste Instanz hat keine Tastatureingabe erhalten und ist evtl. nicht im Vordergrund.
            s.WaitForOverlay(OverlayTimeout);
            Mouse.Click(ScreenCenter(), MouseButton.Right);
            s.WaitForNoWindow(AppUnderTest.OverlayTitle, CloseTimeout);
            s.AssertNoCrash();
        }
    }
}
