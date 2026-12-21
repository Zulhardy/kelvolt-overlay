namespace Wv2Overlay.Hardware
{
    /// <summary>The GPU temperatures (°C), clocks (MHz), VRAM (MiB), loads (%) and CPU clock (MHz) the overlay shows; NaN when a value is unavailable. Never use <c>default</c>.</summary>
    public readonly record struct GpuSensorReading(double CoreC, double HotSpotC, double MemoryC,
        double CoreMHz = double.NaN, double MemoryMHz = double.NaN,
        double VramUsedMiB = double.NaN, double VramTotalMiB = double.NaN, double GpuLoadPct = double.NaN,
        double CpuLoadPct = double.NaN, double CpuMHz = double.NaN)
    {
        public static GpuSensorReading Unavailable { get; } = new(double.NaN, double.NaN, double.NaN);
    }

    /// <summary>One source of GPU values; fills what it knows and leaves the rest NaN. Must never throw.</summary>
    public interface IGpuSensorSource
    {
        GpuSensorReading Read();
    }
}
