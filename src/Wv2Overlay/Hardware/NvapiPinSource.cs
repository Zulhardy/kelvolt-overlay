using System;
using System.Buffers.Binary;
using System.Linq;
using System.Runtime.InteropServices;
using Wv2Overlay.Device;

namespace Wv2Overlay.Hardware
{
    public static class PinSensorDecoder
    {
        public const int FrameSize = 24;
        private const int Pins = 6, MostMilliVolts = 16000;

        /// <summary>Six pairs of millivolts and milliamps, high byte first, with pin 6 in front. Null when they cannot be a real reading.</summary>
        public static SensorFrame? Decode(ReadOnlySpan<byte> data)
        {
            if (data.Length != FrameSize) return null;
            double[] amps = new double[Pins], volts = new double[Pins];
            for (int pin = 0; pin < Pins; pin++)
            {
                var pair = data.Slice((Pins - 1 - pin) * 4, 4);
                int mV = BinaryPrimitives.ReadUInt16BigEndian(pair), mA = BinaryPrimitives.ReadUInt16BigEndian(pair[2..]);
                if (mV > MostMilliVolts || mA == 0xFFFF || (mV == 0 && mA != 0)) return null;
                (volts[pin], amps[pin]) = (mV / 1000.0, mA / 1000.0);
            }
            if (volts.All(v => v == 0)) return null;      // a sensor that is not ready answers with zeros
            return new SensorFrame(amps, volts, amps.Sum(), volts.Average(), amps.Zip(volts, (a, v) => a * v).Sum());
        }
    }

    /// <summary>
    /// The current through each pin of a card on the <see cref="PinSensorCards"/> list, from the sensor chip on the card. The NVIDIA driver (nvapi64.dll)
    /// passes the question on; it only reads. Never tried on a real card.
    /// </summary>
    public sealed class NvapiPinSource : NativeGpuSource
    {
        public const string Dll = "nvapi64.dll";
        public const uint IdGetPciIdentifiers = 0x2DDFB66E, IdGetBusId = 0x1BE0B8E5, IdI2cReadEx = 0x4D7B0709;
        public const int NoImplementation = -3, NotSupported = -104;

        /// <summary>Failed answers in a row that keep the last numbers, as with a WireView: another program may be using the sensor.</summary>
        private const int MissesAllowed = 2;

        /// <summary>NVIDIA's NV_I2C_INFO_EX, version 3.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct I2cInfo
        {
            public uint Version, DisplayMask;
            public byte IsDdcPort, Address;
            public IntPtr Register;
            public uint RegisterSize;
            public IntPtr Data;
            public uint DataSize, OldSpeed, Speed;
            public byte Port;
            public uint IsPortSet;
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate int PciIdentifiersFn(IntPtr gpu, out uint device, out uint subsystem, out uint revision, out uint extended);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate int BusIdFn(IntPtr gpu, out uint bus);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate int I2cReadFn(IntPtr gpu, ref I2cInfo info, ref uint reserved);

        private readonly GpuCard _card;
        private readonly Func<uint, Delegate?> _find;
        private bool _open, _refused;
        private IntPtr _gpu;
        private I2cReadFn? _read;
        private SensorFrame? _last;
        private int _misses;

        public NvapiPinSource(GpuCard card) : this(card, InDriver) { }

        /// <param name="find">The driver's function for an id, as one of the delegates above; null when it has none.</param>
        public NvapiPinSource(GpuCard card, Func<uint, Delegate?> find)
        {
            _card = card;
            _find = find;
        }

        /// <summary>How the sensor answered last, for a report about a card that does not work.</summary>
        public static string LastAnswer { get; private set; } = "not asked yet";

        private static Delegate? InDriver(uint id) => id switch
        {
            IdGetPciIdentifiers => NvapiThermalSource.InDriver<PciIdentifiersFn>(id),
            IdGetBusId => NvapiThermalSource.InDriver<BusIdFn>(id),
            IdI2cReadEx => NvapiThermalSource.InDriver<I2cReadFn>(id),
            _ => NvapiThermalSource.InDriver(id),
        };

        protected override bool SetUp()
        {
            Close();
            if (PinSensorCards.Find(_card) == null) return false;
            var init = Function<NvapiThermalSource.PlainFn>(NvapiThermalSource.IdInitialize);
            var enumGpus = Function<NvapiThermalSource.EnumGpusFn>(NvapiThermalSource.IdEnumPhysicalGpus);
            var identify = Function<PciIdentifiersFn>(IdGetPciIdentifiers);
            var busOf = Function<BusIdFn>(IdGetBusId);
            var read = Function<I2cReadFn>(IdI2cReadEx);
            if (init() != 0) { LastAnswer = "the driver did not start"; return false; }
            _open = true;
            var handles = new IntPtr[64];
            if (enumGpus(handles, out int count) != 0) count = 0;
            // the driver has to name the same card as Windows did, in the same slot, or nothing is asked
            for (int i = 0; i < count; i++)
                if (identify(handles[i], out _, out uint subsystem, out _, out _) == 0 && subsystem == _card.Subsystem
                    && busOf(handles[i], out uint bus) == 0 && bus == _card.Bus)
                {
                    (_gpu, _read) = (handles[i], read);
                    return true;
                }
            LastAnswer = "the driver did not find the card";
            return false;
        }

        protected override GpuSensorReading? Ask()
        {
            if (_refused) return GpuSensorReading.Unavailable;
            var data = new byte[PinSensorDecoder.FrameSize];
            int answer = ReadSensor(data);
            if (answer is NoImplementation or NotSupported)
            {
                _refused = true;
                LastAnswer = $"not supported by the driver ({answer})";
                return GpuSensorReading.Unavailable;
            }
            var frame = answer == 0 ? PinSensorDecoder.Decode(data) : null;
            LastAnswer = frame != null ? "works" : answer == 0 ? "numbers that cannot be right: " + Convert.ToHexString(data) : $"driver error {answer}";
            if (frame != null) (_last, _misses) = (frame, 0);
            else if (++_misses > MissesAllowed)
            {
                _last = null;
                if (answer != 0) return null;      // the driver is set up again some polls later
            }
            return GpuSensorReading.Unavailable with { CardPins = _last };
        }

        private int ReadSensor(byte[] data)
        {
            uint reserved = 0;
            IntPtr memory = Marshal.AllocHGlobal(1 + data.Length);      // the register's number, then room for the answer
            try
            {
                Marshal.WriteByte(memory, 0x80);
                Marshal.Copy(data, 0, memory + 1, data.Length);
                var info = new I2cInfo
                {
                    Version = (uint)Marshal.SizeOf<I2cInfo>() | 3 << 16, Address = 0x56, Register = memory, RegisterSize = 1,
                    Data = memory + 1, DataSize = (uint)data.Length, OldSpeed = 0xFFFF, Speed = 4, Port = 1, IsPortSet = 1,
                };
                int answer = _read!(_gpu, ref info, ref reserved);
                Marshal.Copy(memory + 1, data, 0, data.Length);
                return answer;
            }
            finally { Marshal.FreeHGlobal(memory); }
        }

        /// <summary>A card's handle must not be used after this, so it is forgotten first (see <see cref="NvapiThermalSource"/>).</summary>
        private void Close()
        {
            _gpu = IntPtr.Zero;
            _read = null;
            _misses = 0;
            if (!_open) return;
            _open = false;
            (_find(NvapiThermalSource.IdUnload) as NvapiThermalSource.PlainFn)?.Invoke();
        }

        private T Function<T>(uint id) where T : Delegate
        {
            if (_find(id) is T found) return found;
            LastAnswer = $"the driver has no function 0x{id:X8}";
            throw new EntryPointNotFoundException($"nvapi64.dll has no function 0x{id:X8}");
        }
    }
}
