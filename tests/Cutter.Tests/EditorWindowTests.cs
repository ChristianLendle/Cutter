using System;
using System.Windows;
using System.Windows.Media.Imaging;
using Cutter.Tests.TestSupport;
using SnipSnip;
using Xunit;

namespace Cutter.Tests
{
    public class EditorWindowTests : IDisposable
    {
        readonly TestDataDir dir = new();
        public void Dispose() => dir.Dispose();

        static readonly Rect Box = new(40, 30, 100, 50);

        /// <summary>Editor ohne Anzeige aufbauen und layouten (wie DocRenderer), Aktion ausführen, schließen.</summary>
        static T WithEditor<T>(BitmapSource img, Func<EditorWindow, T> act) => WpfHost.Run(() =>
        {
            var ed = new EditorWindow(img);
            try
            {
                var root = (FrameworkElement)ed.Content;
                ed.Content = null;
                root.Measure(new Size(1600, 1000));
                root.Arrange(new Rect(0, 0, 1600, 1000));
                root.UpdateLayout();
                return act(ed);
            }
            finally { ed.DocsClose(); }
        });

        [Fact]
        public void Render_without_annotations_returns_the_same_image()
        {
            var img = WpfHost.Run(() => TestImages.Pattern(320, 200));
            var output = WithEditor(img, ed => ed.RenderImage());
            WpfHost.Run(() =>
            {
                Assert.Equal(320, output.PixelWidth);
                Assert.Equal(200, output.PixelHeight);
                Assert.True(TestImages.MeanDiff(img, output) < 1.0);
            });
        }

        [Fact]
        public void Blackout_darkens_exactly_the_marked_area()
        {
            var img = WpfHost.Run(() => TestImages.Pattern(320, 200));
            var output = WithEditor(img, ed => { ed.DocsCensor(Box, Tool.Blackout, 0); return ed.RenderImage(); });
            WpfHost.Run(() =>
            {
                Assert.True(TestImages.AllDark(output, new Int32Rect(42, 32, 96, 46)), "Innen nicht geschwärzt");
                Assert.True(TestImages.MeanDiff(img, output, exclude: new Int32Rect(37, 27, 106, 56)) < 1.0, "Außen verändert");
            });
        }

        [Fact]
        public void Undo_restores_the_original()
        {
            var img = WpfHost.Run(() => TestImages.Pattern(320, 200));
            var output = WithEditor(img, ed => { ed.DocsCensor(Box, Tool.Blackout, 0); ed.DocsUndo(); return ed.RenderImage(); });
            WpfHost.Run(() => Assert.True(TestImages.MeanDiff(img, output) < 1.0));
        }
    }
}
