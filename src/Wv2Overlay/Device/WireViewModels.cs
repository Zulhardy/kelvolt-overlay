namespace Wv2Overlay.Device
{
    /// <summary>The WireViews that can be read over USB, by the product number they answer with. The first WireView and WireView Pro have no such port.</summary>
    public static class WireViewModels
    {
        public const byte ProII = 0x05, ProIINoctua = 0x06, II = 0x07, IIPhanteks = 0x08;

        /// <summary>Null for a device this app does not know.</summary>
        public static string? NameOf(byte product) => product switch
        {
            ProII => "WireView Pro II",
            ProIINoctua => "WireView Pro II Noctua Edition",
            II => "WireView II",
            IIPhanteks => "WireView II Phanteks Edition",
            _ => null,
        };

        /// <summary>The WireView II family sends other replies than the Pro II, and has no probes.</summary>
        public static bool IsII(byte product) => product is II or IIPhanteks;

        /// <summary>The Noctua Edition measures the speed of its fan and tells it when asked, from firmware 6 on. The Pro II has no tachometer.</summary>
        public static bool TellsFanSpeed(byte product, byte firmware) => product == ProIINoctua && firmware >= 6;
    }
}
