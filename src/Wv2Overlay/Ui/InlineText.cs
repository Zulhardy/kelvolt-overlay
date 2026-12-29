using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// Words with their **marked** parts in bold, and {i:name} drawn as the button or picture it names, looking as it does on the overlay:
    /// whatever is spoken of is also shown.
    /// </summary>
    public static class InlineText
    {
        private static readonly Regex Picture = new Regex(@"\{i:(\w+)\}");

        /// <summary>The words alone, for searching, reading aloud and tests.</summary>
        public static string Plain(string text) => Picture.Replace(text, "").Replace("**", "").Replace("  ", " ").Replace(" .", ".").Replace(" ,", ",");

        public static void Fill(TextBlock block, string text)
        {
            var parts = text.Split("**");
            for (int i = 0; i < parts.Length; i++)
            {
                var pieces = Picture.Split(parts[i]);      // words and names of pictures take turns
                for (int j = 0; j < pieces.Length; j++)
                {
                    if (j % 2 == 1) block.Inlines.Add(new InlineUIContainer(Of(pieces[j])) { BaselineAlignment = BaselineAlignment.Center });
                    else if (pieces[j].Length > 0) block.Inlines.Add(new Run(pieces[j]) { FontWeight = i % 2 == 1 ? FontWeights.Bold : FontWeights.Normal });
                }
            }
        }

        /// <summary>One picture, by its name.</summary>
        public static FrameworkElement Of(string name)
        {
            FrameworkElement made = name switch
            {
                "settings" => new Viewbox { Width = 22, Height = 22, Child = NumberTab.Picture(1, several: false) },
                "gear" => Chip(Glyph("\uE713", "#CFD8E3")),
                "padlock" => Chip(Glyph("\uE785", "#4AA3FF")),
                "locked" => Chip(Drawn(IconArt.Locked, "#E5483B", filled: true)),
                "bell" => Chip(Drawn(IconArt.Bell, "#CFD8E3")),
                "eye" => Chip(Glyph("\uE7B3", "#CFD8E3")),
                "x" => Chip(Glyph("\uE711", "#CFD8E3")),
                "move" => Chip(Drawn(Geometry.Parse("M7,4h3v3h-3z M14,4h3v3h-3z M7,11h3v3h-3z M14,11h3v3h-3z M7,18h3v3h-3z M14,18h3v3h-3z"), "#CFD8E3", filled: true)),
                "reset" => Chip(Drawn(IconArt.Reset, "#CFD8E3")),
                "wrench" => Chip(Drawn(IconArt.Wrench, "#CFD8E3")),
                "arrow" => Chip(Drawn(Geometry.Parse("M9,5l7,7l-7,7"), "#4CC2FF")),
                "house" => Chip(Drawn(IconArt.Home, "#CFD8E3")),
                "play" => Chip(Drawn(IconArt.Play, "#CFD8E3")),
                "pencil" => Chip(Drawn(IconArt.Pencil, "#CFD8E3")),
                "copy" => Chip(Drawn(IconArt.Copy, "#CFD8E3")),
                "bin" => Chip(Drawn(IconArt.Bin, "#CFD8E3")),
                "square" => new Border { Width = 14, Height = 14, CornerRadius = new CornerRadius(3), Background = FaultViewModel.Frozen("#17A9E1") },
                "app" => new Image { Width = 20, Height = 20, Source = (ImageSource)new ResourceDictionary { Source = new Uri("/KelVolt;component/Assets/AppMark.xaml", UriKind.Relative) }["AppMark"] },
                _ => throw new ArgumentException("no picture called " + name),
            };
            made.Margin = new Thickness(1, 0, 1, 0);
            made.Tag = name;
            return made;
        }

        private static FrameworkElement Chip(FrameworkElement on) =>
            new Border { Width = 22, Height = 20, CornerRadius = new CornerRadius(4), Background = FaultViewModel.Frozen("#1B2833"), Child = on };

        private static FrameworkElement Glyph(string glyph, string colour) => new TextBlock
        {
            Text = glyph, FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 12, Foreground = FaultViewModel.Frozen(colour),
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        };

        private static FrameworkElement Drawn(Geometry shape, string colour, bool filled = false)
        {
            var path = new System.Windows.Shapes.Path { Data = shape, StrokeThickness = 2, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round };
            if (filled) path.Fill = FaultViewModel.Frozen(colour); else path.Stroke = FaultViewModel.Frozen(colour);
            return new Viewbox { Width = 14, Height = 14, Child = new Canvas { Width = 24, Height = 24, Children = { path } } };
        }
    }
}
