using System;
using System.IO;
using System.Threading;
using System.Windows.Input;
using Wv2Overlay.Input;
using Wv2Overlay.Settings;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class HotkeyTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "wv2ov-hk-" + Guid.NewGuid().ToString("N"));
        public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

        [Theory]
        [InlineData("Ctrl+Alt+O", HotkeyModifiers.Ctrl | HotkeyModifiers.Alt, Key.O)]
        [InlineData("ctrl + alt + l", HotkeyModifiers.Ctrl | HotkeyModifiers.Alt, Key.L)]
        [InlineData("Win+Shift+F12", HotkeyModifiers.Win | HotkeyModifiers.Shift, Key.F12)]
        [InlineData("Ctrl+5", HotkeyModifiers.Ctrl, Key.D5)]
        [InlineData("Alt+Num3", HotkeyModifiers.Alt, Key.NumPad3)]
        [InlineData("Ctrl+Alt+PageUp", HotkeyModifiers.Ctrl | HotkeyModifiers.Alt, Key.Prior)]
        [InlineData("Ctrl+Space", HotkeyModifiers.Ctrl, Key.Space)]
        public void Parses_valid_gestures(string text, HotkeyModifiers mods, Key key)
        {
            Assert.True(HotkeyGesture.TryParse(text, out var g));
            Assert.Equal(mods, g.Modifiers);
            Assert.Equal(key, g.Key);
            Assert.True(g.IsValid);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("O")]                 // no modifier at all
        [InlineData("Shift+O")]           // Shift alone is not enough
        [InlineData("Ctrl+Alt")]          // no key
        [InlineData("Ctrl+Alt+Banana")]
        [InlineData("Ctrl+Ctrl+Shift+Alt+O+P")]
        [InlineData("Ctrl+Alt+Shift")]    // a modifier as the key
        public void Rejects_invalid_gestures(string text)
        {
            Assert.False(HotkeyGesture.TryParse(text, out var g) && g.IsValid);
        }

        [Fact]
        public void Null_does_not_parse() => Assert.False(HotkeyGesture.TryParse(null, out _));

        [Theory]
        [InlineData("Ctrl+Alt+O")]
        [InlineData("Ctrl+Shift+Win+F5")]
        [InlineData("Alt+7")]
        [InlineData("Ctrl+Alt+PageDown")]
        [InlineData("Ctrl+Alt+Num0")]
        public void Formats_back_to_a_canonical_string(string text)
        {
            Assert.True(HotkeyGesture.TryParse(text, out var g));
            Assert.Equal(text, g.ToString());
            Assert.True(HotkeyGesture.TryParse(g.ToString(), out var again));
            Assert.Equal(g, again);
        }

        [Fact]
        public void Modifiers_print_in_a_fixed_order()
        {
            Assert.True(HotkeyGesture.TryParse("Win+Alt+Shift+Ctrl+A", out var g));
            Assert.Equal("Ctrl+Alt+Shift+Win+A", g.ToString());
        }

        [Fact]
        public void Captures_from_a_key_press()
        {
            Assert.True(HotkeyGesture.TryFromKey(ModifierKeys.Control | ModifierKeys.Alt, Key.O, out var g));
            Assert.Equal("Ctrl+Alt+O", g.ToString());
            Assert.False(HotkeyGesture.TryFromKey(ModifierKeys.Control, Key.LeftCtrl, out _));   // modifier on its own
            Assert.False(HotkeyGesture.TryFromKey(ModifierKeys.Control, Key.None, out _));
            Assert.True(HotkeyGesture.TryFromKey(ModifierKeys.None, Key.O, out var bare));       // captured, but not valid
            Assert.False(bare.IsValid);
        }

        [Fact]
        public void Virtual_key_is_the_windows_code()
        {
            Assert.True(HotkeyGesture.TryParse("Ctrl+Alt+O", out var g));
            Assert.Equal(0x4F, g.VirtualKey);
            Assert.True(HotkeyGesture.TryParse("Ctrl+F5", out var f));
            Assert.Equal(0x74, f.VirtualKey);
        }

        // ---- settings -------------------------------------------------------------------------------------

        [Fact]
        public void Defaults_are_ctrl_alt_o_and_ctrl_alt_l()
        {
            var s = OverlaySettings.Default;
            Assert.Equal("Ctrl+Alt+O", s.EffectiveVisibleHotkey);
            Assert.Equal("Ctrl+Alt+L", s.EffectiveLockHotkey);
        }

        [Fact]
        public void Hotkeys_round_trip_and_empty_means_disabled()
        {
            var store = new SettingsStore(Path.Combine(_dir, "settings.json"));
            store.Save(OverlaySettings.Default with { VisibleHotkey = "Ctrl+Shift+F9", LockHotkey = "" });
            var loaded = store.Load(new[] { new System.Windows.Rect(0, 0, 1920, 1080) });
            Assert.Equal("Ctrl+Shift+F9", loaded.EffectiveVisibleHotkey);
            Assert.Equal("", loaded.EffectiveLockHotkey);
        }

        [Fact]
        public void Garbage_hotkeys_in_the_file_fall_back_to_defaults()
        {
            Directory.CreateDirectory(_dir);
            string path = Path.Combine(_dir, "settings.json");
            File.WriteAllText(path, "{\"Left\":300,\"Top\":120,\"Width\":640,\"Height\":200,\"Opacity\":0.5,\"Locked\":false,\"Decimals\":2,\"ShowGpuName\":true,\"VisibleHotkey\":\"O\",\"LockHotkey\":\"Ctrl+Alt+Nonsense\"}");
            var loaded = new SettingsStore(path).Load(new[] { new System.Windows.Rect(0, 0, 1920, 1080) });
            Assert.Equal("Ctrl+Alt+O", loaded.EffectiveVisibleHotkey);
            Assert.Equal("Ctrl+Alt+L", loaded.EffectiveLockHotkey);
        }

        [Fact]
        public void Old_settings_file_without_hotkeys_gets_the_defaults()
        {
            Directory.CreateDirectory(_dir);
            string path = Path.Combine(_dir, "settings.json");
            File.WriteAllText(path, "{\"Left\":300,\"Top\":120,\"Width\":640,\"Height\":200,\"Opacity\":0.5,\"Locked\":false,\"Decimals\":2,\"ShowGpuName\":true}");
            var loaded = new SettingsStore(path).Load(new[] { new System.Windows.Rect(0, 0, 1920, 1080) });
            Assert.Equal("Ctrl+Alt+O", loaded.EffectiveVisibleHotkey);
        }

        // ---- registration (real RegisterHotKey, with a combination nobody uses) -----------------------------

        [Fact]
        public void Registering_the_same_combination_twice_fails_until_released()
        {
            Exception? error = null;
            var t = new Thread(() =>
            {
                try
                {
                    Assert.True(HotkeyGesture.TryParse("Ctrl+Alt+Shift+Win+F24", out var g));
                    using var a = new HotkeyManager();
                    using var b = new HotkeyManager();
                    Assert.True(a.Register(1, g));
                    Assert.False(b.Register(1, g));          // already taken by a
                    a.Unregister(1);
                    Assert.True(b.Register(1, g));           // free again
                }
                catch (Exception ex) { error = ex; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            Assert.True(t.Join(TimeSpan.FromSeconds(20)));
            if (error != null) throw new Xunit.Sdk.XunitException(error.ToString());
        }
    }
}
