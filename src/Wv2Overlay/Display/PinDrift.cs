using System;
using System.Collections.Generic;
using System.Linq;

namespace Wv2Overlay.Display
{
    /// <summary>Spots a connector pin carrying clearly more current than the rest, which is the early sign of a bad contact.</summary>
    public static class PinDrift
    {
        /// <summary>How far above the average of the other pins the highest pin must be before it is named.</summary>
        public const double MarginA = 1.5;

        /// <summary>The highest pin when it is at least <see cref="MarginA"/> above the average of the others and at least three pins have a reading; otherwise null. Missing readings (NaN) are ignored.</summary>
        public static (int Index, double Amps)? Of(IReadOnlyList<double> amps)
        {
            int top = -1, count = 0;
            double sum = 0;
            for (int i = 0; i < amps.Count; i++)
            {
                if (double.IsNaN(amps[i])) continue;
                count++;
                sum += amps[i];
                if (top < 0 || amps[i] > amps[top]) top = i;
            }
            if (count < 3) return null;
            double othersAverage = (sum - amps[top]) / (count - 1);
            return amps[top] - othersAverage >= MarginA - 1e-9 ? (top, amps[top]) : null;
        }
    }
}
