using System;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Wv2Overlay.Device;
using Wv2Overlay.Hardware;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>Where the pins come from, in the Readings menu: what was found, a choice when there are two, and the way to report a card.</summary>
    public partial class PinSourcePanel : UserControl
    {
        private static readonly Brush Good = FaultViewModel.Frozen("#7BE08F");
        private OverlayViewModel? _overlay;
        private bool _syncing;

        /// <summary>Set by tests, which must not touch the user's clipboard or browser.</summary>
        public Action<string> Copy { get; set; } = Clipboard.SetText;
        public Action<string> OpenPage { get; set; } = AboutView.Open;

        public PinSourcePanel()
        {
            InitializeComponent();
            WireViewNames.Text = string.Join(", ", new[] { WireViewModels.ProII, WireViewModels.ProIINoctua, WireViewModels.II, WireViewModels.IIPhanteks }.Select(WireViewModels.NameOf));
            CardNames.Text = string.Join(", ", PinSensorCards.All.Select(c => c.Name).Distinct());
        }

        public void Attach(OverlayViewModel overlay)
        {
            _overlay = overlay;
            Sync();
        }

        public void OnOverlayChanged(PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(OverlayViewModel.PinsFrom) or nameof(OverlayViewModel.StatusText) or nameof(OverlayViewModel.GpuName)) Sync();
        }

        public void Sync()
        {
            if (_overlay == null) return;
            FoundText.Text = Found(_overlay);
            bool works = _overlay.WireViewConnected || _overlay.CardPinsWork;
            FoundText.Foreground = works ? Good : (Brush)FindResource("Secondary");
            // also while the WireView of a choice made earlier is unplugged, or there would be no way back
            bool choice = _overlay.PinCard != null && (_overlay.WireViewConnected || _overlay.PinSource != PinSource.Automatic);
            SourceBox.Visibility = choice ? Visibility.Visible : Visibility.Collapsed;
            _syncing = true;
            SourceBox.ItemsSource = new[] { "Automatic", "WireView", "Graphics card" };
            SourceBox.SelectedIndex = (int)_overlay.PinSource;
            _syncing = false;
            SourceBox.ToolTip = "Automatic: the WireView first, and the card while it is unplugged. Changes only the pins and their totals.";
        }

        private static string Found(OverlayViewModel o)
        {
            string? card = o.PinCard?.Name, wireView = o.WireViewModel;
            if (card != null && !o.CardPinsWork)
                return (wireView != null ? $"✓ Found your {wireView}. " : "") + $"Your {card} has pin sensors, but they give no numbers yet";
            if (card != null || wireView != null) return "✓ Found your " + string.Join(" and ", new[] { wireView, card }.Where(n => n != null));
            string name = DeviceNames.ShortGpu(o.GpuName);
            return (name.Length > 0 ? $"Your {name}" : "Your graphics card") + $" has no pin sensors KelVolt can read. WireView: {o.WireViewProblem}";
        }

        private void OnSource(object sender, SelectionChangedEventArgs e)
        {
            if (!_syncing && SourceBox.SelectedIndex >= 0) _overlay!.PinSource = (PinSource)SourceBox.SelectedIndex;
        }

        private void OnWhich(object sender, RoutedEventArgs e)
        {
            bool open = CardList.Visibility != Visibility.Visible;
            CardList.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            WhichText.Text = open ? "Hide the list" : "Which cards work?";
        }

        private void OnCopy(object sender, RoutedEventArgs e)
        {
            try
            {
                Copy(PinDetails.Text(_overlay!));
                CopyWord.Text = "Copied";
            }
            catch (ExternalException) { CopyWord.Text = "Could not copy, try again"; }      // another program has the clipboard open
        }

        private void OnReport(object sender, RoutedEventArgs e) => OpenPage(PinDetails.ReportPage(PinDetails.Text(_overlay!)));
    }
}
