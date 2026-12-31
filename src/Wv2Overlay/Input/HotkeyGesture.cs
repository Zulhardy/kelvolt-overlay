using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows.Input;

namespace Wv2Overlay.Input
{
    /// <summary>Same bit values as Win32 MOD_ALT / MOD_CONTROL / MOD_SHIFT / MOD_WIN.</summary>
    [Flags]
    public enum HotkeyModifiers : uint { None = 0, Alt = 1, Ctrl = 2, Shift = 4, Win = 8 }

    /// <summary>What else a shortcut can do; each has a row of its own under Controls.</summary>
    public enum HotkeyAction { OpacityUp, OpacityDown, TileUp, TileDown, AlarmSound, Alerts, ShowAs }

    /// <summary>A global hotkey such as "Ctrl+Alt+O": modifiers plus one key. Needs Ctrl, Alt or Win so it cannot hijack typing.</summary>
    public readonly record struct HotkeyGesture(HotkeyModifiers Modifiers, Key Key)
    {
        private static readonly Dictionary<string, Key> Aliases = new Dictionary<string, Key>(StringComparer.OrdinalIgnoreCase)
        {
            ["Enter"] = Key.Return, ["Esc"] = Key.Escape, ["PageUp"] = Key.Prior, ["PageDown"] = Key.Next,
            ["Ins"] = Key.Insert, ["Del"] = Key.Delete,
        };

        private static bool IsModifierOrNonKey(Key k) => k is Key.None or Key.System or Key.ImeProcessed or Key.DeadCharProcessed
            or Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin;

        public int VirtualKey => KeyInterop.VirtualKeyFromKey(Key);

        public bool IsValid => (Modifiers & (HotkeyModifiers.Ctrl | HotkeyModifiers.Alt | HotkeyModifiers.Win)) != 0
                               && !IsModifierOrNonKey(Key) && VirtualKey != 0;

        /// <summary>Builds a gesture from a key press. False for a modifier pressed on its own.</summary>
        public static bool TryFromKey(ModifierKeys modifiers, Key key, out HotkeyGesture gesture)
        {
            gesture = default;
            if (IsModifierOrNonKey(key)) return false;
            gesture = new HotkeyGesture((HotkeyModifiers)(uint)modifiers, key);
            return true;
        }

        public static bool TryParse(string? text, out HotkeyGesture gesture)
        {
            gesture = default;
            if (string.IsNullOrWhiteSpace(text)) return false;
            var parts = text.Split('+');
            var mods = HotkeyModifiers.None;
            for (int i = 0; i < parts.Length - 1; i++)
            {
                switch (parts[i].Trim().ToLowerInvariant())
                {
                    case "ctrl": case "control": mods |= HotkeyModifiers.Ctrl; break;
                    case "alt": mods |= HotkeyModifiers.Alt; break;
                    case "shift": mods |= HotkeyModifiers.Shift; break;
                    case "win": case "windows": mods |= HotkeyModifiers.Win; break;
                    default: return false;
                }
            }
            if (!TryParseKey(parts[^1].Trim(), out var key)) return false;
            gesture = new HotkeyGesture(mods, key);
            return gesture.IsValid;
        }

        private static bool TryParseKey(string name, out Key key)
        {
            key = Key.None;
            if (name.Length == 0) return false;
            if (name.Length == 1 && name[0] >= '0' && name[0] <= '9') { key = Key.D0 + (name[0] - '0'); return true; }
            var num = Regex.Match(name, @"^Num([0-9])$", RegexOptions.IgnoreCase);
            if (num.Success) { key = Key.NumPad0 + (num.Groups[1].Value[0] - '0'); return true; }
            if (Aliases.TryGetValue(name, out key)) return true;
            if (char.IsDigit(name[0])) return false;                       // Enum.TryParse would accept "42" as a number
            return Enum.TryParse(name, true, out key) && Enum.IsDefined(typeof(Key), key) && !IsModifierOrNonKey(key);
        }

        public override string ToString()
        {
            var parts = new List<string>();
            if ((Modifiers & HotkeyModifiers.Ctrl) != 0) parts.Add("Ctrl");
            if ((Modifiers & HotkeyModifiers.Alt) != 0) parts.Add("Alt");
            if ((Modifiers & HotkeyModifiers.Shift) != 0) parts.Add("Shift");
            if ((Modifiers & HotkeyModifiers.Win) != 0) parts.Add("Win");
            parts.Add(KeyName(Key));
            return string.Join("+", parts);
        }

        private static string KeyName(Key k)
        {
            if (k >= Key.D0 && k <= Key.D9) return ((int)(k - Key.D0)).ToString();
            if (k >= Key.NumPad0 && k <= Key.NumPad9) return "Num" + (int)(k - Key.NumPad0);
            return k switch
            {
                Key.Prior => "PageUp", Key.Next => "PageDown", Key.Return => "Enter", Key.Escape => "Esc",
                _ => k.ToString(),
            };
        }
    }

    /// <summary>One setting for the four overlays: the keys for overlay 1, the numbers 2 to 4 follow with the same Ctrl, Alt, Shift or Win.</summary>
    public static class PieceHotkeys
    {
        /// <summary>The keys that hide or show an overlay (0 to 3); empty when they are off.</summary>
        public static string Of(string first, int piece) =>
            HotkeyGesture.TryParse(first, out var g) ? new HotkeyGesture(g.Modifiers, Key.D1 + piece).ToString() : "";

        /// <summary>All four, as written on their button.</summary>
        public static string Range(string first) => Of(first, 0) is { Length: > 0 } one ? one + " \u2026 4" : "";
    }
}
