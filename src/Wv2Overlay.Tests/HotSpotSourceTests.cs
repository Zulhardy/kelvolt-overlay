using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using Wv2Overlay.Hardware;
using Wv2Overlay.Settings;
using Wv2Overlay.Ui;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class HotSpotSourceTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "wv2ov-hs-" + Guid.NewGuid().ToString("N"));
        private string FilePath => Path.Combine(_dir, "settings.json");
        private static readonly System.Collections.Generic.IReadOnlyList<Rect> OneScreen = new[] { new Rect(0, 0, 1920, 1080) };
        public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

        // ---- HWiNFO -------------------------------------------------------------------------------------

        private const int SensorSize = 264, EntrySize = 316;

        private static byte[] HwInfo(string[] sensors, (uint type, int sensor, string name, double value)[] entries, uint magic = 0x53695748, int entrySize = EntrySize)
        {
            int sensorAt = 44, entryAt = sensorAt + sensors.Length * SensorSize;
            var b = new byte[entryAt + entries.Length * entrySize];
            void U32(int at, uint v) => BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(at), v);
            void Str(int at, string s) => Encoding.Latin1.GetBytes(s).CopyTo(b, at);
            U32(0, magic); U32(4, 1); U32(8, 1);
            U32(20, (uint)sensorAt); U32(24, SensorSize); U32(28, (uint)sensors.Length);
            U32(32, (uint)entryAt); U32(36, (uint)entrySize); U32(40, (uint)entries.Length);
            for (int i = 0; i < sensors.Length; i++) Str(sensorAt + i * SensorSize + 8, sensors[i]);
            for (int i = 0; i < entries.Length; i++)
            {
                int o = entryAt + i * entrySize;
                U32(o, entries[i].type); U32(o + 4, (uint)entries[i].sensor);
                Str(o + 12, entries[i].name);
                BinaryPrimitives.WriteInt64LittleEndian(b.AsSpan(o + 284), BitConverter.DoubleToInt64Bits(entries[i].value));
            }
            return b;
        }

        private const uint Temperature = 1, Fan = 3;

        [Fact]
        public void HwInfo_reads_the_hot_spot_and_prefers_the_NVIDIA_card()
        {
            var block = HwInfo(new[] { "GPU [#0]: AMD Radeon Graphics", "GPU [#1]: NVIDIA GeForce RTX 5090" }, new[]
            {
                (Temperature, 0, "GPU Hot Spot Temperature", 41.0),
                (Temperature, 1, "GPU Memory Junction Temperature", 70.0),
                (Temperature, 1, "GPU Hot Spot Temperature", 63.5),
            });
            Assert.True(HwInfoParser.TryGetHotSpot(block, out double v));
            Assert.Equal(63.5, v);
        }

        [Fact]
        public void HwInfo_ignores_non_temperatures_and_accepts_bigger_records()
        {
            var block = HwInfo(new[] { "GPU: NVIDIA" }, new[] { (Fan, 0, "GPU Hot Spot Temperature", 1000.0), (Temperature, 0, "GPU Hot Spot Temperature", 55.0) }, entrySize: 460);
            Assert.True(HwInfoParser.TryGetHotSpot(block, out double v));
            Assert.Equal(55.0, v);
        }

        [Fact]
        public void HwInfo_rejects_bad_magic_truncated_blocks_and_nonsense()
        {
            var ok = new[] { (Temperature, 0, "GPU Hot Spot Temperature", 60.0) };
            Assert.False(HwInfoParser.TryGetHotSpot(HwInfo(new[] { "g" }, ok, magic: 0x1234), out _));
            var good = HwInfo(new[] { "g" }, ok);
            Assert.False(HwInfoParser.TryGetHotSpot(good.AsSpan(0, 40), out _));
            Assert.False(HwInfoParser.TryGetHotSpot(good.AsSpan(0, good.Length - 8), out _));
            var huge = (byte[])good.Clone();
            BinaryPrimitives.WriteUInt32LittleEndian(huge.AsSpan(40), uint.MaxValue);   // absurd entry count
            BinaryPrimitives.WriteUInt32LittleEndian(huge.AsSpan(32), uint.MaxValue);   // absurd offset
            Assert.False(HwInfoParser.TryGetHotSpot(huge, out _));
            Assert.False(HwInfoParser.TryGetHotSpot(HwInfo(new[] { "g" }, new[] { (Temperature, 0, "GPU Hot Spot Temperature", double.NaN) }), out _));
        }

        [Fact]
        public void HwInfo_source_reads_a_feed_that_reserves_far_more_memory_than_it_uses()
        {
            // The real HWiNFO64 maps about 47 MB for under 400 KB of data.
            var name = "wv2-test-" + Guid.NewGuid().ToString("N");
            var block = HwInfo(new[] { "GPU: NVIDIA" }, new[] { (Temperature, 0, "GPU Hot Spot Temperature", 57.3) });
            using var map = System.IO.MemoryMappedFiles.MemoryMappedFile.CreateNew(name, 48L * 1024 * 1024);
            using (var view = map.CreateViewAccessor()) view.WriteArray(0, block, 0, block.Length);
            Assert.Equal(57.3, new HwInfoHotSpotSource(name).Read().HotSpotC);
        }

        [Fact]
        public void HwInfo_source_shows_nothing_for_a_missing_or_foreign_block()
        {
            Assert.True(double.IsNaN(new HwInfoHotSpotSource("wv2-test-none").Read().HotSpotC));
            var name = "wv2-test-" + Guid.NewGuid().ToString("N");
            using var map = System.IO.MemoryMappedFiles.MemoryMappedFile.CreateNew(name, 4096);
            Assert.True(double.IsNaN(new HwInfoHotSpotSource(name).Read().HotSpotC));
        }

        // ---- AIDA64 -------------------------------------------------------------------------------------

        [Fact]
        public void Aida64_reads_the_first_gpu_that_has_a_hot_spot()
        {
            Assert.True(Aida64Parser.TryGetHotSpot("<temp><id>TGPU1DIO</id><label>GPU Diode</label><value>50</value></temp><temp><id>TGPU1HOT</id><label>GPU Hotspot</label><value>64</value></temp>", out double v));
            Assert.Equal(64, v);
            Assert.True(Aida64Parser.TryGetHotSpot("<temp><id>TGPU2HOT</id><label>GPU2 Hotspot</label><value>58.5</value></temp>", out v));
            Assert.Equal(58.5, v);
        }

        [Theory]
        [InlineData("")]
        [InlineData("<temp><id>TGPU1DIO</id><value>50</value></temp>")]
        [InlineData("<temp><id>TGPU1HOT</id><value>n/a</value></temp>")]
        [InlineData("<temp><id>TGPU1HOT</id></temp><temp><id>TX</id><value>50</value></temp>")]
        [InlineData("<temp><id>TGPU1HOT</id><value>999</value></temp>")]
        public void Aida64_returns_nothing_for_missing_or_bad_values(string xml)
            => Assert.False(Aida64Parser.TryGetHotSpot(xml, out _));

        // ---- LibreHardwareMonitor -----------------------------------------------------------------------

        private static string Node(string text, string sensorId, string type, string extra)
            => "{\"Text\":\"" + text + "\",\"SensorId\":\"" + sensorId + "\",\"Type\":\"" + type + "\"," + extra + ",\"Children\":[]}";

        private static string Tree(params string[] nodes) => "{\"Text\":\"Sensor\",\"Children\":[{\"Text\":\"PC\",\"Children\":[" + string.Join(",", nodes) + "]}]}";

        [Fact]
        public void Lhm_finds_the_hot_spot_anywhere_in_the_tree_and_prefers_NVIDIA()
        {
            var json = Tree(Node("GPU Hot Spot", "/gpu-amd/0/temperature/2", "Temperature", "\"RawValue\":40"),
                            Node("GPU Core", "/gpu-nvidia/0/temperature/0", "Temperature", "\"RawValue\":50"),
                            Node("GPU Hot Spot", "/gpu-nvidia/0/temperature/2", "Temperature", "\"RawValue\":62.4"));
            Assert.True(LhmParser.TryGetHotSpot(json, out double v));
            Assert.Equal(62.4, v);
        }

        [Theory]
        [InlineData("\"RawValue\":\"61.5\"", 61.5)]
        [InlineData("\"Value\":\"59.0 °C\"", 59.0)]
        [InlineData("\"Value\":\"59,5 °C\"", 59.5)]
        public void Lhm_accepts_the_value_as_text(string extra, double expected)
        {
            Assert.True(LhmParser.TryGetHotSpot(Tree(Node("GPU Hot Spot", "/gpu-nvidia/0/temperature/2", "Temperature", extra)), out double v));
            Assert.Equal(expected, v);
        }

        [Theory]
        [InlineData("")]
        [InlineData("<html>")]
        [InlineData("[]")]
        [InlineData("{\"Children\":5}")]
        [InlineData("{\"Children\":[{\"Text\":\"GPU Hot Spot\",\"SensorId\":\"/gpu-nvidia/0/temperature/2\",\"Type\":\"Temperature\",\"RawValue\":\"NaN\"}]}")]
        public void Lhm_returns_nothing_for_junk(string json) => Assert.False(LhmParser.TryGetHotSpot(json, out _));

        // ---- choosing -----------------------------------------------------------------------------------

        private sealed class Fixed : IGpuSensorSource
        {
            private readonly double _v; public int Reads;
            public Fixed(double v) => _v = v;
            public GpuSensorReading Read() { Reads++; return new GpuSensorReading(double.NaN, _v, double.NaN); }
        }

        [Fact]
        public void Only_the_selected_source_is_read()
        {
            var a = new Fixed(1); var b = new Fixed(2);
            var s = new SelectableHotSpotSource(new System.Collections.Generic.Dictionary<HotSpotProvider, IGpuSensorSource> { [HotSpotProvider.GpuZ] = a, [HotSpotProvider.HwInfo] = b }, HotSpotProvider.GpuZ);
            Assert.Equal(1, s.Read().HotSpotC);
            s.Selected = HotSpotProvider.HwInfo;
            Assert.Equal(2, s.Read().HotSpotC);
            s.Selected = HotSpotProvider.Aida64;                      // not registered
            Assert.True(double.IsNaN(s.Read().HotSpotC));
            Assert.Equal((1, 1), (a.Reads, b.Reads));
        }

        [Fact]
        public void The_tile_names_the_chosen_tool()
        {
            var vm = new OverlayViewModel();
            var names = Enum.GetValues<HotSpotProvider>().Select(p => { vm.HotSpotProvider = p; return vm.GpuTemps[1].SubText; }).ToArray();
            Assert.Equal(new[] { "via GPU-Z", "via HWiNFO", "via AIDA64", "via LibreHW" }, names);
        }

        [Fact]
        public void The_choice_defaults_to_GpuZ_round_trips_and_survives_nonsense()
        {
            Assert.Equal(HotSpotProvider.GpuZ, OverlaySettings.Default.HotSpot);
            var store = new SettingsStore(FilePath);
            store.Save(OverlaySettings.Default with { HotSpot = HotSpotProvider.Aida64 });
            Assert.Equal(HotSpotProvider.Aida64, store.Load(OneScreen).HotSpot);
            store.Save(OverlaySettings.Default with { HotSpot = (HotSpotProvider)99 });
            Assert.Equal(HotSpotProvider.GpuZ, store.Load(OneScreen).HotSpot);
        }
    }
}
