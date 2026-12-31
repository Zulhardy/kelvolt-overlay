using System.Collections.Generic;
using System.Linq;
using Wv2Overlay.Device;

namespace Wv2Overlay.Hardware
{
    /// <summary>The GPU temperatures (°C), clocks (MHz), VRAM (MiB), loads (%), CPU clock (MHz) and frame statistics (FPS; slowest and average frame time in ms; 1% and 0.1% lows in FPS) and system RAM (MiB; speed in MT/s) and the 16-pin connector power, voltage and current as a monitoring tool reports them, and the whole card's power (W), the overlay shows; NaN when a value is unavailable. GpuDriver names the maker's driver that gave readings, empty for none. FanRpms is the speed of each of the card's fans, null when unknown, and FanPct the percentage of the fastest. CardPins is what the card's own pin sensor says, null without one. CpuTempC is the CPU package temperature (°C) from a monitoring tool; CpuTempFrom, HotSpotFrom and ConnectorFrom name the tool, empty for none. Never use <c>default</c>.</summary>
    public readonly record struct GpuSensorReading(double CoreC, double HotSpotC, double MemoryC,
        double CoreMHz = double.NaN, double MemoryMHz = double.NaN,
        double VramUsedMiB = double.NaN, double VramTotalMiB = double.NaN, double GpuLoadPct = double.NaN,
        double CpuLoadPct = double.NaN, double CpuMHz = double.NaN,
        double Fps = double.NaN, double FrameTimeMs = double.NaN, double FrameAvgMs = double.NaN, double FpsLow1 = double.NaN, double FpsLow01 = double.NaN,
        double RamUsedMiB = double.NaN, double RamTotalMiB = double.NaN, double RamSpeedMTs = double.NaN,
        double ConnectorW = double.NaN, double ConnectorV = double.NaN, double ConnectorA = double.NaN,
        double GpuPowerW = double.NaN, string GpuDriver = "", bool HotSpotFromDriver = false,
        IReadOnlyList<double>? FanRpms = null, double FanPct = double.NaN, SensorFrame? CardPins = null, double CpuTempC = double.NaN, string CpuTempFrom = "", string HotSpotFrom = "", string ConnectorFrom = "")
    {
        /// <summary>The speed of the fastest fan; NaN when unknown.</summary>
        public double FastestFanRpm => FanRpms is { Count: > 0 } fans ? fans.Max() : double.NaN;

        public static GpuSensorReading Unavailable { get; } = new(double.NaN, double.NaN, double.NaN);
    }

    /// <summary>One source of GPU values; fills what it knows and leaves the rest NaN. Must never throw.</summary>
    public interface IGpuSensorSource
    {
        GpuSensorReading Read();
    }
}
