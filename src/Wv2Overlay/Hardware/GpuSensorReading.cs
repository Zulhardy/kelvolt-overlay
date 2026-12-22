namespace Wv2Overlay.Hardware
{
    /// <summary>The GPU temperatures (°C), clocks (MHz), VRAM (MiB), loads (%), CPU clock (MHz) and frame statistics (FPS; slowest and average frame time in ms; 1% and 0.1% lows in FPS) the overlay shows; NaN when a value is unavailable. Never use <c>default</c>.</summary>
    public readonly record struct GpuSensorReading(double CoreC, double HotSpotC, double MemoryC,
        double CoreMHz = double.NaN, double MemoryMHz = double.NaN,
        double VramUsedMiB = double.NaN, double VramTotalMiB = double.NaN, double GpuLoadPct = double.NaN,
        double CpuLoadPct = double.NaN, double CpuMHz = double.NaN,
        double Fps = double.NaN, double FrameTimeMs = double.NaN, double FrameAvgMs = double.NaN, double FpsLow1 = double.NaN, double FpsLow01 = double.NaN)
    {
        public static GpuSensorReading Unavailable { get; } = new(double.NaN, double.NaN, double.NaN);

        /// <summary>The program's latest frames for the graphs that plot every one; null when there are none.</summary>
        public System.Collections.Generic.IReadOnlyList<(double SecondsAgo, double Ms)>? Frames { get; init; }
    }

    /// <summary>One source of GPU values; fills what it knows and leaves the rest NaN. Must never throw.</summary>
    public interface IGpuSensorSource
    {
        GpuSensorReading Read();
    }
}
