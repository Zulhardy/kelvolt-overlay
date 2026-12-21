using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace Wv2Overlay.Hardware
{
    public enum ListenResult { Started, AccessDenied, Failed }

    /// <summary>A source of "this process just presented a frame" events (process id, seconds on a monotonic clock).</summary>
    public interface IPresentSource
    {
        ListenResult Start();
        void Stop();
        event Action<int, double>? Present;
    }

    /// <summary>
    /// Listens to the Windows "Microsoft-Windows-DXGI" provider for Present_Start (event 42) through a real-time ETW session,
    /// the same source PresentMon uses. It needs administrator rights or membership of "Performance Log Users", not both.
    /// Only the event header is read (process id, time stamp), so no payload decoding and no extra library is needed.
    /// </summary>
    public sealed class EtwPresentListener : IPresentSource, IDisposable
    {
        private const string SessionName = "WV2Overlay-FPS";
        private const int PresentStartEventId = 42;
        private static readonly Guid DxgiProvider = new Guid("CA11C036-0102-4A2D-A6AD-F03CFED5D3C9");

        private const uint ErrorAccessDenied = 5, ErrorAlreadyExists = 183;
        private const uint RealTimeMode = 0x00000100, TracedGuidFlag = 0x00020000;
        private const uint ProcessTraceModeRealTime = 0x00000100, ProcessTraceModeEventRecord = 0x10000000;
        private const uint ControlStop = 1, EnableProvider = 1, LevelInformation = 4;
        private const ulong InvalidTraceHandle = ulong.MaxValue;
        private const long SystemClockThreshold = 1_000_000_000_000_000;   // a system-clock stamp in 100 ns units is about 1.3e17; a counter reading is far smaller
        private const int PropertiesBytes = 4096;   // generous: structure plus room for the logger and file names

        [StructLayout(LayoutKind.Sequential)]
        private struct WnodeHeader
        {
            public uint BufferSize, ProviderId;
            public ulong HistoricalContext;
            public long TimeStamp;
            public Guid Guid;
            public uint ClientContext, Flags;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct EventTraceProperties
        {
            public WnodeHeader Wnode;
            public uint BufferSize, MinimumBuffers, MaximumBuffers, MaximumFileSize, LogFileMode, FlushTimer, EnableFlags, AgeLimit;
            public uint NumberOfBuffers, FreeBuffers, EventsLost, BuffersWritten, LogBuffersLost, RealTimeBuffersLost;
            public IntPtr LoggerThreadId;
            public uint LogFileNameOffset, LoggerNameOffset;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct EventTrace
        {
            public ushort Size; public byte HeaderType, MarkerFlags;
            public byte Type, Level; public ushort Version;   // the 4-byte class union, flattened
            public uint ThreadId, ProcessId;
            public long TimeStamp;
            public Guid Guid;
            public ulong ProcessorTime;
            public uint InstanceId, ParentInstanceId;
            public Guid ParentGuid;
            public IntPtr MofData;
            public uint MofLength, ClientContext;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct TimeZoneInformation
        {
            public int Bias;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)] public ushort[] StandardName;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)] public ushort[] StandardDate;
            public int StandardBias;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)] public ushort[] DaylightName;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)] public ushort[] DaylightDate;
            public int DaylightBias;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct TraceLogfileHeader
        {
            public uint BufferSize, Version, ProviderVersion, NumberOfProcessors;
            public long EndTime;
            public uint TimerResolution, MaximumFileSize, LogFileMode, BuffersWritten;
            public Guid LogInstanceGuid;
            public IntPtr LoggerName, LogFileName;
            public TimeZoneInformation TimeZone;
            public long BootTime, PerfFreq, StartTime;
            public uint ReservedFlags, BuffersLost;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct EventTraceLogfile
        {
            public IntPtr LogFileName, LoggerName;
            public long CurrentTime;
            public uint BuffersRead, ProcessTraceMode;
            public EventTrace CurrentEvent;
            public TraceLogfileHeader LogfileHeader;
            public IntPtr BufferCallback;
            public uint BufferSize, Filled, EventsLost;
            public IntPtr EventRecordCallback;
            public uint IsKernelTrace;
            public IntPtr Context;
        }

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate void EventRecordCallback(IntPtr eventRecord);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] private static extern uint StartTraceW(out ulong handle, string name, IntPtr properties);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] private static extern uint ControlTraceW(ulong handle, string name, IntPtr properties, uint control);
        [DllImport("advapi32.dll")] private static extern uint EnableTraceEx2(ulong handle, ref Guid provider, uint control, byte level, ulong matchAny, ulong matchAll, uint timeout, IntPtr parameters);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] private static extern ulong OpenTraceW(ref EventTraceLogfile logfile);
        [DllImport("advapi32.dll")] private static extern uint ProcessTrace(ulong[] handles, uint count, IntPtr start, IntPtr end);
        [DllImport("advapi32.dll")] private static extern uint CloseTrace(ulong handle);
        [DllImport("kernel32.dll")] private static extern bool QueryPerformanceFrequency(out long frequency);

        private readonly object _gate = new object();
        private readonly double _ticksPerSecond;
        private ulong _session, _trace = InvalidTraceHandle;
        private IntPtr _logger = IntPtr.Zero;
        private EventRecordCallback? _callback;
        private Thread? _thread;
        private double _systemToMonotonic;   // adds to a system-clock time (seconds) to give the Stopwatch clock the rest of the app uses

        public EtwPresentListener()
        {
            QueryPerformanceFrequency(out long frequency);
            _ticksPerSecond = frequency > 0 ? frequency : 10_000_000;
        }

        /// <summary>Raised on the listener's own thread for every Present_Start: process id, seconds (QueryPerformanceCounter time).</summary>
        public event Action<int, double>? Present;

        public static bool IsAccessDenied(int win32Error) => win32Error == ErrorAccessDenied;

        /// <summary>An event's raw time stamp as seconds on the Stopwatch clock.</summary>
        public static double ToSeconds(long raw, double ticksPerSecond, double systemToMonotonic) =>
            raw > SystemClockThreshold ? raw / 1e7 + systemToMonotonic : raw / ticksPerSecond;

        /// <summary>The offset between the system clock and the Stopwatch clock, taken as the smallest of a few samples so a pause between the two reads does not count.</summary>
        private void CalibrateClocks()
        {
            double best = double.MaxValue;
            for (int i = 0; i < 5; i++)
            {
                double monotonic = System.Diagnostics.Stopwatch.GetTimestamp() / (double)System.Diagnostics.Stopwatch.Frequency;
                double system = DateTime.UtcNow.ToFileTimeUtc() / 1e7;
                best = Math.Min(best, monotonic - system);
            }
            _systemToMonotonic = best;
        }

        private IntPtr NewProperties()
        {
            IntPtr p = Marshal.AllocHGlobal(PropertiesBytes);
            for (int i = 0; i < PropertiesBytes; i += 8) Marshal.WriteInt64(p, i, 0);
            int size = Marshal.SizeOf<EventTraceProperties>();
            var props = new EventTraceProperties
            {
                Wnode = new WnodeHeader { BufferSize = PropertiesBytes, ClientContext = 1, Flags = TracedGuidFlag },   // 1 = QPC time stamps
                // Small buffers and a one-second flush: without them events reach us two or three seconds late and FPS reads a stale second.
                BufferSize = 1, MinimumBuffers = 8, MaximumBuffers = 64, FlushTimer = 1,
                LogFileMode = RealTimeMode,
                LogFileNameOffset = (uint)size,
                LoggerNameOffset = (uint)(size + 2048),
            };
            Marshal.StructureToPtr(props, p, false);
            return p;
        }

        public ListenResult Start()
        {
            lock (_gate)
            {
                if (_thread != null) return ListenResult.Started;
                IntPtr props = IntPtr.Zero;
                try
                {
                    props = NewProperties();
                    CalibrateClocks();
                    uint error = StartTraceW(out _session, SessionName, props);
                    if (error == ErrorAlreadyExists)
                    {
                        // a session of ours left behind by a crash: stop it by name and start again
                        IntPtr old = NewProperties();
                        try { ControlTraceW(0, SessionName, old, ControlStop); } finally { Marshal.FreeHGlobal(old); }
                        Marshal.FreeHGlobal(props);
                        props = NewProperties();
                        error = StartTraceW(out _session, SessionName, props);
                    }
                    if (error != 0) return Fail(error);

                    var provider = DxgiProvider;
                    error = EnableTraceEx2(_session, ref provider, EnableProvider, (byte)LevelInformation, 0x2, 0, 0, IntPtr.Zero);
                    if (error != 0) { StopSession(props); return Fail(error); }

                    _callback = OnEvent;
                    _logger = Marshal.StringToHGlobalUni(SessionName);
                    var logfile = new EventTraceLogfile
                    {
                        LoggerName = _logger,
                        ProcessTraceMode = ProcessTraceModeRealTime | ProcessTraceModeEventRecord,
                        EventRecordCallback = Marshal.GetFunctionPointerForDelegate(_callback),
                        LogfileHeader = new TraceLogfileHeader
                        {
                            TimeZone = new TimeZoneInformation
                            {
                                StandardName = new ushort[32], StandardDate = new ushort[8], DaylightName = new ushort[32], DaylightDate = new ushort[8],
                            },
                        },
                    };
                    _trace = OpenTraceW(ref logfile);
                    if (_trace == InvalidTraceHandle) { uint e = (uint)Marshal.GetLastWin32Error(); StopSession(props); return Fail(e); }

                    ulong trace = _trace;
                    _thread = new Thread(() =>
                    {
                        uint result = ProcessTrace(new[] { trace }, 1, IntPtr.Zero, IntPtr.Zero);
                        if (result != 0) System.Diagnostics.Trace.TraceWarning("FPS listener stopped with error " + result);
                    }) { IsBackground = true, Name = "FPS listener" };
                    _thread.Start();
                    return ListenResult.Started;
                }
                catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException || ex is MarshalDirectiveException || ex is SEHException)
                {
                    System.Diagnostics.Trace.TraceWarning("FPS listener unavailable: " + ex.Message);
                    Cleanup();
                    return ListenResult.Failed;
                }
                finally { if (props != IntPtr.Zero) Marshal.FreeHGlobal(props); }
            }
        }

        private ListenResult Fail(uint error)
        {
            Cleanup();
            return IsAccessDenied((int)error) ? ListenResult.AccessDenied : ListenResult.Failed;
        }

        private void StopSession(IntPtr props)
        {
            if (_session != 0) ControlTraceW(_session, SessionName, props, ControlStop);
            _session = 0;
        }

        private void Cleanup()
        {
            if (_logger != IntPtr.Zero) { Marshal.FreeHGlobal(_logger); _logger = IntPtr.Zero; }
            _session = 0;
            _trace = InvalidTraceHandle;
            _callback = null;
        }

        private void OnEvent(IntPtr record)
        {
            try
            {
                // EVENT_RECORD.EventHeader: ProcessId at 12, TimeStamp at 16, ProviderId at 24, EventDescriptor.Id at 40
                if ((ushort)Marshal.ReadInt16(record, 40) != PresentStartEventId) return;
                var provider = new byte[16];
                Marshal.Copy(IntPtr.Add(record, 24), provider, 0, 16);
                if (new Guid(provider) != DxgiProvider) return;
                int pid = Marshal.ReadInt32(record, 12);
                long raw = Marshal.ReadInt64(record, 16);
                // Windows stamps these events with the system clock (100 ns since 1601) whatever clock was asked for; older ones use QueryPerformanceCounter.
                double seconds = ToSeconds(raw, _ticksPerSecond, _systemToMonotonic);
                Present?.Invoke(pid, seconds);
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceError("FPS event failed: " + ex); }
        }

        /// <summary>Events the session dropped because we were too slow (events, real-time buffers); null when not running. Lost events would make frames look longer than they were.</summary>
        public (uint Events, uint Buffers)? Lost()
        {
            lock (_gate)
            {
                if (_thread == null || _session == 0) return null;
                IntPtr props = NewProperties();
                try
                {
                    if (ControlTraceW(_session, SessionName, props, 0) != 0) return null;   // 0 = query
                    var p = Marshal.PtrToStructure<EventTraceProperties>(props);
                    return (p.EventsLost, p.RealTimeBuffersLost);
                }
                finally { Marshal.FreeHGlobal(props); }
            }
        }

        public void Stop()
        {
            Thread? thread;
            lock (_gate)
            {
                thread = _thread;
                if (thread == null) return;
                _thread = null;
                IntPtr props = NewProperties();
                try { StopSession(props); }
                finally { Marshal.FreeHGlobal(props); }
                if (_trace != InvalidTraceHandle) CloseTrace(_trace);
            }
            thread.Join(2000);
            lock (_gate) Cleanup();
        }

        public void Dispose() => Stop();
    }
}
