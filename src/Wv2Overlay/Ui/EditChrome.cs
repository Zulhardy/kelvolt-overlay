using System;
using System.Windows;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// While a Custom layout is being edited every box carries a button strip along its top (S / M / L, switch, remove)
    /// and one along its bottom (the opacity button). These numbers keep box text out of those strips.
    /// </summary>
    public static class EditChrome
    {
        public const double TopStrip = 24, BottomStrip = 27;
        public const double LabelPoints = 14, ValuePoints = 18, LineFactor = 1.36, MinFit = 0.35;

        /// <summary>Design pixels added to every custom row while editing, so the strips leave room for text.</summary>
        public const double RowExtra = 40;

        public static Thickness LabelMargin => new Thickness(0, TopStrip, 0, 0);
        public static Thickness ValueMargin => new Thickness(0, 0, 0, BottomStrip);

        /// <summary>How much box text must shrink (0.35..1) to fit between the strips; 1 when not editing. Never above 1.</summary>
        public static double FitFactor(double rowHeight, double scale, bool editing)
        {
            if (!editing) return 1;
            double middle = rowHeight - TopStrip - BottomStrip - 6 * scale;
            double needed = scale * (LabelPoints + ValuePoints) * LineFactor;
            if (needed <= 0 || double.IsNaN(middle)) return MinFit;
            return Math.Min(1, Math.Max(MinFit, middle / needed));
        }
    }
}
