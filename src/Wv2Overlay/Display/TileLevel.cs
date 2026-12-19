namespace Wv2Overlay.Display
{
    public enum TileLevel { Blue, Yellow, Red }

    public static class TileClassifier
    {
        public const double YellowAbove = 9.5;
        public const double RedAbove = 10.0;

        /// <summary>Blue normally; Yellow strictly above 9.5 A; Red strictly above 10 A. NaN is Blue.</summary>
        public static TileLevel Classify(double amps)
        {
            if (amps > RedAbove) return TileLevel.Red;
            if (amps > YellowAbove) return TileLevel.Yellow;
            return TileLevel.Blue;
        }
    }
}
