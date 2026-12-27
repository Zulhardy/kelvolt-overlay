using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>One overlay as it looks, small, in a square of the board. Its readings move like the overlay's.</summary>
    public partial class BoardPicture : UserControl
    {
        public static readonly DependencyProperty ScaleProperty = DependencyProperty.Register(nameof(Scale), typeof(double), typeof(BoardPicture), new PropertyMetadata(1.0));

        /// <summary>The tiles bind to it, as in the overlay's window; the picture is shrunk as a whole.</summary>
        public double Scale => (double)GetValue(ScaleProperty);

        private readonly OverlayViewModel _overlay;

        public BoardPicture(OverlayViewModel overlay)
        {
            _overlay = overlay;
            DataContext = overlay;
            InitializeComponent();
        }

        public ShowAs Shows { get; private set; }
        public int TileCount => Tiles.Items.Count;

        public void Show(int piece)
        {
            var custom = _overlay.Custom;
            var format = custom.FormatOf(piece);
            var (size, canvas) = MainWindow.DesignOf(custom, piece);
            Shows = format.ShowAs;
            static Visibility When(bool on) => on ? Visibility.Visible : Visibility.Collapsed;
            Tiles.Visibility = When(Shows == ShowAs.Tiles);
            Bar.Visibility = When(Shows == ShowAs.Bar);
            Lines.Visibility = When(Shows == ShowAs.Text);
            Bar.Piece = Lines.Piece = piece;
            Bar.Height = Shows == ShowAs.Bar ? System.Math.Max(BarLayout.Height, Bar.NaturalSize.Height) : BarLayout.Height;
            Parts.Width = size.Width;
            Parts.Height = System.Math.Max(0, size.Height - ShapeLayout.HeaderAndPadding);
            Panel.Background = new SolidColorBrush(Color.FromArgb((byte)System.Math.Round(255 * (custom.OwnOpacityOf(piece) ?? 0.72)), 0, 0, 0));
            var own = Shows == ShowAs.Tiles ? custom.TilesOf(piece) : new System.Collections.Generic.List<CustomItemViewModel>();
            var panel = new FrameworkElementFactory(format.IsFree ? typeof(FreePanel) : typeof(SpanPanel));
            if (format.IsFree) panel.SetValue(FreePanel.AreaProperty, canvas);
            else panel.SetValue(SpanPanel.ColumnsProperty, custom.ColumnsOf(piece));
            Tiles.ItemsPanel = new ItemsPanelTemplate(panel);
            Tiles.ItemsSource = own.ToList();
            Bar.InvalidateVisual();
            Lines.InvalidateVisual();
        }

        /// <summary>Lets go of the tiles, which the overlay's view model holds on to.</summary>
        public void Stop() => Tiles.ItemsSource = null;
    }
}
