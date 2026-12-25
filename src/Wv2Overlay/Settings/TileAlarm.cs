using System;

namespace Wv2Overlay.Settings
{
    /// <summary>What one reading has of its own; null follows the Alerts page.</summary>
    public sealed record TileAlarm(bool? On = null, int? Wait = null, int? Pulse = null, int? Rest = null);

    public enum AlarmPart { None, Wait, Pulse, Rest }

    /// <summary>The times of a tile's alarm, in seconds: how long its reading must be past the limit first, how long the tile pulses, and how long it rests before it pulses again.</summary>
    public sealed record AlarmTimes(int Wait = AlarmTimes.DefaultWait, int Pulse = AlarmTimes.DefaultPulse, int Rest = AlarmTimes.DefaultRest)
    {
        public const int DefaultWait = 3, DefaultPulse = 5, DefaultRest = 10, Most = 60;

        /// <summary>A rest as long as this never ends: the tile pulses once.</summary>
        public const int Once = Most + 1;

        public AlarmTimes Clean() => new AlarmTimes(Math.Clamp(Wait, 0, Most), Math.Clamp(Pulse, 1, Most), Math.Clamp(Rest, 0, Once));

        /// <summary>What the tile does this many seconds after its alarm started, and how far into its round of pulse and rest it is.</summary>
        public (AlarmPart Part, double Into) At(double seconds)
        {
            double into = Rest == Once ? seconds : seconds % (Pulse + Rest);
            return (into < Pulse ? AlarmPart.Pulse : AlarmPart.Rest, into);
        }
    }
}
