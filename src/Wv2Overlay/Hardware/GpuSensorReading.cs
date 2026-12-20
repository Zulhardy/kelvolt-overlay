namespace Wv2Overlay.Hardware
{
    /// <summary>The three GPU temperatures the overlay shows (°C); NaN when a value is unavailable. Never use <c>default</c>.</summary>
    public readonly record struct GpuSensorReading(double CoreC, double HotSpotC, double MemoryC)
    {
        public static GpuSensorReading Unavailable { get; } = new(double.NaN, double.NaN, double.NaN);
    }

    /// <summary>One source of GPU values; fills what it knows and leaves the rest NaN. Must never throw.</summary>
    public interface IGpuSensorSource
    {
        GpuSensorReading Read();
    }
}
