using System.Globalization;
using Wv2Overlay.Device;
using Wv2Overlay.Display;

namespace Wv2Overlay.Ui
{
    public sealed class OverlayViewModel : ObservableBase
    {
        private const string Dash = "—";
        private string? _gpuName;
        private bool _showGpuName = true;
        private string _statusText = "Disconnected";
        private bool _statusOk;
        private int _decimals = 1;
        private LinkState _state = LinkState.Disconnected;
        private SensorFrame? _frame;

        public OverlayViewModel()
        {
            var tiles = new TileViewModel[SensorParser.PinCount];
            for (int i = 0; i < tiles.Length; i++) tiles[i] = new TileViewModel($"Pin {i + 1}");
            Tiles = tiles;
        }

        public System.Collections.Generic.IReadOnlyList<TileViewModel> Tiles { get; }

        public string? GpuName
        {
            get => _gpuName;
            set { if (Set(ref _gpuName, value)) Raise(nameof(GpuHeaderVisible)); }
        }

        public bool ShowGpuName
        {
            get => _showGpuName;
            set { if (Set(ref _showGpuName, value)) Raise(nameof(GpuHeaderVisible)); }
        }

        public bool GpuHeaderVisible => _showGpuName && !string.IsNullOrWhiteSpace(_gpuName);
        public string StatusText { get => _statusText; private set => Set(ref _statusText, value); }
        public bool StatusOk { get => _statusOk; private set => Set(ref _statusOk, value); }

        public int Decimals
        {
            get => _decimals;
            set { if (Set(ref _decimals, System.Math.Min(3, System.Math.Max(1, value)))) Render(); }
        }

        public void Apply(LinkState state, SensorFrame? frame)
        {
            _state = state;
            _frame = state == LinkState.Connected ? frame : null;
            Render();
        }

        private void Render()
        {
            switch (_state)
            {
                case LinkState.Connected when _frame != null:
                    StatusText = "Connected · " + DevicePoller.DeviceName;
                    StatusOk = true;
                    string format = "0." + new string('0', _decimals);
                    for (int i = 0; i < Tiles.Count; i++)
                    {
                        double a = _frame.PinCurrentA[i];
                        Tiles[i].ValueText = a.ToString(format, CultureInfo.InvariantCulture) + " A";
                        Tiles[i].Level = TileClassifier.Classify(a);
                        Tiles[i].Fill = TileClassifier.Fraction(a);
                    }
                    break;
                default:
                    StatusText = _state switch
                    {
                        LinkState.Unsupported => "Unsupported device",
                        LinkState.LockDenied => "USB lock blocked (WireView2 runs as another user?)",
                        _ => "Disconnected",
                    };
                    StatusOk = false;
                    foreach (var t in Tiles) { t.ValueText = Dash; t.Level = TileLevel.Blue; t.Fill = 0; }
                    break;
            }
        }
    }
}
