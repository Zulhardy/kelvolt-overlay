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
            result = new SensorFrame(currents, volts, total, avgV);
            return true;
        }
    }
}
