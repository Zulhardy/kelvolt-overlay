using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using Wv2Overlay.Settings;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class SettingsStoreTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "wv2ov-tests-" + Guid.NewGuid().ToString("N"));
        private string FilePath => Path.Combine(_dir, "settings.json");
        private static readonly IReadOnlyList<Rect> OneScreen = new[] { new Rect(0, 0, 1920, 1080) };

        public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

        [Fact]
        public void Round_trips()
        {
            var store = new SettingsStore(FilePath);
            var s = new OverlaySettings(300, 120, 640, 200, 0.5, true, 2, false);
            store.Save(s);
            Assert.Equal(s, store.Load(OneScreen));
        }

        [Fact]
        public void Missing_file_gives_default()
        {
            Assert.Equal(OverlaySettings.Default, new SettingsStore(FilePath).Load(OneScreen));
        }

        [Theory]
        [InlineData("{not json")]
        [InlineData("")]
        [InlineData("null")]
        public void Corrupt_file_gives_default(string content)
        {
            Directory.CreateDirectory(_dir);
            File.WriteAllText(FilePath, content);
            Assert.Equal(OverlaySettings.Default, new SettingsStore(FilePath).Load(OneScreen));
        }

        [Fact]
        public void Position_on_removed_monitor_resets_position_but_keeps_size()
        {
            var store = new SettingsStore(FilePath);
            store.Save(OverlaySettings.Default with { Left = 4000, Top = 300, Width = 700, Height = 210 });
            var loaded = store.Load(OneScreen);
            Assert.Equal(OverlaySettings.Default.Left, loaded.Left);
            Assert.Equal(OverlaySettings.Default.Top, loaded.Top);
            Assert.Equal(700, loaded.Width);
            Assert.Equal(210, loaded.Height);
        }

        [Fact]
        public void Position_on_second_monitor_is_kept_when_that_monitor_exists()
        {
            var screens = new[] { new Rect(0, 0, 1920, 1080), new Rect(1920, 0, 1920, 1080) };
            var store = new SettingsStore(FilePath);
            store.Save(OverlaySettings.Default with { Left = 2500, Top = 100 });
            var loaded = store.Load(screens);
            Assert.Equal(2500, loaded.Left);
            Assert.Equal(100, loaded.Top);
        }

        [Fact]
        public void Values_are_clamped()
        {
            var store = new SettingsStore(FilePath);
            store.Save(OverlaySettings.Default with { Opacity = 5.0, Decimals = 9, Width = 10, Height = 10 });
            var a = store.Load(OneScreen);
            Assert.Equal(1.0, a.Opacity);
            Assert.Equal(3, a.Decimals);
            Assert.Equal(180, a.Width);
            Assert.Equal(60, a.Height);

            store.Save(OverlaySettings.Default with { Opacity = 0.0, Decimals = 0 });
            var b = store.Load(OneScreen);
            Assert.Equal(0.2, b.Opacity);
            Assert.Equal(1, b.Decimals);
        }

        // Antivirus and indexers hold a just-written file open for a few milliseconds; replacing it is then denied.
        [Fact]
        public void Save_retries_while_another_program_holds_the_file()
        {
            new SettingsStore(FilePath).Save(OverlaySettings.Default);
            using var holder = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var store = new SettingsStore(FilePath, _ => holder.Dispose());

            store.Save(OverlaySettings.Default with { Decimals = 3 });

            Assert.Equal(3, store.Load(OneScreen).Decimals);
            Assert.Single(Directory.GetFiles(_dir));
        }

        [Fact]
        public void Save_gives_up_on_a_file_that_stays_held_and_keeps_the_old_settings()
        {
            new SettingsStore(FilePath).Save(OverlaySettings.Default with { Decimals = 2 });
            int waited = 0;
            var store = new SettingsStore(FilePath, ms => waited += ms);
            using (new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                Assert.Throws<UnauthorizedAccessException>(() => store.Save(OverlaySettings.Default with { Decimals = 3 }));

            Assert.InRange(waited, 100, 1000);   // long enough for a scan, short enough for the UI thread
            Assert.Equal(2, store.Load(OneScreen).Decimals);
        }

        [Fact]
        public void Save_creates_directory_and_leaves_no_temp_file()
        {
            new SettingsStore(FilePath).Save(OverlaySettings.Default);
            Assert.True(File.Exists(FilePath));
            Assert.Single(Directory.GetFiles(_dir));
        }

        [Fact]
        public void Layout_round_trips_and_old_files_without_it_load_as_Basic()
        {
            var store = new SettingsStore(FilePath);
            store.Save(OverlaySettings.Default with { Layout = OverlayLayout.All });
            Assert.Equal(OverlayLayout.All, store.Load(OneScreen).Layout);

            File.WriteAllText(FilePath, "{\"Left\":200,\"Top\":180,\"Width\":520,\"Height\":150,\"Opacity\":0.72,\"Locked\":false,\"Decimals\":1,\"ShowGpuName\":true}");
            Assert.Equal(OverlayLayout.Basic, store.Load(OneScreen).Layout);

            File.WriteAllText(FilePath, "{\"Left\":200,\"Top\":180,\"Width\":520,\"Height\":150,\"Opacity\":0.72,\"Locked\":false,\"Decimals\":1,\"ShowGpuName\":true,\"Layout\":9}");
            Assert.Equal(OverlayLayout.Basic, store.Load(OneScreen).Layout);
        }
    }
}
