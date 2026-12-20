namespace Wv2Overlay.Settings
{
    /// <summary>Basic = header + pins; Power adds the total tiles; All adds temperatures and fault statuses; Custom is user-arranged.</summary>
    public enum OverlayLayout { Basic = 0, Power = 1, All = 2, Custom = 3 }

    public sealed record OverlaySettings(
        double Left,
        double Top,
        double Width,
        double Height,
        double Opacity,
        bool Locked,
        int Decimals,
        bool ShowGpuName,
        OverlayLayout Layout = OverlayLayout.Basic,
        CustomLayoutSettings? Custom = null)
    {
        public const double MinWidth = 180;
        public const double MinHeight = 60;
        public const double MinOpacity = 0.2;

        public static OverlaySettings Default { get; } =
            new OverlaySettings(200, 180, 520, 150, 0.72, false, 1, true);
    }
}
