using System;
using System.Linq;
using System.Windows;
using Wv2Overlay.Device;
using Wv2Overlay.Display;
using Wv2Overlay.Hardware;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>A stand-in overlay where one reading has just reached its warning number, so Settings can draw its alert without touching the real one.</summary>
    public static class AlertSample
    {
        private const int Steps = 12;

        /// <summary>Everything a sample is made from; while it stays the same, so does the picture.</summary>
        public static string Key(OverlayViewModel overlay, string id) => string.Join("|", id, overlay.StyleOf(id), overlay.Custom.NameOf(id), overlay.Decimals, overlay.Look,
            overlay.GraphGrid, overlay.FlowingGraphs, overlay.GpuRamGB, overlay.GpuName, overlay.CpuName, overlay.RamKind);

        /// <param name="calm">Stops short of the warning number, to show a design as it looks most of the time.</param>
        public static OverlayViewModel Of(OverlayViewModel overlay, string id, bool calm = false)
        {
            var layout = ComponentCatalog.Blank with { External1Name = overlay.Custom.External1Name, External2Name = overlay.Custom.External2Name, Names = overlay.Custom.Names };
            var vm = new OverlayViewModel(new[] { new NamedCustomLayout("Sample", layout) }, 0, overlay.StyleOverrides, overlay.GpuRamGB)
            {
                Decimals = overlay.Decimals, Look = overlay.Look, GraphGrid = overlay.GraphGrid, FlowingGraphs = overlay.FlowingGraphs,
                GpuName = overlay.GpuName, CpuName = overlay.CpuName, RamKind = overlay.RamKind, Alerts = new AlertSettings(true, Watched: new[] { id }),
            };
            var style = overlay.StyleOf(id);
            bool speed = id == "wvFan" && overlay.UnitOf(id) == "RPM";
            if (speed) vm.Apply(LinkState.Connected, Frame(id, 0, speed));      // so the sample takes the limit in RPM
            vm.SetStyle(id, style with { Warning = style.Warning with { On = true } });      // the picture shows an alert, also of a level that is off
            int fans = Math.Max(1, overlay.FanTrends.Count);
            double at = 0, end = style.Warning.Limit, from = end * (style.HigherIsWorse ? 0.85 : 1.05);
            vm.Now = () => TimeSpan.FromSeconds(at);
            for (int i = 1; i <= Steps; i++)
            {
                at = i * 5;
                double value = from + (end - from) * i / Steps * (calm ? 0.7 : 1);
                Show(vm, id, fans, i < Steps || calm ? value : end + (style.HigherIsWorse ? 1 : -1) * 1e-6);      // a level starts just past its number
            }
            return vm;
        }

        private static void Show(OverlayViewModel vm, string id, int fans, double v)
        {
            bool speed = id == "wvFan" && vm.UnitOf(id) == "RPM";
            double card = vm.GpuRamGB > 0 ? vm.GpuRamGB : 32, memory = SystemMemory.TotalGB > 0 ? SystemMemory.TotalGB : 32;
            var gpu = GpuSensorReading.Unavailable;
            switch (ComponentCatalog.Find(id)!.Group)
            {
                case ComponentGroup.WvpPower or ComponentGroup.WvpTemps:
                    vm.Apply(LinkState.Connected, Frame(id, v, speed));
                    break;
                case ComponentGroup.Performance:
                    vm.ApplyFps(id switch
                    {
                        "fps" => gpu with { Fps = v }, "frameTime" => gpu with { FrameTimeMs = v }, "fpsLow1" => gpu with { FpsLow1 = v }, _ => gpu with { FpsLow01 = v },
                    });
                    break;
                default:
                    vm.ApplyGpu(id switch
                    {
                        "gpuCore" => gpu with { CoreC = v }, "gpuHotSpot" => gpu with { HotSpotC = v }, "gpuMemory" => gpu with { MemoryC = v },
                        "gpuCoreClock" => gpu with { CoreMHz = v }, "gpuMemoryClock" => gpu with { MemoryMHz = v }, "gpuLoad" => gpu with { GpuLoadPct = v },
                        "vramUsed" => gpu with { VramUsedMiB = v * 1024, VramTotalMiB = card * 1024 }, "gpuPower" => gpu with { GpuPowerW = v },
                        "gpuFan" => gpu with { FanRpms = Enumerable.Repeat(v, fans).ToArray() },
                        "cpuLoad" => gpu with { CpuLoadPct = v }, "cpuClock" => gpu with { CpuMHz = v },
                        "cpuTemp" => gpu with { CpuTempC = v },
                        "ramUsed" => gpu with { RamUsedMiB = v * 1024, RamTotalMiB = memory * 1024 }, _ => gpu with { RamSpeedMTs = v },
                    });
                    break;
            }
        }

        private static readonly double[] PinShare = { 0.94, 0.97, 1, 0.92, 0.9, 0.95 };

        private static SensorFrame Frame(string id, double v, bool speed)
        {
            double top = id is "pins" or "pinMax" ? v : 8;
            var pins = id == "pinImbalance" ? new[] { v, v / 2, v / 2, v / 2, v / 2, 0 } : PinShare.Select(k => k * top).ToArray();
            var temps = new[] { "onboardIn", "onboardOut", "external1", "external2" }.Select(t => t == id ? v : 40.0).ToArray();
            return new SensorFrame(pins, Enumerable.Repeat(12.0, SensorParser.PinCount).ToArray(), id == "totalCurrent" ? v : 40, id == "avgVoltage" ? v : 12,
                id == "totalPower" ? v : 480, temps, FaultStatus: (ushort)(id == "checks" ? 2 : 0), FanPct: id == "wvFan" && !speed ? v : 40, FanRpm: speed ? v : double.NaN);
        }

        /// <summary>An alert's box as the alert window draws it, at 100% or another size.</summary>
        public static FrameworkElement Draw(CustomItemViewModel box, OverlayViewModel readings, double scale = 1)
        {
            FrameworkElement art = box.IsBar ? new AlertBarArt { Box = box, Overlay = readings }
                : box.IsText ? new TextLineArt { Box = box, Overlay = readings }
                : new BoxArt { Box = box, Design = box.Design, Swapped = box.Swapped, Overlay = readings };
            Resize(art, box, scale);
            art.IsHitTestVisible = false;
            return art;
        }

        public static void Resize(FrameworkElement art, CustomItemViewModel box, double scale)
        {
            if (art is BoxArt tile) (tile.Scale, tile.Margin) = (scale, new Thickness(3 * scale, 4 * scale, 3 * scale, 4 * scale));      // as in AlertStripWindow.xaml
            art.Width = box.Box.Width * scale - art.Margin.Left - art.Margin.Right;
            art.Height = box.Box.Height * scale - art.Margin.Top - art.Margin.Bottom;
        }
    }
}
