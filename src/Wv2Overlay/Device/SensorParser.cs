using System;
using System.Buffers.Binary;

namespace Wv2Overlay.Device
{
    /// <summary>
    /// Decodes the 100-byte reply to command 0x04 (read sensor values) of a WireView Pro II.
    /// Layout (little-endian): six 12-byte pin blocks from offset 12 {int16 mV, pad, uint32 mA, uint32 mW},
    /// total current uint32 mA at 88, average voltage uint16 mV at 92.
    /// </summary>
    public static class SensorParser
    {
        public const int FrameSize = 100;
        public const int PinCount = 6;
        private const int PinBlockStart = 12;
        private const int PinBlockSize = 12;
        private const int TotalCurrentOffset = 88;
        private const int AvgVoltageOffset = 92;
        private const uint MaxPlausibleMilliAmps = 100_000; // 100 A per pin is beyond any real reading

        // Offsets 0..7: four int16 temperatures in 0.1 °C (onboard in, onboard out, external 1, external 2) and
        // offset 84: total power uint32 mW. Both are confirmed against the captured fixture (38.4/45.3/33.3/32.8 °C,
        // 86.714 W = 7.205 A x 12.035 V). Byte 94 is the wattage the power supply offers (0 = 600 W, 1 = 450 W, 2 = 300 W, 3 = 150 W),
        // so the fault words follow at 96 and 98, as LibreHardwareMonitor and wireview-linux read them too. The fixture has them all
        // zero: the order of their bits is not confirmed until a frame with an active fault is captured.
        public const int TemperatureCount = 4;
        private const int TemperatureOffset = 0;
        private const int TotalPowerOffset = 84;
        private const int FaultStatusOffset = 96;
        private const int FaultLogOffset = 98;
        private const double MinPlausibleC = -40, MaxPlausibleC = 150;

        public static bool TryParse(ReadOnlySpan<byte> frame, out SensorFrame result)
        {
            result = null!;
            if (frame.Length != FrameSize) return false;

            var currents = new double[PinCount];
            var volts = new double[PinCount];
            for (int i = 0; i < PinCount; i++)
            {
                int o = PinBlockStart + PinBlockSize * i;
                uint mA = BinaryPrimitives.ReadUInt32LittleEndian(frame.Slice(o + 4, 4));
                if (mA >= MaxPlausibleMilliAmps) return false;
                currents[i] = mA / 1000.0;
                volts[i] = BinaryPrimitives.ReadInt16LittleEndian(frame.Slice(o, 2)) / 1000.0;
            }

            double total = BinaryPrimitives.ReadUInt32LittleEndian(frame.Slice(TotalCurrentOffset, 4)) / 1000.0;
            double avgV = BinaryPrimitives.ReadUInt16LittleEndian(frame.Slice(AvgVoltageOffset, 2)) / 1000.0;
            double powerW = BinaryPrimitives.ReadUInt32LittleEndian(frame.Slice(TotalPowerOffset, 4)) / 1000.0;
            var temps = new double[TemperatureCount];
            for (int i = 0; i < temps.Length; i++)
            {
                double c = BinaryPrimitives.ReadInt16LittleEndian(frame.Slice(TemperatureOffset + 2 * i, 2)) / 10.0;
                temps[i] = c >= MinPlausibleC && c <= MaxPlausibleC ? c : double.NaN;
            }
            ushort status = BinaryPrimitives.ReadUInt16LittleEndian(frame.Slice(FaultStatusOffset, 2));
            ushort log = BinaryPrimitives.ReadUInt16LittleEndian(frame.Slice(FaultLogOffset, 2));

            result = new SensorFrame(currents, volts, total, avgV, powerW, temps, status, log);
            return true;
        }
    }
}
