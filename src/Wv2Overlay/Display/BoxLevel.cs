namespace Wv2Overlay.Display
{
    public enum BoxLevel { Normal, Warning, Critical }

    public static class TileClassifier
    {
        public const double YellowAbove = 9.5;
        public const double RedAbove = 10.0;

        /// <summary>Blue normally; Yellow strictly above 9.5 A; Red strictly above 10 A. NaN is Blue.</summary>
        public static BoxLevel Classify(double amps)
        {
            if (amps > RedAbove) return BoxLevel.Critical;
            if (amps > YellowAbove) return BoxLevel.Warning;
            return BoxLevel.Normal;
        }

        /// <summary>How full the gauge is, 0..1: amps / 10 A. Above 10 A is full (and red). NaN or negative is empty.</summary>
        public static double Fraction(double amps)
        {
            if (double.IsNaN(amps) || amps <= 0) return 0;
            return amps >= RedAbove ? 1 : amps / RedAbove;
        }
    }
}
