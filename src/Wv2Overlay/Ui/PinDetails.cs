using System;
using Wv2Overlay.Hardware;

namespace Wv2Overlay.Ui
{
    /// <summary>What somebody whose pin sensor does not work can send: the card, the driver and what they answered. Nothing about the user or the PC's name.</summary>
    public static class PinDetails
    {
        public static string Text(OverlayViewModel overlay, string driverVersion, string sensorAnswer) => string.Join("\r\n",
            "KelVolt: " + AboutInfo.Version,
            "Graphics card: " + (overlay.Card is { } card ? $"{card.Name} ({card.Subsystem:X8})" : overlay.GpuName ?? "unknown"),
            "NVIDIA driver: " + (driverVersion.Length > 0 ? driverVersion : "not installed"),
            "Pin sensor on the card: " + (overlay.PinCard == null ? "none that KelVolt knows, so not asked" : sensorAnswer),
            "WireView: " + (overlay.WireViewModel ?? overlay.WireViewProblem),
            "Pins come from: " + overlay.PinsFrom switch { PinsFrom.WireView => "the WireView", PinsFrom.Card => "the graphics card", _ => "nowhere" });

        public static string Text(OverlayViewModel overlay) => Text(overlay, DriverGuard.VersionOf(NvapiPinSource.Dll), NvapiPinSource.LastAnswer);

        /// <summary>A new issue with the details filled in. It is only sent when the user sends it there.</summary>
        public static string ReportPage(string details) => AboutInfo.IssuesPage + "/new?title=" + Uri.EscapeDataString("Pin sensor: ")
            + "&body=" + Uri.EscapeDataString("What works, or what goes wrong?\r\n\r\n\r\nDetails from KelVolt:\r\n```\r\n" + details + "\r\n```\r\n");
    }
}
