using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace Cutter.E2E
{
    internal static class Win32
    {
        delegate bool EnumProc(IntPtr hwnd, IntPtr lParam);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr lParam);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr hwnd, StringBuilder sb, int max);
        [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr hwnd, uint msg, IntPtr w, IntPtr l, uint flags, uint timeoutMs, out IntPtr result);
        [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hwnd, uint msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);

        public const uint WM_CLOSE = 0x0010;

        public static List<(IntPtr Hwnd, string Title)> VisibleWindows(int pid)
        {
            var list = new List<(IntPtr, string)>();
            EnumWindows((h, _) =>
            {
                GetWindowThreadProcessId(h, out uint p);
                if (p == pid && IsWindowVisible(h))
                {
                    var sb = new StringBuilder(256);
                    GetWindowText(h, sb, sb.Capacity);
                    list.Add((h, sb.ToString()));
                }
                return true;
            }, IntPtr.Zero);
            return list;
        }

        /// <summary>false, wenn das Fenster 2 s lang keine Nachrichten verarbeitet (hängt).</summary>
        public static bool IsResponsive(IntPtr hwnd) =>
            SendMessageTimeout(hwnd, 0 /* WM_NULL */, IntPtr.Zero, IntPtr.Zero, 0x0002 /* SMTO_ABORTIFHUNG */, 2000, out _) != IntPtr.Zero;

        public static (int Width, int Height) PrimaryScreen() => (GetSystemMetrics(0), GetSystemMetrics(1));
    }
}
