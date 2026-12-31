using System.Collections.Generic;
using System.Linq;

namespace Wv2Overlay.Hardware
{
    /// <summary>
    /// The Hot Spot temperature and the 16-pin readings that the monitoring tools have. Each comes from the first tool, in the given
    /// order, that has it right now, and says which; the connector's power, voltage and current are always one tool's.
    /// </summary>
    public sealed class GpuToolsSource : IGpuSensorSource
    {
        private readonly (string Name, IGpuSensorSource Source)[] _tools;

        public GpuToolsSource(params (string, IGpuSensorSource)[] tools) => _tools = tools;

        public static GpuToolsSource CreateDefault() => new(("HWiNFO", new HwInfoHotSpotSource()), ("AIDA64", new Aida64HotSpotSource()),
            ("GPU-Z", new GpuZHotSpotSource()));

        public IEnumerable<string> Order => _tools.Select(t => t.Name);

        public GpuSensorReading Read()
        {
            var merged = GpuSensorReading.Unavailable;
            foreach (var (name, source) in _tools)
            {
                var r = source.Read();
                if (merged.HotSpotFrom.Length == 0 && !double.IsNaN(r.HotSpotC)) merged = merged with { HotSpotC = r.HotSpotC, HotSpotFrom = name };
                if (merged.ConnectorFrom.Length == 0 && !(double.IsNaN(r.ConnectorW) && double.IsNaN(r.ConnectorV) && double.IsNaN(r.ConnectorA)))
                    merged = merged with { ConnectorW = r.ConnectorW, ConnectorV = r.ConnectorV, ConnectorA = r.ConnectorA, ConnectorFrom = name };
                if (merged.HotSpotFrom.Length > 0 && merged.ConnectorFrom.Length > 0) break;      // the others are left alone
            }
            return merged;
        }
    }
}
