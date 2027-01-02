using System.Windows.Media;

namespace Wv2Overlay.Ui
{
    /// <summary>Line icons on a 24 x 24 grid, drawn with a 2-wide round stroke. From Tabler Icons (tabler.io/icons, MIT licence, (c) Paweł Kuna).</summary>
    public static class IconArt
    {
        /// <summary>Alert mode, everywhere it appears.</summary>
        public static Geometry Bell { get; } = Make("M10 5a2 2 0 1 1 4 0a7 7 0 0 1 4 6v3a4 4 0 0 0 2 3h-16a4 4 0 0 0 2 -3v-3a7 7 0 0 1 4 -6 M9 17v1a3 3 0 0 0 6 0v-1");
        public static Geometry Layout { get; } = Make("M4 4h6v6h-6z M14 4h6v6h-6z M4 14h6v6h-6z M14 14h6v6h-6z");
        public static Geometry Palette { get; } = Make("M12 21a9 9 0 0 1 0 -18c4.97 0 9 3.582 9 8c0 1.06 -0.474 2.078 -1.318 2.828c-0.844 0.75 -1.989 1.172 -3.182 1.172h-2.5a2 2 0 0 0 -1 3.75a1.3 1.3 0 0 1 -1 2.25 M8.5 10.5h0.01 M12.5 7.5h0.01 M16.5 10.5h0.01");
        public static Geometry Lock { get; } = Make("M5 13a2 2 0 0 1 2 -2h10a2 2 0 0 1 2 2v6a2 2 0 0 1 -2 2h-10a2 2 0 0 1 -2 -2z M12 16h0.01 M8 11v-4a4 4 0 1 1 8 0v4");
        public static Geometry Help { get; } = Make("M3 12a9 9 0 1 0 18 0a9 9 0 1 0 -18 0 M12 16.5h0.01 M12 13a2 2 0 0 0 0.914 -3.782a1.98 1.98 0 0 0 -2.414 0.483");
        public static Geometry Info { get; } = Make("M3 12a9 9 0 1 0 18 0a9 9 0 0 0 -18 0 M12 9h0.01 M11 12h1v4h1");

        public static Geometry Warning { get; } = Make("M10.36 3.6l-8.11 13.5a1.9 1.9 0 0 0 1.64 2.9h16.22a1.9 1.9 0 0 0 1.64 -2.9l-8.11 -13.5a1.9 1.9 0 0 0 -3.28 0z M12 9v4 M12 16h0.01");
        public static Geometry Drop { get; } = Make("M12 3c0 0 6.75 6.9 6.75 11.25a6.75 6.75 0 0 1 -13.5 0c0 -4.35 6.75 -11.25 6.75 -11.25z");
        public static Geometry Text { get; } = Make("M4.5 6h15 M12 6v13.5");
        public static Geometry Bars { get; } = Make("M3 19.5h18 M6 19.5v-7.5 M12 19.5v-15 M18 19.5v-10.5");
        public static Geometry Swap { get; } = Make("M4.5 7.5h15l-3.75 -3.75 M19.5 16.5h-15l3.75 3.75");
        public static Geometry Size { get; } = Make("M13.5 3h7.5v7.5 M10.5 21h-7.5v-7.5 M21 3l-7.5 7.5 M3 21l7.5 -7.5");
        public static Geometry List { get; } = Make("M3 6h18 M3 12h18 M3 18h18");
        public static Geometry Sound { get; } = Make("M4 9.5v5h3.5l5 4v-13l-5 4z M16 9a4.2 4.2 0 0 1 0 6 M18.5 6.5a7.8 7.8 0 0 1 0 11");
        public static Geometry Clock { get; } = Make("M3 12a9 9 0 1 0 18 0a9 9 0 1 0 -18 0 M12 7v5l3 2");
        public static Geometry Keys { get; } = Make("M4 6h16a2 2 0 0 1 2 2v8a2 2 0 0 1 -2 2h-16a2 2 0 0 1 -2 -2v-8a2 2 0 0 1 2 -2z M6 10h0.01 M10 10h0.01 M14 10h0.01 M18 10h0.01 M8 14h8");
        public static Geometry Chip { get; } = Make("M7 5h10a2 2 0 0 1 2 2v10a2 2 0 0 1 -2 2h-10a2 2 0 0 1 -2 -2v-10a2 2 0 0 1 2 -2z M9.5 9.5h5v5h-5z M9 2v3 M15 2v3 M9 19v3 M15 19v3 M2 9h3 M2 15h3 M19 9h3 M19 15h3");
        /// <summary>Changes the menus to light.</summary>
        public static Geometry Sun { get; } = Make("M8 12a4 4 0 1 0 8 0a4 4 0 1 0 -8 0 M3 12h1 M12 3v1 M20 12h1 M12 20v1 M5.6 5.6l0.7 0.7 M18.4 5.6l-0.7 0.7 M17.7 17.7l0.7 0.7 M6.3 17.7l-0.7 0.7");
        /// <summary>Changes the menus to dark.</summary>
        public static Geometry Moon { get; } = Make("M12 3c0.132 0 0.263 0 0.393 0a7.5 7.5 0 0 0 7.92 12.446a9 9 0 1 1 -8.313 -12.454z");

        /// <summary>The settings of one overlay.</summary>
        public static Geometry Bin { get; } = Make("M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13M10 11v5M14 11v5");
        /// <summary>A shut padlock in one piece, to be filled.</summary>
        public static Geometry Locked { get; } = Make("M6 10V7.5A6 6 0 0 1 18 7.5V10H19a2 2 0 0 1 2 2v8a2 2 0 0 1 -2 2H5a2 2 0 0 1 -2 -2v-8a2 2 0 0 1 2 -2ZM8.5 10H15.5V7.5A3.5 3.5 0 0 0 8.5 7.5Z");
        public static Geometry Wrench { get; } = Make("M7 10h3v-3l-3.5 -3.5a6 6 0 0 1 8 8l6 6a2 2 0 0 1 -3 3l-6 -6a6 6 0 0 1 -8 -8l3.5 3.5");
        /// <summary>A closed hand, to be filled: what carries a dragged row.</summary>
        public static Geometry Fist { get; } = Make("M7 11V8.5a1.6 1.6 0 0 1 3.2 0V8a1.6 1.6 0 0 1 3.2 0v0.5a1.6 1.6 0 0 1 3.2 0v1a1.6 1.6 0 0 1 3.2 0V15a6 6 0 0 1 -6 6h-2a6 6 0 0 1 -5.2 -3L4.5 14a1.6 1.6 0 0 1 2.5 -2Z");
        public static Geometry Home { get; } = Make("M3 12h2l7 -8l7 8h2 M5 12v7a2 2 0 0 0 2 2h10a2 2 0 0 0 2 -2v-7 M9.5 21v-6h5v6");
        public static Geometry Play { get; } = Make("M7 5v14l12 -7z");
        public static Geometry Power { get; } = Make("M7 6a7.75 7.75 0 1 0 10 0M12 4v8");
        public static Geometry Pencil { get; } = Make("M4 20h4L19 9l-4-4L4 16ZM13.5 6.5l4 4");
        public static Geometry Copy { get; } = Make("M9 9h11v11H9ZM5 15H4V4h11v1");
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
