using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace Wv2Overlay.Ui
{
    /// <summary>The picture of a Help category: a little scene, drawn like the overlay itself. In light menus too it is a dark screen, as the Help pictures are.</summary>
    public sealed class CategoryArt : FrameworkElement
    {
        private const double W = 200, H = 112;
        private readonly int _scene;      // the category's place in HelpGuide.Sections

        public CategoryArt(int scene) => (_scene, Width, Height, IsHitTestVisible) = (scene, W, H, false);

        private static Brush Ink(string colour) => (Brush)new BrushConverter().ConvertFromInvariantString(colour)!;

        private static readonly string Teal = "#1F7A6D", Blue = "#1D7FAE", Clay = "#A9604C", Violet = "#7E4BC9";

        protected override void OnRender(DrawingContext dc)
        {
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, W, H), 5, 5));
            var (from, to) = _scene switch { 3 => ("#3A2C52", "#16121F"), 4 => ("#4A2230", "#170D14"), 5 => ("#3D3A26", "#14130F"), _ => ("#2B4256", "#121A24") };
            var back = new LinearGradientBrush((Color)ColorConverter.ConvertFromString(from), (Color)ColorConverter.ConvertFromString(to), new Point(0, 0), new Point(1, 1));
            dc.DrawRectangle(back, null, new Rect(0, 0, W, H));
            switch (_scene)
            {
                case 0: Start(dc); break;
                case 1: Tiles(dc); break;
                case 2: Overlays(dc); break;
                case 3: Games(dc); break;
                case 4: Alarms(dc); break;
                default: Fix(dc); break;
            }
            dc.Pop();
        }

        private static void Box(DrawingContext dc, double x, double y, double w, double h, string fill, double round = 4) =>
            dc.DrawRoundedRectangle(Ink(fill), null, new Rect(x, y, w, h), round, round);

        private static void Ring(DrawingContext dc, double x, double y, double w, double h, string colour, double thick, double round, double opacity = 1, bool dashed = false)
        {
            var pen = new Pen(Ink(colour), thick);
            if (dashed) pen.DashStyle = new DashStyle(new[] { 4 / thick, 3 / thick }, 0);
            dc.PushOpacity(opacity);
            dc.DrawRoundedRectangle(null, pen, new Rect(x, y, w, h), round, round);
            dc.Pop();
        }

        private static void Shape(DrawingContext dc, string path, string? fill, string? stroke = null, double thick = 0)
        {
            var pen = stroke == null ? null : new Pen(Ink(stroke), thick) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
            dc.DrawGeometry(fill == null ? null : Ink(fill), pen, Geometry.Parse(path));
        }

        /// <summary>Words centred on x, with their baseline at y.</summary>
        private void Words(DrawingContext dc, string text, double x, double y, double size, string colour = "#FFFFFF", bool bold = false)
        {
            var t = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, bold ? FontWeights.Bold : FontWeights.SemiBold, FontStretches.Normal), size, Ink(colour), VisualTreeHelper.GetDpi(this).PixelsPerDip);
            dc.DrawText(t, new Point(x - t.Width / 2, y - t.Baseline));
        }

        private void Tile(DrawingContext dc, double x, double y, double w, double h, string fill, string value, string label, double size)
        {
            Box(dc, x, y, w, h, fill);
            Shape(dc, string.Create(CultureInfo.InvariantCulture, $"M{x},{y + 9}V{y + 4}a4,4,0,0,1,4,-4H{x + w - 4}a4,4,0,0,1,4,4V{y + 9}z"), "#47000000");
            Words(dc, label, x + w / 2, y + 7, 6, "#E8F0F7");
            Words(dc, value, x + w / 2, y + 9 + (h - 9) / 2 + size * 0.36, size, bold: true);
        }

        private static void Panel(DrawingContext dc, double x, double y, double w, double h) => Box(dc, x, y, w, h, "#EB070B10", 6);

        private static void Pointer(DrawingContext dc, double x, double y, double scale)
        {
            dc.PushTransform(new MatrixTransform(scale, 0, 0, scale, x, y));
            Shape(dc, "M0,0 L0,17 L4.5,13 L7.5,20 L10.5,18.7 L7.5,12 L13,12 Z", "#FFFFFF", "#0B0F14", 1.2);
            dc.Pop();
        }

        private void Start(DrawingContext dc)
        {
            Panel(dc, 36, 14, 112, 16);
            Box(dc, 42, 19, 6, 6, "#FFC61A", 1.5);
            Shape(dc, "M112,22h0.1 M124,22h0.1 M134,19l6,6 M140,19l-6,6", null, "#CFD8E3", 1.6);
            Panel(dc, 36, 33, 112, 66);
            Tile(dc, 41, 38, 50, 27, Teal, "62°", "GPU", 12);
            Tile(dc, 94, 38, 49, 27, Blue, "74%", "Load", 12);
            Tile(dc, 41, 68, 50, 27, Clay, "412W", "Power", 12);
            Ring(dc, 94, 68, 49, 27, "#4CC2FF", 1.5, 4, dashed: true);
            dc.DrawEllipse(Ink("#4CC2FF"), null, new Point(152, 84), 17, 17);
            Shape(dc, "M152,75v18 M143,84h18", null, "#06121C", 3.6);
        }

        private void Tiles(DrawingContext dc)
        {
            Panel(dc, 22, 14, 156, 84);
            Tile(dc, 28, 20, 46, 34, Blue, "74%", "Load", 13);
            Tile(dc, 28, 58, 46, 34, Clay, "412W", "Power", 12);
            Tile(dc, 79, 20, 88, 66, Teal, "62°", "GPU Core Temp", 28);
            Ring(dc, 79, 20, 88, 66, "#FFFFFF", 1.8, 5);
            dc.DrawEllipse(Brushes.White, null, new Point(167, 86), 5, 5);
            Pointer(dc, 167, 86, 1.15);
        }

        private void Overlays(DrawingContext dc)
        {
            Box(dc, 18, 10, 164, 92, "#0E151D", 7);
            Ring(dc, 18, 10, 164, 92, "#5B7188", 2, 7);
            Panel(dc, 25, 17, 62, 36);
            Tile(dc, 29, 21, 26, 28, Teal, "62°", "GPU", 9);
            Tile(dc, 58, 21, 25, 28, Blue, "74%", "Load", 9);
            Panel(dc, 144, 17, 32, 78);
            Tile(dc, 148, 21, 24, 22, Violet, "71°", "CPU", 8);
            Tile(dc, 148, 46, 24, 22, Blue, "38%", "Load", 8);
            Tile(dc, 148, 71, 24, 20, Teal, "45°", "RAM", 8);
            Panel(dc, 25, 74, 110, 21);
            var groups = new[] { "#4ADE80", "#5BB8FF", "#FFC61A", "#C99BFF" };
            for (int i = 0; i < groups.Length; i++)
            {
                Box(dc, 31 + i * 26, 81, 6, 7, groups[i], 1.5);
                Box(dc, 40 + i * 26, 82.5, 13, 4, "#DFE7EF", 2);
            }
            Ring(dc, 25, 74, 110, 21, "#4CC2FF", 1.6, 6);
            Pointer(dc, 108, 84, 1);
        }

        private void Games(DrawingContext dc)
        {
            Shape(dc, "M0,82L40,52L66,72L104,38L146,76L170,60L200,80V112H0Z", "#251C38");
            Shape(dc, "M0,96L52,78L96,94L140,74L200,98V112H0Z", "#100C19");
            dc.DrawEllipse(Ink("#F4B860"), null, new Point(163, 28), 12, 12);
            Shape(dc, "M100,46v9 M100,65v9 M86,60h9 M105,60h9", null, "#FFFFFF", 2.4);
            dc.DrawEllipse(Ink("#FF6B5B"), null, new Point(100, 60), 1.8, 1.8);
            Panel(dc, 8, 8, 66, 34);
            Tile(dc, 12, 12, 28, 26, Teal, "62°", "GPU", 9);
            Tile(dc, 43, 12, 27, 26, Blue, "144", "FPS", 9);
            Box(dc, 64, 86, 72, 10, "#8C000000", 5);
            Box(dc, 66, 88, 48, 6, "#4ADE80", 3);
        }

        private void Alarms(DrawingContext dc)
        {
            Ring(dc, 54, 14, 92, 84, "#E5483B", 2, 16, 0.55);
            Ring(dc, 45, 5, 110, 102, "#E5483B", 2, 25, 0.25);
            Tile(dc, 62, 22, 76, 68, "#C8382C", "93°", "GPU Core Temp", 28);
            Ring(dc, 62, 22, 76, 68, "#FF8B7D", 3, 5);
            dc.DrawEllipse(Ink("#FFC61A"), null, new Point(146, 28), 17, 17);
            Shape(dc, "M137,34c3,-3,2,-7,3,-10c1,-4,3,-5,6,-5s5,1,6,5c1,3,0,7,3,10z M143,37a3,3,0,0,0,6,0", "#1C1400");
        }

        private void Fix(DrawingContext dc)
        {
            Panel(dc, 30, 20, 110, 72);
            Tile(dc, 36, 26, 48, 29, Teal, "62°", "GPU", 12);
            Box(dc, 88, 26, 46, 29, "#3A4654");
            Words(dc, "FPS", 111, 35, 6, "#E8F0F7");
            Words(dc, "––", 111, 49, 13, "#FFC61A", bold: true);
            Tile(dc, 36, 59, 98, 27, Clay, "412W", "Power", 12);
            dc.DrawEllipse(Ink("#FFC61A"), null, new Point(150, 70), 23, 23);
            dc.PushTransform(new MatrixTransform(1.17, 0, 0, 1.17, 136, 56));
            Shape(dc, "M14.7,6.3a1,1,0,0,0,0,1.4l1.6,1.6a1,1,0,0,0,1.4,0l3.8,-3.8a6,6,0,0,1,-7.9,7.9l-6.9,6.9a2.1,2.1,0,0,1,-3,-3l6.9,-6.9a6,6,0,0,1,7.9,-7.9z", null, "#1C1400", 2.6);
            dc.Pop();
        }
    }
}
