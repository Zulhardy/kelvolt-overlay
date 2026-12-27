using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Windows;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>Everything the menu of a tile or an overlay can change, as it was when the menu opened.</summary>
    public sealed class UndoPoint
    {
        private readonly OverlayViewModel _overlay;
        private readonly IOverlayOptions? _options;
        private readonly CustomLayoutSettings _layout;
        private readonly Dictionary<string, BoxStyle> _styles;
        private readonly AlertSettings _alerts;
        private readonly Dictionary<string, string> _groupColours;
        private readonly string _looks;
        private readonly (double Opacity, double Tiles, bool Fade)? _global;
        private readonly (Func<bool> Moved, Action Back)? _place;

        /// <param name="place">Whether the window of the only overlay moved or changed size since, and what puts it back; the layout has the places of several.</param>
        public UndoPoint(OverlayViewModel overlay, IOverlayOptions? options, (Func<bool> Moved, Action Back)? place = null)
        {
            _overlay = overlay;
            _options = options;
            _place = place;
            _layout = overlay.Custom.ToSettings();
            _styles = new Dictionary<string, BoxStyle>(overlay.StyleOverrides);
            _alerts = overlay.Alerts;
            _groupColours = new Dictionary<string, string>(overlay.GroupColours);
            _looks = Looks();
            _global = Global();
        }

        private (double, double, bool)? Global() => _options == null ? null : (_options.Opacity, _options.BoxOpacity, _options.FadeBoxContent);

        private string Looks() => JsonSerializer.Serialize(_overlay.StyleOverrides.OrderBy(s => s.Key)) + JsonSerializer.Serialize(_overlay.Alerts) + JsonSerializer.Serialize(_overlay.GroupColours.OrderBy(c => c.Key));

        public bool Changed => Global() != _global || Looks() != _looks || !_overlay.Custom.IsNow(_layout) || _place?.Moved() == true;

        public void Restore()
        {
            if (_options != null && _global is { } was) (_options.Opacity, _options.BoxOpacity, _options.FadeBoxContent) = was;
            if (Looks() != _looks) _overlay.RestoreStyles(_styles, _alerts, _groupColours);
            if (!_overlay.Custom.IsNow(_layout)) _overlay.Custom.Restore(_layout);
            if (_place?.Moved() == true) _place.Value.Back();
        }
    }
}
