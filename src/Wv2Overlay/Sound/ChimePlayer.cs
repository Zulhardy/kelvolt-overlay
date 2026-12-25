using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Sound
{
    /// <summary>Plays the sounds through Windows. A new sound cuts off the one before it.</summary>
    public sealed class ChimePlayer
    {
        private const uint Async = 0x0001, NoDefault = 0x0002, Memory = 0x0004;

        [DllImport("winmm.dll", ExactSpelling = true), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern bool PlaySoundW(IntPtr sound, IntPtr module, uint flags);

        private readonly object _lock = new object();

        /// <summary>Windows reads this while it plays, so it must stay, and stay in its place, until the next one starts.</summary>
        private byte[] _playing = Array.Empty<byte>();

        /// <summary>Not on the caller's thread: waking up a speaker or headset can take a moment.</summary>
        public Task Play(AlarmSound sound, Chime chime, int volume, double longest = double.PositiveInfinity) => sound == AlarmSound.Off ? Task.CompletedTask : Task.Run(() =>
        {
            var made = ChimeMaker.Wave(sound, chime, volume, longest);
            var wave = GC.AllocateUninitializedArray<byte>(made.Length, pinned: true);
            made.CopyTo(wave, 0);
            lock (_lock)
            {
                PlaySoundW(Marshal.UnsafeAddrOfPinnedArrayElement(wave, 0), IntPtr.Zero, Memory | Async | NoDefault);
                _playing = wave;
            }
        });

        public void Stop()
        {
            lock (_lock) PlaySoundW(IntPtr.Zero, IntPtr.Zero, 0);
        }
    }
}
