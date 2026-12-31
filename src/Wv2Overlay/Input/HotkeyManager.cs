using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace Wv2Overlay.Input
{
    /// <summary>System-wide hotkeys through RegisterHotKey, delivered to a hidden message-only window (works while a game has focus).</summary>
    public sealed class HotkeyManager : IDisposable
    {
        private const int WM_HOTKEY = 0x0312;
        private const uint MOD_NOREPEAT = 0x4000;
        private static readonly IntPtr HWND_MESSAGE = new IntPtr(-3);

        [DllImport("user32.dll", SetLastError = true)] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint vk);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private readonly HwndSource _source;
        private readonly Dictionary<int, HotkeyGesture> _registered = new Dictionary<int, HotkeyGesture>();

        public HotkeyManager()
        {
            _source = new HwndSource(new HwndSourceParameters("Wv2OverlayHotkeys") { ParentWindow = HWND_MESSAGE, Width = 0, Height = 0, WindowStyle = 0 });
            _source.AddHook(Hook);
        }

        /// <summary>Raised on the UI thread with the id that was registered.</summary>
        public event Action<int>? Pressed;

        /// <summary>Registers (or re-registers) the id. False when the combination is invalid or already used by another program.</summary>
        public bool Register(int id, HotkeyGesture gesture)
        {
            Unregister(id);
            if (!gesture.IsValid) return false;
            if (!RegisterHotKey(_source.Handle, id, (uint)gesture.Modifiers | MOD_NOREPEAT, (uint)gesture.VirtualKey)) return false;
            _registered.Add(id, gesture);
            return true;
        }

        /// <summary>Whether one of this app's own ids has these keys.</summary>
        public bool Holds(HotkeyGesture gesture) => _registered.ContainsValue(gesture);

        public void Unregister(int id)
        {
            if (_registered.Remove(id)) UnregisterHotKey(_source.Handle, id);
        }

        private IntPtr Hook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_HOTKEY) { Pressed?.Invoke(wParam.ToInt32()); handled = true; }
            return IntPtr.Zero;
        }

        public void Dispose()
        {
            foreach (var id in new List<int>(_registered.Keys)) Unregister(id);
            _source.RemoveHook(Hook);
            _source.Dispose();
        }
    }
}
