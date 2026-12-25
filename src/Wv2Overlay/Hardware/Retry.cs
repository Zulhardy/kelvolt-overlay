namespace Wv2Overlay.Hardware
{
    /// <summary>
    /// When to ask a source again that failed: every tenth poll. One that has worked is asked for as long as the app runs; one that never
    /// has gets a few tries, for a Windows that is still starting, and is then taken not to exist on this PC.
    /// </summary>
    public sealed class Retry
    {
        public const int Polls = 10, FirstTries = 6;

        private bool _worked;
        private int _wait, _failures;

        /// <summary>Counts one poll; true when the source is to be asked in it.</summary>
        public bool Due() => (_worked || _failures < FirstTries) && (_wait == 0 || --_wait == 0);

        public void Worked()
        {
            _worked = true;
            _wait = 0;
        }

        public void Failed()
        {
            _failures++;
            _wait = Polls;
        }
    }
}
