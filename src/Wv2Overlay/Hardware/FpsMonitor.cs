using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Wv2Overlay.Hardware
{
    public enum FpsState { Off, Ready, NeedsSetup, Unavailable }

    /// <summary>
    /// Feeds the FPS boxes: listens for frame-present events while enabled, keeps statistics per program,
    /// and on every poll reports those of the program being played (see <see cref="FpsTargetPicker"/>).
    /// </summary>
    public sealed class FpsMonitor : IGpuSensorSource, IDisposable
    {
        // Windows delivers events once a second and each batch is one to three seconds old, so "is it still drawing" is judged by
        // when events last arrived (picker: 2 s), never by the age of the frames themselves.
        private const double ForgetAfter = 10, RecentWindow = 2;

        // A game in front that goes silent for up to ten seconds is frozen (compiling shaders, loading): it reads 0 FPS, like in other overlays.
        // Longer than that it is taken to have quit, crashed or been put away, and the boxes go blank (a frame time climbing for minutes is no use).

        private sealed class Track
        {
            public readonly FrameStatsCalculator Stats = new();
            public readonly Queue<double> Recent = new();
            public double LastArrival = double.NaN;   // when we last heard from this program (our clock), not when it drew
        }

        private readonly Func<IPresentSource> _factory;
        private readonly Func<int> _foreground;
        private readonly Func<double> _now;
        private readonly int _ownPid;
        private readonly Func<int, bool> _isIgnored;
        private readonly object _gate = new();
        private readonly object _switching = new();   // one start or stop at a time; taken before _gate
        private readonly Dictionary<int, Track> _tracks = new();
        private IPresentSource? _source;
        private bool _enabled;
        private FpsState _state = FpsState.Off;

        public FpsMonitor() : this(() => new EtwPresentListener(), FpsTargetPicker.ForegroundProcessId,
            () => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency, Environment.ProcessId, IsDesktopCompositor) { }

        public FpsMonitor(Func<IPresentSource> factory, Func<int> foregroundPid, Func<double> now, int ownPid, Func<int, bool>? isIgnored = null)
        {
            _factory = factory;
            _foreground = foregroundPid;
            _now = now;
            _ownPid = ownPid;
            _isIgnored = isIgnored ?? (_ => false);
        }

        public FpsState State { get { lock (_gate) return _state; } }

        /// <summary>Raised (on the thread that changed it) when <see cref="State"/> changes.</summary>
        public event Action? StateChanged;

        public bool Enabled
        {
            get { lock (_gate) return _enabled; }
            set
            {
                bool changed;
                lock (_switching)
                {
                    IPresentSource? stopped = null;
                    lock (_gate)
                    {
                        if (value == _enabled) return;
                        _enabled = value;
                        changed = value ? StartLocked() : StopLocked(out stopped);
                    }
                    // Not under _gate: stopping waits for the listener's thread, which may itself be waiting for _gate to hand over a frame.
                    stopped?.Stop();
                    (stopped as IDisposable)?.Dispose();
                }
                if (changed) StateChanged?.Invoke();
            }
        }

        private bool StartLocked()
        {
            var source = _factory();
            var result = source.Start();
            var previous = _state;
            _state = result switch { ListenResult.Started => FpsState.Ready, ListenResult.AccessDenied => FpsState.NeedsSetup, _ => FpsState.Unavailable };
            if (result == ListenResult.Started)
            {
                _source = source;
                source.Present += OnPresent;
            }
            else (source as IDisposable)?.Dispose();
            return _state != previous;
        }

        private bool StopLocked(out IPresentSource? source)
        {
            source = _source;
            _source = null;
            _tracks.Clear();
            var previous = _state;
            _state = FpsState.Off;
            if (source != null) source.Present -= OnPresent;
            return previous != FpsState.Off;
        }

        private void OnPresent(int pid, double seconds)
        {
            if (pid == _ownPid) return;
            lock (_gate)
            {
                if (!_enabled || _source == null) return;
                if (!_tracks.TryGetValue(pid, out var track)) _tracks[pid] = track = new Track();
                track.Stats.Add(seconds);
                double arrived = _now();
                track.LastArrival = arrived;
                track.Recent.Enqueue(arrived);
                while (track.Recent.Count > 0 && arrived - track.Recent.Peek() > RecentWindow) track.Recent.Dequeue();
            }
        }

        public GpuSensorReading Read()
        {
            lock (_gate)
            {
                if (!_enabled || _state != FpsState.Ready) return GpuSensorReading.Unavailable;
                double now = _now();
                foreach (var pid in _tracks.Where(t => now - t.Value.LastArrival > ForgetAfter).Select(t => t.Key).ToList()) _tracks.Remove(pid);

                var ignored = new HashSet<int> { _ownPid };
                var seen = new Dictionary<int, (double, int)>();
                foreach (var (pid, track) in _tracks)
                {
                    if (_isIgnored(pid)) ignored.Add(pid);
                    int recent = track.Recent.Count(t => now - t <= RecentWindow);
                    seen[pid] = (track.LastArrival, recent);
                }
                int front = _foreground();
                if (!ignored.Contains(front) && _tracks.TryGetValue(front, out var frozen) && now - frozen.LastArrival > RecentWindow && frozen.Stats.WasDrawing)
                {
                    var f = frozen.Stats.ComputeStalled(now, now - frozen.LastArrival);
                    return GpuSensorReading.Unavailable with { Fps = f.Fps, FrameTimeMs = f.WorstFrameMs, FrameAvgMs = f.AvgFrameMs, FpsLow1 = f.Low1Fps, FpsLow01 = f.Low01Fps };
                }
                int chosen = FpsTargetPicker.Pick(seen, front, ignored, now);
                if (chosen < 0 || !_tracks.TryGetValue(chosen, out var picked)) return GpuSensorReading.Unavailable;
                var s = picked.Stats.Compute(now, double.PositiveInfinity);   // liveness is judged by arrival above
                return GpuSensorReading.Unavailable with { Fps = s.Fps, FrameTimeMs = s.WorstFrameMs, FrameAvgMs = s.AvgFrameMs, FpsLow1 = s.Low1Fps, FpsLow01 = s.Low01Fps };
            }
        }

        /// <summary>The Windows desktop compositor presents every window; its frame rate is not a game's.</summary>
        private static bool IsDesktopCompositor(int pid)
        {
            try
            {
                using var p = Process.GetProcessById(pid);
                return string.Equals(p.ProcessName, "dwm", StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException) { return false; }   // the program already exited
        }

        public void Dispose() => Enabled = false;
    }
}
