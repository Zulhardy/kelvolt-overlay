namespace Wv2Overlay.Device
{
    /// <summary>One decoded sensor reading from a WireView Pro II.</summary>
    public sealed record SensorFrame(
        double[] PinCurrentA,
        double[] PinVoltageV,
        double TotalCurrentA,
        double AvgVoltageV);
}
