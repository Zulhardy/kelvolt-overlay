namespace Wv2Overlay.Settings
{
    public sealed record OverlaySettings(
        double Left,
        double Top,
        double Width,
        double Height,
        double Opacity,
        bool Locked,
        int Decimals,
        bool ShowGpuName)
    {
        public const double MinWidth = 180;
        public const double MinHeight = 60;
        public const double MinOpacity = 0.2;

        public static OverlaySettings Default { get; } =
            new OverlaySettings(200, 180, 520, 150, 0.72, false, 1, true);
    }
}
