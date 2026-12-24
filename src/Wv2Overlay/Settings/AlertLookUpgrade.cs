using System;
using System.Linq;
using Wv2Overlay.Ui;

namespace Wv2Overlay.Settings
{
    /// <summary>
    /// Version 1.10.1 and older had one switch, "As text instead of a tile", for every alert. This turns it into a look for each reading, so alerts stay
    /// as they were. Never touched, it followed the layout, which is what a reading without a look does. Changes nothing the second time.
    /// </summary>
    public static class AlertLookUpgrade
    {
        public static OverlaySettings Apply(OverlaySettings s)
        {
            if (s.Alerts?.AsText is not bool text) return s;
            var alerts = s.Alerts with { AsText = null };
            if (text)
                foreach (var info in ComponentCatalog.All) alerts = alerts.WithLook(info.Id, new AlertLook(AlertShape.Text));
            else if (s.Library() is { Length: > 0 } layouts && layouts[Math.Clamp(s.ActiveCustom, 0, layouts.Length - 1)].Layout is { } layout && (layout.TextLine || layout.Bar))
                foreach (var item in layout.Items)      // tiles were asked for, where the layout alone would now give text
                    alerts = alerts.WithLook(item.Id, new AlertLook(AlertLook.ShapeOf(item.Span), BoxDesigns.For(item.Id, item.Span, item.Chosen).ToString()));
            return s with { Alerts = alerts };
        }
    }
}
