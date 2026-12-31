namespace Wv2Overlay.Device
{
    /// <summary>One decoded sensor reading from a WireView, or from the pin sensor of a graphics card, which has no temperatures and checks.</summary>
    /// <param name="TemperaturesC">Onboard in, onboard out, external 1, external 2 (°C); NaN when a sensor reports nothing plausible.</param>
    /// <param name="FanPct">What the WireView tells its fan to do, 0 to 100 %; NaN where it does not say.</param>
    /// <param name="FanRpm">The measured speed of the fan; only a WireView with a tachometer tells it, NaN elsewhere.</param>
    public sealed record SensorFrame(
        double[] PinCurrentA,
        double[] PinVoltageV,
        double TotalCurrentA,
        double AvgVoltageV,
        double TotalPowerW = double.NaN,
        double[]? TemperaturesC = null,
        ushort FaultStatus = 0,
        ushort FaultLog = 0,
        string Model = DevicePoller.DeviceName,
        double FanPct = double.NaN,
        double FanRpm = double.NaN);
}
