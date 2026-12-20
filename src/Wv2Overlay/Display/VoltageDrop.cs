using System;
using System.Collections.Generic;
using System.Globalization;

namespace Wv2Overlay.Display
{
    /// <summary>Voltage sag of the weakest connector pin below the 12 V reference.</summary>
    public static class VoltageDrop
    {
        public const double ReferenceV = 12.0;
        public const double YellowAbove = 0.30;
        public const double RedAbove = 0.60;

        /// <summary>
        /// Drop (V, never negative) of the lowest valid pin voltage and its 1-based pin number. Pins that are NaN or not
        /// above zero are ignored; with none valid the result is (NaN, 0).
        /// </summary>
        public static (double DropV, int WorstPin) Compute(IReadOnlyList<double> pinVolts)
        {
            double lowest = double.NaN;
            int pin = 0;
            for (int i = 0; i < pinVolts.Count; i++)
            {
                double v = pinVolts[i];
                if (double.IsNaN(v) || v <= 0) continue;
                if (pin == 0 || v < lowest) { lowest = v; pin = i + 1; }
            }
            if (pin == 0) return (double.NaN, 0);
            // The device reports whole millivolts; rounding stops 12.0 - 11.7 from becoming 0.30000000000000071 (> 0.30 = yellow).
            return (Math.Max(0, Math.Round(ReferenceV - lowest, 3)), pin);
        }

        public static TileLevel Classify(double dropV)
        {
            if (dropV > RedAbove) return TileLevel.Red;
            if (dropV > YellowAbove) return TileLevel.Yellow;
            return TileLevel.Blue;
        }

        public static double Fraction(double dropV)
        {
            if (double.IsNaN(dropV) || dropV <= 0) return 0;
            return Math.Min(1, dropV / RedAbove);
        }

        public static string Format(double dropV)
        {
            if (double.IsNaN(dropV)) return "—";
            string s = dropV.ToString("0.00", CultureInfo.InvariantCulture);
            return s == "0.00" ? "0.00 V" : "\u2212" + s + " V";
        }
    }
}
