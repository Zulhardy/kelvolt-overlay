using System.Windows.Media;

namespace Wv2Overlay.Ui
{
    /// <summary>Line icons on a 24 x 24 grid, drawn with a 2-wide round stroke. From Tabler Icons (tabler.io/icons, MIT licence, (c) Paweł Kuna).</summary>
    public static class IconArt
    {
        /// <summary>Alert mode, everywhere it appears.</summary>
        public static Geometry Bell { get; } = Make("M10 5a2 2 0 1 1 4 0a7 7 0 0 1 4 6v3a4 4 0 0 0 2 3h-16a4 4 0 0 0 2 -3v-3a7 7 0 0 1 4 -6 M9 17v1a3 3 0 0 0 6 0v-1");
        public static Geometry Layout { get; } = Make("M4 4h6v6h-6z M14 4h6v6h-6z M4 14h6v6h-6z M14 14h6v6h-6z");
        public static Geometry List { get; } = Make("M3.5 5.5l1.5 1.5l2.5 -2.5 M3.5 11.5l1.5 1.5l2.5 -2.5 M3.5 17.5l1.5 1.5l2.5 -2.5 M11 6h9 M11 12h9 M11 18h9");
        public static Geometry Palette { get; } = Make("M12 21a9 9 0 0 1 0 -18c4.97 0 9 3.582 9 8c0 1.06 -0.474 2.078 -1.318 2.828c-0.844 0.75 -1.989 1.172 -3.182 1.172h-2.5a2 2 0 0 0 -1 3.75a1.3 1.3 0 0 1 -1 2.25 M8.5 10.5h0.01 M12.5 7.5h0.01 M16.5 10.5h0.01");
        public static Geometry Lock { get; } = Make("M5 13a2 2 0 0 1 2 -2h10a2 2 0 0 1 2 2v6a2 2 0 0 1 -2 2h-10a2 2 0 0 1 -2 -2z M12 16h0.01 M8 11v-4a4 4 0 1 1 8 0v4");
        public static Geometry Help { get; } = Make("M3 12a9 9 0 1 0 18 0a9 9 0 1 0 -18 0 M12 16.5h0.01 M12 13a2 2 0 0 0 0.914 -3.782a1.98 1.98 0 0 0 -2.414 0.483");
        public static Geometry Info { get; } = Make("M3 12a9 9 0 1 0 18 0a9 9 0 0 0 -18 0 M12 9h0.01 M11 12h1v4h1");

        /// <summary>The settings of one overlay.</summary>
        public static Geometry Wrench { get; } = Make("M7 10h3v-3l-3.5 -3.5a6 6 0 0 1 8 8l6 6a2 2 0 0 1 -3 3l-6 -6a6 6 0 0 1 -8 -8l3.5 3.5");
        public static Geometry Reset { get; } = Make("M3.06 13a9 9 0 1 0 0.49 -4.087 M3 4v5h5");

        /// <summary>An icon in the colour of the words around it.</summary>
        public static System.Windows.FrameworkElement Icon(Geometry icon, double size)
        {
            var line = new System.Windows.Shapes.Path { Data = icon, StrokeThickness = 2, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round };
            line.SetBinding(System.Windows.Shapes.Shape.StrokeProperty, new System.Windows.Data.Binding { Path = new System.Windows.PropertyPath(System.Windows.Documents.TextElement.ForegroundProperty), RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.Self) });
            return new System.Windows.Controls.Viewbox { Width = size, Height = size, Child = new System.Windows.Controls.Canvas { Width = 24, Height = 24, Children = { line } } };
        }

        private static Geometry Make(string path)
        {
            var geometry = Geometry.Parse(path);
            geometry.Freeze();
            return geometry;
        }
    }
}
