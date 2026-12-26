using System;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Wv2Overlay.Ui
{
    /// <summary>Whether Windows is set to light or dark for apps, and when that changes. It only reads the setting.</summary>
    public sealed class WindowsColours : IDisposable
    {
        private readonly Func<object?> _read;
        private readonly Dispatcher _ui = Dispatcher.CurrentDispatcher;
        private readonly bool _listens;

        /// <param name="read">For tests: what Windows has set. Null reads the real setting and listens for its changes.</param>
        public WindowsColours(Func<object?>? read = null)
        {
            _read = read ?? (() => Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", null));
            _listens = read == null;
            IsLight = Read();
            if (_listens) SystemEvents.UserPreferenceChanged += OnPreference;
        }

        /// <summary>Dark too when the setting is missing or cannot be read.</summary>
        public bool IsLight { get; private set; }

        public event Action? Changed;

        internal void Check()
        {
            bool now = Read();
            if (now == IsLight) return;
            IsLight = now;
            Changed?.Invoke();
        }

        private bool Read()
        {
            try { return _read() is 1; }
            catch (Exception ex) when (ex is System.Security.SecurityException || ex is System.IO.IOException || ex is UnauthorizedAccessException) { return false; }
        }

        // Windows may tell it on a thread of its own
        private void OnPreference(object sender, UserPreferenceChangedEventArgs e) => _ui.BeginInvoke(Check);

        /// <summary>Windows would keep hold of it otherwise.</summary>
        public void Dispose()
        {
            if (_listens) SystemEvents.UserPreferenceChanged -= OnPreference;
        }
    }
}
