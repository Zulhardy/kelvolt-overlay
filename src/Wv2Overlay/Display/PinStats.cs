using System.Collections.Generic;

namespace Wv2Overlay.Display
{
    /// <summary>Highest pin, lowest pin and the gap between them. Indices are 0-based and -1 when no pin has a value.</summary>
    public readonly record struct PinStats(int MaxIndex, double MaxA, int MinIndex, double MinA)
    {
        public double ImbalanceA => MaxIndex < 0 ? double.NaN : MaxA - MinA;

        /// <summary>NaN pins are ignored; ties pick the lowest pin number.</summary>
        public static PinStats Of(IReadOnlyList<double> amps)
        {
            int max = -1, min = -1;
            for (int i = 0; i < amps.Count; i++)
            {
                if (double.IsNaN(amps[i])) continue;
                if (max < 0 || amps[i] > amps[max]) max = i;
                if (min < 0 || amps[i] < amps[min]) min = i;
            }
            return max < 0 ? new PinStats(-1, double.NaN, -1, double.NaN) : new PinStats(max, amps[max], min, amps[min]);
        }
    }
}
