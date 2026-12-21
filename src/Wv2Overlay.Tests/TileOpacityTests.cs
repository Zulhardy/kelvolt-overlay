using System;
using System.IO;
using System.Windows;
using Wv2Overlay.Settings;
using Wv2Overlay.Ui;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class TileOpacityTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "wv2ov-to-" + Guid.NewGuid().ToString("N"));
        private string FilePath => Path.Combine(_dir, "settings.json");
        private static readonly System.Collections.Generic.IReadOnlyList<Rect> OneScreen = new[] { new Rect(0, 0, 1920, 1080) };
        public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

        [Fact]
        public void Default_is_fully_opaque_boxes() => Assert.Equal(1.0, OverlaySettings.Default.TileOpacity);

        [Fact]
        public void Round_trips()
        {
            var store = new SettingsStore(FilePath);
            store.Save(OverlaySettings.Default with { TileOpacity = 0.5 });
            Assert.Equal(0.5, store.Load(OneScreen).TileOpacity);
        }

        [Fact]
        public void Old_file_without_the_setting_gets_fully_opaque()
        {
            Directory.CreateDirectory(_dir);
            File.WriteAllText(FilePath, "{\"Left\":300,\"Top\":120,\"Width\":640,\"Height\":200,\"Opacity\":0.5,\"Locked\":false,\"Decimals\":2,\"ShowGpuName\":true}");
            Assert.Equal(1.0, new SettingsStore(FilePath).Load(OneScreen).TileOpacity);
        }

        [Theory]
        [InlineData("7", 1.0)]
        [InlineData("-3", 0.25)]
        [InlineData("0", 0.25)]
        [InlineData("0.25", 0.25)]
        public void Out_of_range_values_are_clamped(string json, double expected)
        {
            Directory.CreateDirectory(_dir);
            File.WriteAllText(FilePath, "{\"Left\":300,\"Top\":120,\"Width\":640,\"Height\":200,\"Opacity\":0.5,\"Locked\":false,\"Decimals\":2,\"ShowGpuName\":true,\"TileOpacity\":" + json + "}");
            Assert.Equal(expected, new SettingsStore(FilePath).Load(OneScreen).TileOpacity);
        }

        [Fact]
        public void Window_applies_the_box_opacity_to_the_shared_tile_brush()
        {
            Exception? error = null;
            var t = new System.Threading.Thread(() =>
            {
                try
                {
                    var window = new MainWindow(new OverlayViewModel()) { Left = 0, Top = 0, Width = 520, Height = 150 };
                    window.Show();
                    window.SetTileOpacity(0.4);
                    Assert.Equal(0.4, window.TileOpacity, 6);
                    window.SetTileOpacity(5);                 // clamped
                    Assert.Equal(1.0, window.TileOpacity, 6);
                    window.SetTileOpacity(0);                 // never fully invisible
                    Assert.Equal(0.25, window.TileOpacity, 6);
                    window.Close();
                }
                catch (Exception ex) { error = ex; }
            });
            t.SetApartmentState(System.Threading.ApartmentState.STA);
            t.Start();
            Assert.True(t.Join(TimeSpan.FromSeconds(30)));
            if (error != null) throw new Xunit.Sdk.XunitException(error.ToString());
        }
    }
}
