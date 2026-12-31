using System.Runtime.InteropServices;
using System.Windows.Input;

namespace Wv2Overlay.Input
{
    /// <summary>The keys down right now, whichever program gets them. Asked only while a shortcut is being chosen.</summary>
    internal static class HeldKeys
    {
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vk);

        private static bool Down(int vk) => (GetAsyncKeyState(vk) & 0x8000) != 0;

        /// <summary>The modifiers and the first other key that are down; null when no other key is.</summary>
        public static (ModifierKeys, Key)? Read()
        {
            for (int vk = 0x08; vk <= 0xFE; vk++)
            {
                if (vk is >= 0x10 and <= 0x12 or 0x5B or 0x5C or >= 0xA0 and <= 0xA5 || !Down(vk)) continue;      // Shift, Ctrl, Alt, Win
                var key = KeyInterop.KeyFromVirtualKey(vk);
                if (key == Key.None) continue;
                var modifiers = ModifierKeys.None;
                if (Down(0x11)) modifiers |= ModifierKeys.Control;
                if (Down(0x12)) modifiers |= ModifierKeys.Alt;
                if (Down(0x10)) modifiers |= ModifierKeys.Shift;
                if (Down(0x5B) || Down(0x5C)) modifiers |= ModifierKeys.Windows;
                return (modifiers, key);
            }
            return null;
        }
    }
}
