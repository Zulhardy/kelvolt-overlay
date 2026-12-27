using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Wv2Overlay.Ui
{
    /// <summary>Makes a window ignore the mouse (clicks fall through to the window underneath), or the keyboard focus.</summary>
    public static class ClickThrough
    {
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_LAYERED = 0x00080000;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        public static void Set(Window window, bool on)
        {
            IntPtr hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero) return;
            int style = GetWindowLong(hwnd, GWL_EXSTYLE);
            style = on ? style | WS_EX_TRANSPARENT | WS_EX_LAYERED : style & ~WS_EX_TRANSPARENT;
            SetWindowLong(hwnd, GWL_EXSTYLE, style);
        }

        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

        /// <summary>Above the menus and popups that are on top already, without taking the focus.</summary>
        public static void BringToFront(Window window)
        {
            IntPtr hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd != IntPtr.Zero) SetWindowPos(hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);      // keep size and place, do not activate
        }

        /// <summary>A click on the window works, but leaves the keyboard focus with the program that has it. For a window that has its handle.</summary>
        public static void KeepFocusElsewhere(Window window)
        {
            IntPtr hwnd = new WindowInteropHelper(window).Handle;
            SetWindowLong(hwnd, GWL_EXSTYLE, GetWindowLong(hwnd, GWL_EXSTYLE) | WS_EX_NOACTIVATE);
        }

        public static bool KeepsFocusElsewhere(Window window) => (GetWindowLong(new WindowInteropHelper(window).Handle, GWL_EXSTYLE) & WS_EX_NOACTIVATE) != 0;
    }
}
