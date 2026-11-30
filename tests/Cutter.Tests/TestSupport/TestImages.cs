using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Xunit;

namespace Cutter.Tests.TestSupport
{
    public static class TestImages
    {
        /// <summary>Deterministisches Testbild (Verläufe + 16-px-Schachbrett), 96 DPI.</summary>
        public static BitmapSource Pattern(int w, int h)
        {
            var px = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = (y * w + x) * 4;
                    px[i] = (byte)(x * 255 / w);
                    px[i + 1] = (byte)(y * 255 / h);
                    px[i + 2] = (byte)((x / 16 + y / 16) % 2 == 0 ? 200 : 60);
                    px[i + 3] = 255;
                }
            var b = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, px, w * 4);
            b.Freeze();
            return b;
        }

        public static byte[] Bgra(BitmapSource b)
        {
            var c = new FormatConvertedBitmap(b, PixelFormats.Bgra32, null, 0);
            var buf = new byte[c.PixelWidth * c.PixelHeight * 4];
            c.CopyPixels(buf, c.PixelWidth * 4, 0);
            return buf;
        }

        /// <summary>Mittlere absolute Abweichung der Farbkanäle (0–255), optional ohne einen Bereich.</summary>
        public static double MeanDiff(BitmapSource a, BitmapSource b, Int32Rect? exclude = null)
        {
            Assert.Equal(a.PixelWidth, b.PixelWidth);
            Assert.Equal(a.PixelHeight, b.PixelHeight);
            byte[] pa = Bgra(a), pb = Bgra(b);
            int w = a.PixelWidth, h = a.PixelHeight;
            double sum = 0; long n = 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (exclude is Int32Rect e && x >= e.X && x < e.X + e.Width && y >= e.Y && y < e.Y + e.Height) continue;
                    int i = (y * w + x) * 4;
                    for (int c = 0; c < 3; c++) sum += Math.Abs(pa[i + c] - pb[i + c]);
                    n += 3;
                }
            return n == 0 ? 0 : sum / n;
        }

        public static bool AllDark(BitmapSource b, Int32Rect r, byte max = 16)
        {
            byte[] p = Bgra(b);
            int w = b.PixelWidth;
            for (int y = r.Y; y < r.Y + r.Height; y++)
                for (int x = r.X; x < r.X + r.Width; x++)
                {
                    int i = (y * w + x) * 4;
                    if (p[i] > max || p[i + 1] > max || p[i + 2] > max) return false;
                }
            return true;
        }
    }
}
