using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Wv2Overlay.Display;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// What the "Colours and limits" window does, without any controls so it can be tested. Every change goes straight to the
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
            Title = ComponentCatalog.Find(id)?.Title ?? id;
        }

        public string Id => _id;
        public string Title { get; }
        public string Unit => BoxStyles.UnitOf(_id);
        public BoxStyle Style => _overlay.StyleOf(_id);
        public bool HigherIsWorse => Style.HigherIsWorse;
        public bool IsTemperature => BoxStyles.IsTemperature(_id);

        /// <summary>True when the box has a graph to add limit lines, a stats strip or a status timeline to (every box but the pin block).</summary>
        public bool HasGraph => BoxStyles.HasGraph(_id);

        public void SetLimitLines(bool on) => Change(s => s with { LimitLines = on });
        public void SetStatsStrip(bool on) => Change(s => s with { StatsStrip = on });
        public void SetTimeline(bool on) => Change(s => s with { Timeline = on });

        /// <summary>The readings this box draws when its design is Several readings.</summary>
        public string[] Readings => _overlay.ReadingsOf(_id);

        /// <summary>Every reading that can be added, grouped as the layout editor groups its boxes; the pin block is left out.</summary>
        public IReadOnlyList<(string Group, IReadOnlyList<(string Id, string Title)> Items)> ReadingChoices { get; } =
            ComponentCatalog.Groups()
                .Select(g => (Group: ComponentCatalog.GroupTitle(g.Group), Items: g.Items.Where(c => c.Id != "pins").Select(c => (c.Id, c.Title)).ToList()))
                .Where(g => g.Items.Count > 0)
                .GroupBy(g => g.Group)
                .Select(g => (g.Key, (IReadOnlyList<(string Id, string Title)>)g.SelectMany(x => x.Items).ToList()))
                .ToList();

        public const string SwitchNote = "Different unit: switches the graph to it and takes the others off.";

        /// <summary>What happens when this reading is ticked, for a tooltip: null when it is simply added (or already chosen).</summary>
        public string? ReadingNote(string id)
        {
            if (Readings.Contains(id)) return null;
            var why = MultiReadings.WhyNot(Readings, id);
            return why != null && why.StartsWith("A different unit") ? SwitchNote : why;
        }

        /// <summary>True unless the graph is full or the reading is the last one chosen.</summary>
        public bool CanSelect(string id) => Readings.Contains(id) ? Readings.Length > 1 : ReadingNote(id) is null or SwitchNote;

        /// <summary>
        /// Adds the reading when allowed; one in another unit starts a new graph with only that reading (so the picker never leaves a reading stuck);
        /// off takes it out, but the last reading cannot be removed.
        /// </summary>
        public void SetReading(string id, bool on)
        {
            var now = Readings.ToList();
            if (on && !now.Contains(id))
            {
                var note = ReadingNote(id);
                if (note == null) now.Add(id);
                else if (note == SwitchNote) now = new System.Collections.Generic.List<string> { id };
            }
            else if (!on && now.Count > 1) now.Remove(id);
            _overlay.SetReadings(_id, now);
        }

        public void ToggleReading(string id) => SetReading(id, !Readings.Contains(id));

        public void ApplyReadingsPreset(string name)
        {
            foreach (var (presetName, ids) in MultiReadings.Presets)
                if (presetName == name) _overlay.SetReadings(_id, ids);
        }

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

        /// <summary>Takes a number typed with a point (invariant culture); anything else leaves the old number alone.</summary>
        public void SetLimit(BoxLevel level, string text)
        {
            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || !double.IsFinite(value) || value < 0) return;
            if (level == BoxLevel.Warning) Change(s => s with { Warning = s.Warning with { Limit = value } });
            else if (level == BoxLevel.Critical) Change(s => s with { Critical = s.Critical with { Limit = value } });
        }

        public void ApplyPreset(StylePreset preset) => Change(s => BoxStyles.Apply(preset, s, _id));

        /// <summary>Gives every other temperature box this box's Warning and Critical levels; each keeps its own Normal colour. Does nothing on a box that is not a temperature.</summary>
        public void CopyToAllTemperatureBoxes()
        {
            if (!IsTemperature) return;
            var from = Style;
            foreach (var info in ComponentCatalog.All.Where(c => c.Id != _id && BoxStyles.IsTemperature(c.Id)))
                _overlay.SetStyle(info.Id, BoxStyles.CopyLevels(from, _overlay.StyleOf(info.Id)));
        }

        public void Reset() => _overlay.ResetStyle(_id);

        private void Change(System.Func<BoxStyle, BoxStyle> edit) => _overlay.SetStyle(_id, edit(Style));
    }
}
