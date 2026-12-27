using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Wv2Overlay.Ui
{
    /// <summary>The colours of the menus that are in use, for MenuStyles.xaml. It changes from dark to light by itself, wherever it is.</summary>
    public sealed class LiveColours : ResourceDictionary
    {
        public LiveColours() => MenuTheme.Add(this);
    }

    /// <summary>Whether the menus are dark or light. The overlay, its title bar and the alert windows are always dark: they are drawn over a game.</summary>
    public static class MenuTheme
    {
        // one set for each thread, as the tests have their windows on many
        [ThreadStatic] private static bool _light;
        [ThreadStatic] private static List<WeakReference<LiveColours>>? _inUse;
        [ThreadStatic] private static Action? _changed;
        [ThreadStatic] private static List<Window>? _open;

        public static bool IsLight => _light;

        /// <summary>The menus have just changed colour.</summary>
        public static event Action? Changed { add => _changed += value; remove => _changed -= value; }

        /// <summary>Every open menu changes at once.</summary>
        public static void Use(bool light)
        {
            if (_light == light) return;
            _light = light;
            var now = Load();
            Motion.CrossFade(_open ?? new(), () => { foreach (var colours in Living()) colours.MergedDictionaries[0] = now; });
            _changed?.Invoke();
        }

        internal static int InUse => Living().Count;

        internal static void Add(LiveColours colours)
        {
            colours.MergedDictionaries.Add(Load());
            (_inUse ??= new()).Add(new WeakReference<LiveColours>(colours));
        }

        private static ResourceDictionary Load() => new ResourceDictionary { Source = new Uri($"/KelVolt;component/Ui/MenuColours.{(_light ? "Light" : "Dark")}.xaml", UriKind.Relative) };

        private static List<LiveColours> Living()
        {
            var living = new List<LiveColours>();
            _inUse?.RemoveAll(w => { if (!w.TryGetTarget(out var colours)) return true; living.Add(colours); return false; });
            return living;
        }

        /// <summary>Gives it the look of the menus: styles, colours, size and font of the text.</summary>
        public static void Attach(FrameworkElement root)
        {
            if (!root.Resources.Contains("PrimaryButton")) root.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/KelVolt;component/Ui/MenuStyles.xaml", UriKind.Relative) });
            root.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Text");
            root.SetValue(System.Windows.Documents.TextElement.FontSizeProperty, 13.0);
            root.SetValue(System.Windows.Documents.TextElement.FontFamilyProperty, Font);
        }

        private static readonly System.Windows.Media.FontFamily Font = new System.Windows.Media.FontFamily("Segoe UI Variable Text, Segoe UI");

        /// <summary>The same for a window, with round corners and a title bar in its colour.</summary>
        public static void AttachWindow(Window window)
        {
            Attach(window);
            if (!window.AllowsTransparency) window.SetResourceReference(System.Windows.Controls.Control.BackgroundProperty, "Back");
            if (window.AllowsTransparency) return;      // draws its own edge
            void Frame() => Paint(new WindowInteropHelper(window).Handle);
            window.SourceInitialized += (_, __) => { Frame(); Changed += Frame; (_open ??= new()).Add(window); };
            window.Closed += (_, __) => { Changed -= Frame; _open?.Remove(window); };
        }

        /// <summary>A colour of the menus for its text, also when they change from dark to light.</summary>
        internal static T Ink<T>(this T text, string colour) where T : FrameworkElement
        {
            text.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, colour);
            return text;
        }

        internal static System.Windows.Documents.Run Ink(this System.Windows.Documents.Run text, string colour)
        {
            text.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, colour);
            return text;
        }

        private const int DarkMode = 20, Corners = 33, CaptionColour = 35;

        [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        private static void Paint(IntPtr window)
        {
            if (window == IntPtr.Zero) return;
            int dark = IsLight ? 0 : 1, round = 2, colour = IsLight ? 0xF3F3F3 : 0x202020;      // of Back; Windows 10 knows only the first of these and keeps its own grey
            DwmSetWindowAttribute(window, DarkMode, ref dark, sizeof(int));
            DwmSetWindowAttribute(window, Corners, ref round, sizeof(int));
            DwmSetWindowAttribute(window, CaptionColour, ref colour, sizeof(int));
        }
    }
}
