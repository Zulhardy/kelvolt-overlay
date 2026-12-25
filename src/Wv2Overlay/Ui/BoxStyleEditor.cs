using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Wv2Overlay.Display;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// What a reading's options do, without any controls so it can be tested. Every change goes straight to the
    /// overlay (which repaints at once), so the overlay itself is the live preview.
    /// </summary>
    public sealed class BoxStyleEditor
    {
        private readonly OverlayViewModel _overlay;
        private readonly string _id;

        public BoxStyleEditor(OverlayViewModel overlay, string id)
        {
            _overlay = overlay;
            _id = id;
        }

        public string Id => _id;

        /// <summary>The name on the tile, a renamed probe's too.</summary>
        public string Title => _overlay.TileOf(_id)?.PinLabel ?? ComponentCatalog.Find(_id)?.Title ?? _id;

        public string Unit => BoxStyles.UnitOf(_id);

        /// <summary>The limits, and the colours of what the layout shows: the bar's, the text line's or the tile's.</summary>
        public BoxStyle Style => _overlay.ShownStyleOf(_id);
        public bool HigherIsWorse => Style.HigherIsWorse;
        public bool IsTemperature => BoxStyles.IsTemperature(_id);

        /// <summary>True when the box has a graph to add limit lines, a stats strip or a status timeline to (every box but the pin block).</summary>
        public bool HasGraph => BoxStyles.HasGraph(_id);

        public void SetLimitLines(bool on) => Change(s => s with { LimitLines = on });
        public void SetStatsStrip(bool on) => Change(s => s with { StatsStrip = on });
        public void SetTimeline(bool on) => Change(s => s with { Timeline = on });

        /// <summary>True when both levels are on and the first one reached is not Warning (a Warning at or past Critical).</summary>
        public bool LimitsOutOfOrder
        {
            get
            {
                var s = Style;
                if (!s.Warning.On || !s.Critical.On) return false;
                return s.HigherIsWorse ? s.Warning.Limit >= s.Critical.Limit : s.Warning.Limit <= s.Critical.Limit;
            }
        }

        public string? OrderNote => LimitsOutOfOrder ? "Warning should come before Critical." : null;

        public void SetNormalColour(string text)
        {
            if (BoxStyles.TryParseColor(text, out var hex)) Change(s => s with { Normal = hex });
        }

        public void SetLevelColour(BoxLevel level, string text)
        {
            if (!BoxStyles.TryParseColor(text, out var hex)) return;
            if (level == BoxLevel.Warning) Change(s => s with { Warning = s.Warning with { Color = hex } });
            else if (level == BoxLevel.Critical) Change(s => s with { Critical = s.Critical with { Color = hex } });
            else SetNormalColour(text);
        }

        public void SetLevelOn(BoxLevel level, bool on)
        {
            if (level == BoxLevel.Warning) Change(s => s with { Warning = s.Warning with { On = on } });
            else if (level == BoxLevel.Critical) Change(s => s with { Critical = s.Critical with { On = on } });
        }

        /// <summary>A level's number as its box shows it.</summary>
        public string LimitText(BoxLevel level) => (level == BoxLevel.Critical ? Style.Critical : Style.Warning).Limit.ToString("0.##", CultureInfo.InvariantCulture);

        /// <summary>Takes a number typed with a point (invariant culture); anything else leaves the old number alone.</summary>
        public void SetLimit(BoxLevel level, string text)
        {
            if (text == LimitText(level)) return;   // left as it was: a longer stored number must not be rounded
            if (!double.TryParse(DecimalPoint(text), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || !double.IsFinite(value) || value < 0) return;
            if (level == BoxLevel.Warning) Change(s => s with { Warning = s.Warning with { Limit = value } });
            else if (level == BoxLevel.Critical) Change(s => s with { Critical = s.Critical with { Limit = value } });
        }

        /// <summary>
        /// Takes a decimal comma ("9,2") for a point. "2,700" could be 2700 or 2.7, so a comma before three digits is not guessed at.
        /// </summary>
        private static string DecimalPoint(string text)
        {
            text = text.Trim();
            int comma = text.IndexOf(',');
            bool isDecimal = comma >= 0 && comma == text.LastIndexOf(',') && !text.Contains('.') && text.Length - comma - 1 != 3;
            return isDecimal ? text.Replace(',', '.') : text;
        }

        public void ApplyPreset(StylePreset preset) => Change(s => Styled(preset, s));

        /// <summary>The normal, Warning and Critical colours are the ones this reading came with.</summary>
        public bool ColoursAreDefault => Styled(StylePreset.Default, Style) == Style;

        private BoxStyle Styled(StylePreset preset, BoxStyle s)
        {
            var styled = BoxStyles.Apply(preset, s, _id);
            if (_overlay.ViewOf(_id) == ReadingView.Tiles) return styled;
            if (preset == StylePreset.Default) return styled with { Normal = BoxStyles.In(_overlay.ViewOf(_id), _id, _overlay.DefaultStyle(_id)).Normal };
            return preset == StylePreset.ColourBlindSafe ? styled with { Normal = "#56B4E9" } : styled;      // the tile's dark blue is hard to read as text
        }

        /// <summary>Gives every other temperature box this box's Warning and Critical levels; each keeps its own Normal colour. Does nothing on a box that is not a temperature.</summary>
        public void CopyToAllTemperatureBoxes()
        {
            if (!IsTemperature) return;
            var from = Style;
            foreach (var info in ComponentCatalog.All.Where(c => c.Id != _id && BoxStyles.IsTemperature(c.Id)))
                Change(info.Id, to => BoxStyles.CopyLevels(from, to));
        }

        public bool LimitIsDefault(BoxLevel level) => LimitOf(Style, level) == LimitOf(_overlay.DefaultStyle(_id), level);

        /// <summary>Puts back only this level's number; the colours, switches and the other level stay as they are.</summary>
        public void ResetLimit(BoxLevel level)
        {
            double usual = LimitOf(_overlay.DefaultStyle(_id), level);
            Change(s => level == BoxLevel.Critical ? s with { Critical = s.Critical with { Limit = usual } } : s with { Warning = s.Warning with { Limit = usual } });
        }

        private static double LimitOf(BoxStyle style, BoxLevel level) => (level == BoxLevel.Critical ? style.Critical : style.Warning).Limit;

        /// <summary>The colours, limits, tile alarm and watching as they came with the app.</summary>
        public void Reset()
        {
            Change(_ => BoxStyles.In(_overlay.ViewOf(_id), _id, _overlay.DefaultStyle(_id)));
            _overlay.Alerts = _overlay.Alerts.WithAlarm(_id, new TileAlarm());
            if (_overlay.IsWatched(_id) != AlertSettings.DefaultWatched.Contains(_id)) _overlay.SetWatched(_id, !_overlay.IsWatched(_id));
        }

        private void Change(System.Func<BoxStyle, BoxStyle> edit) => Change(_id, edit);

        private void Change(string id, System.Func<BoxStyle, BoxStyle> edit)
        {
            _overlay.SetStyle(id, BoxStyles.Change(_overlay.ViewOf(id), id, _overlay.StyleOf(id), edit(_overlay.ShownStyleOf(id))));
        }
    }
}
