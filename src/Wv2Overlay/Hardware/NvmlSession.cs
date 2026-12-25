using System;
using System.Runtime.InteropServices;

namespace Wv2Overlay.Hardware
{
    /// <summary>
    /// The one connection to NVIDIA's nvml.dll that all its readings share. The library counts how often it was opened and only lets go of a
    /// dead driver when it was closed as often, so it is opened once here, and closed before it is opened again.
    /// </summary>
    public sealed class NvmlSession
    {
        /// <summary>Failed answers in a row, from any reading, that mean the connection is gone. A card without one of the readings never gets there.</summary>
        public const int LostAfter = 5;
        public const int RetryMs = 10_000;

        public delegate int FindDevice(out IntPtr device);

        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int nvmlInit_v2();
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int nvmlShutdown();
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out IntPtr device);

        /// <summary>The installed driver.</summary>
        public static NvmlSession Shared { get; } = new NvmlSession(nvmlInit_v2, nvmlShutdown, (out IntPtr device) => nvmlDeviceGetHandleByIndex_v2(0, out device), () => Environment.TickCount64);

        private readonly object _gate = new object();
        private readonly Func<int> _open, _close;
        private readonly FindDevice _find;
        private readonly Func<long> _nowMs;
        private IntPtr _device;
        private bool _isOpen, _answered;
        private int _failures;
        private long _retryAt = long.MinValue;

        public NvmlSession(Func<int> open, Func<int> close, FindDevice find, Func<long> nowMs)
        {
            _open = open;
            _close = close;
            _find = find;
            _nowMs = nowMs;
        }

        /// <summary>Asks the first card something; false when it gave no answer. Throws when the driver file or a function is missing.</summary>
        /// <param name="call">Gets the card's handle and gives the library's result, 0 for an answer.</param>
        public bool Ask(Func<IntPtr, int> call)
        {
            lock (_gate)
            {
                if (!_isOpen && !Open()) return false;
                if (Result(() => call(_device)) == 0)
                {
                    _answered = true;
                    _failures = 0;
                    return true;
                }
                if (++_failures >= LostAfter) Close(_answered ? 0 : RetryMs);      // one that worked is opened again at once
                return false;
            }
        }

        private bool Open()
        {
            if (_nowMs() < _retryAt) return false;
            if (Result(_open) != 0) { _retryAt = _nowMs() + RetryMs; return false; }
            _isOpen = true;
            if (Result(() => _find(out _device)) == 0) return true;
            Close(RetryMs);
            return false;
        }

        private void Close(int waitMs)
        {
            _isOpen = _answered = false;
            _failures = 0;
            _device = IntPtr.Zero;
            _retryAt = _nowMs() + waitMs;
            Result(_close);
        }

        private static int Result(Func<int> call)
        {
            try { return call(); }
            catch (SEHException) { return -1; }      // the driver itself failed
        }
    }
}
