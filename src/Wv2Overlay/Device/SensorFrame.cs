namespace Wv2Overlay.Device
{
    /// <summary>One decoded sensor reading from a WireView Pro II.</summary>
    /// <param name="TemperaturesC">Onboard in, onboard out, external 1, external 2 (°C); NaN when a sensor reports nothing plausible.</param>
    public sealed record SensorFrame(
        double[] PinCurrentA,
        double[] PinVoltageV,
        double TotalCurrentA,
        double AvgVoltageV,
        double TotalPowerW = double.NaN,
        double[]? TemperaturesC = null,
        ushort FaultStatus = 0,
        ushort FaultLog = 0);
}
