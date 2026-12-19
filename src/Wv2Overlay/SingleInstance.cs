using System;
using System.Threading;

namespace Wv2Overlay
{
    /// <summary>Ensures only one overlay runs per user session (two would fight over the serial port).</summary>
    public static class SingleInstance
    {
        public const string DefaultName = "Local\\Wv2Overlay.SingleInstance";

        public static bool TryAcquire(string name, out IDisposable? handle)
        {
            var mutex = new Mutex(true, name, out bool createdNew);
            if (!createdNew)
            {
                mutex.Dispose();
                handle = null;
                return false;
            }
            handle = new Handle(mutex);
            return true;
        }

        private sealed class Handle : IDisposable
        {
            private readonly Mutex _mutex;
            public Handle(Mutex mutex) => _mutex = mutex;
            public void Dispose()
            {
                try { _mutex.ReleaseMutex(); } catch (ApplicationException) { }
                _mutex.Dispose();
            }
        }
    }
}
