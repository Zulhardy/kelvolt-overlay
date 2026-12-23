using System;
using System.Collections.Generic;

namespace Wv2Overlay.Ui
{
    /// <summary>What a box's meters show while they move from one reading to the next.</summary>
    public sealed class MeterGlide
    {
        private readonly double[] _from, _to;

        public MeterGlide(int count)
        {
            _from = new double[count];
            _to = new double[count];
            Array.Fill(_from, double.NaN);
            Array.Fill(_to, double.NaN);
        }

        /// <summary>Heads for new readings from the ones it was heading for; false, and nothing to animate, when they are the same.</summary>
        public bool Aim(IReadOnlyList<double> targets)
        {
            bool changed = false;
            for (int i = 0; i < _to.Length; i++) changed |= !_to[i].Equals(targets[i]);   // Equals counts NaN as equal to NaN
            if (!changed) return false;
            for (int i = 0; i < _to.Length; i++) { _from[i] = _to[i]; _to[i] = targets[i]; }
            return true;
        }

        /// <summary>The value to draw at <paramref name="step"/> (0 to 1) of the way; a missing reading is shown or left at once, never glided through.</summary>
        public double At(int i, double step) =>
            double.IsNaN(_from[i]) || double.IsNaN(_to[i]) ? _to[i] : _from[i] + (_to[i] - _from[i]) * step;
    }
}
