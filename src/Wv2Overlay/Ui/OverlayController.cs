using System;
using System.Drawing;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Threading;
using Wv2Overlay.Input;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>Glue between the window, its settings file and the tray icon/menu.</summary>
    public sealed class OverlayController : IDisposable
    {
        private readonly MainWindow _window;
        private readonly OverlayViewModel _vm;
        private readonly SettingsStore _store;
        private readonly NotifyIcon _tray;
        private readonly ContextMenuStrip _menu = new ContextMenuStrip();
        private readonly DispatcherTimer _saveTimer;
        private readonly ToolStripMenuItem _showHide, _lock, _gpu;
        private readonly ToolStripMenuItem[] _opacityItems, _decimalItems, _layoutItems;
        private static readonly double[] OpacityChoices = { 0.4, 0.6, 0.8, 1.0 };
        private static readonly double[] TileOpacityChoices = { 0.25, 0.5, 0.75, 1.0 };
        private readonly ToolStripMenuItem[] _tileOpacityItems;
        private double _opacity, _tileOpacity;
        private bool _fadeContent;
        private HotSpotProvider _hotSpot;
        private readonly ToolStripMenuItem[] _hotSpotItems;
        private static readonly (HotSpotProvider Value, string Text)[] HotSpotChoices =
        {
            (HotSpotProvider.GpuZ, "GPU-Z"), (HotSpotProvider.HwInfo, "HWiNFO64 (Shared Memory Support on)"),
            (HotSpotProvider.Aida64, "AIDA64 (shared memory on)"),
        };

        /// <summary>Raised when the user picks another Hot Spot source.</summary>
        public event Action<HotSpotProvider>? HotSpotChanged;
        private readonly ToolStripMenuItem _fadeContentItem;
        private bool _locked;
        private readonly HotkeyManager _hotkeys = new HotkeyManager();
        private string _visibleHotkey, _lockHotkey;
        private const int VisibleHotkeyId = 1, LockHotkeyId = 2;

        public OverlayController(MainWindow window, OverlayViewModel vm, SettingsStore store, OverlaySettings initial)
        {
            _window = window; _vm = vm; _store = store;
            _opacity = initial.Opacity;
            _tileOpacity = initial.TileOpacity;
            _fadeContent = initial.FadeBoxContent;
            _hotSpot = initial.HotSpot;
            _locked = initial.Locked;
            _vm.IsLocked = _locked;

            _visibleHotkey = initial.EffectiveVisibleHotkey;
            _lockHotkey = initial.EffectiveLockHotkey;
            _showHide = new ToolStripMenuItem("Hide overlay", null, (_, __) => ToggleVisible());
            _lock = new ToolStripMenuItem("Lock position (click-through)", null, (_, __) => SetLocked(!_locked));
            _gpu = new ToolStripMenuItem("Show GPU name", null, (_, __) => { _vm.ShowGpuName = !_vm.ShowGpuName; SaveNow(); });
            var opacityMenu = new ToolStripMenuItem("Panel opacity");
            _opacityItems = new ToolStripMenuItem[OpacityChoices.Length];
            for (int i = 0; i < OpacityChoices.Length; i++)
            {
                double value = OpacityChoices[i];
                _opacityItems[i] = new ToolStripMenuItem($"{value:P0}", null, (_, __) => SetOpacity(value));
                opacityMenu.DropDownItems.Add(_opacityItems[i]);
            }
            var tileMenu = new ToolStripMenuItem("Box opacity");
            _tileOpacityItems = new ToolStripMenuItem[TileOpacityChoices.Length];
            for (int i = 0; i < TileOpacityChoices.Length; i++)
            {
                double value = TileOpacityChoices[i];
                _tileOpacityItems[i] = new ToolStripMenuItem($"{value:P0}", null, (_, __) => SetTileOpacity(value));
                tileMenu.DropDownItems.Add(_tileOpacityItems[i]);
            }
            tileMenu.DropDownItems.Add(new ToolStripSeparator());
            _fadeContentItem = new ToolStripMenuItem("Also fade text and bars", null, (_, __) => SetFadeContent(!_fadeContent));
            tileMenu.DropDownItems.Add(_fadeContentItem);
            var hotSpotMenu = new ToolStripMenuItem("Hot Spot source");
            _hotSpotItems = new ToolStripMenuItem[HotSpotChoices.Length];
            for (int i = 0; i < HotSpotChoices.Length; i++)
            {
                var value = HotSpotChoices[i].Value;
                _hotSpotItems[i] = new ToolStripMenuItem(HotSpotChoices[i].Text, null, (_, __) => SetHotSpot(value));
                hotSpotMenu.DropDownItems.Add(_hotSpotItems[i]);
            }
            var decimalsMenu = new ToolStripMenuItem("Decimals");
            _decimalItems = new ToolStripMenuItem[3];
            for (int i = 0; i < 3; i++)
            {
                int d = i + 1;
                _decimalItems[i] = new ToolStripMenuItem(d.ToString(), null, (_, __) => { _vm.Decimals = d; SaveNow(); });
                decimalsMenu.DropDownItems.Add(_decimalItems[i]);
            }

            var layouts = new[] { OverlayLayout.Basic, OverlayLayout.Power, OverlayLayout.All, OverlayLayout.Custom };
            _layoutItems = new ToolStripMenuItem[layouts.Length];
            for (int i = 0; i < layouts.Length; i++)
            {
                var layout = layouts[i];
                _layoutItems[i] = new ToolStripMenuItem(layout.ToString(), null, (_, __) => { _vm.Layout = layout; SaveNow(); });
            }

            _menu.Items.AddRange(_layoutItems);
            _menu.Items.Add(new ToolStripMenuItem("Edit layout…", null, (_, __) => OpenEditor()));
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.AddRange(new ToolStripItem[]
            {
                _showHide, _lock, opacityMenu, tileMenu, hotSpotMenu, decimalsMenu, _gpu,
                new ToolStripSeparator(),
                new ToolStripMenuItem("Hotkeys…", null, (_, __) => OpenHotkeys()),
                new ToolStripMenuItem("Reset position && size", null, (_, __) => ResetPlacement()),
                new ToolStripMenuItem("About", null, (_, __) => OpenAbout()),
                new ToolStripMenuItem("Quit", null, (_, __) => { _vm.Custom.EndEdit(); System.Windows.Application.Current.Shutdown(); }),   // quitting drops unsaved edits
            });
            _menu.Opening += (_, __) => RefreshMenu();

            _tray = new NotifyIcon { Icon = MakeIcon(), Text = "WV2 Overlay", Visible = true, ContextMenuStrip = _menu };
            _tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) ToggleVisible(); };

            _window.SetPanelOpacity(_opacity);
            _window.SetTileOpacity(_tileOpacity);
            _window.SetFadeBoxContent(_fadeContent);
            _vm.HotSpotProvider = _hotSpot;
            ApplyClickThrough();
            _window.MenuRequested += () => _menu.Show(Cursor.Position);

            _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            _saveTimer.Tick += (_, __) => { _saveTimer.Stop(); SaveNow(); };
            _window.LocationChanged += (_, __) => ScheduleSave();
            _window.SizeChanged += (_, __) => ScheduleSave();
            _vm.Custom.Changed += SaveNow;

            _window.LockToggleRequested += () => SetLocked(!_locked);
            _window.HideRequested += () => SetOverlayVisible(false);
            _eye.Clicked += () => SetOverlayVisible(true);
            _hoverTimer.Tick += (_, __) => HoverTick();
            _hoverTimer.Start();

            _hotkeys.Pressed += id => { if (id == VisibleHotkeyId) ToggleVisible(); else if (id == LockHotkeyId) SetLocked(!_locked); };
            RegisterHotkeys(_visibleHotkey, _lockHotkey);   // a combination another program already owns is simply left inactive
        }

        private bool RegisterOne(int id, string text, string? other)
        {
            _hotkeys.Unregister(id);
            if (string.IsNullOrEmpty(text)) return true;                                   // disabled
            if (!HotkeyGesture.TryParse(text, out var g)) return false;
            if (other != null && HotkeyGesture.TryParse(other, out var o) && o == g) return false;   // both on the same keys
            return _hotkeys.Register(id, g);
        }

        private (bool VisibleOk, bool LockOk) RegisterHotkeys(string visible, string lockKey)
        {
            bool v = RegisterOne(VisibleHotkeyId, visible, null);
            bool l = RegisterOne(LockHotkeyId, lockKey, visible);
            return (v, l);
        }

        /// <summary>All-or-nothing: if either combination cannot be registered the previous ones stay in force.</summary>
        private (bool VisibleOk, bool LockOk) TryApplyHotkeys(string visible, string lockKey)
        {
            var result = RegisterHotkeys(visible, lockKey);
            if (result.VisibleOk && result.LockOk)
            {
                _visibleHotkey = visible; _lockHotkey = lockKey;
                SaveNow();
            }
            else RegisterHotkeys(_visibleHotkey, _lockHotkey);
            return result;
        }

        private HotkeysWindow? _hotkeysWindow;

        // ---- hide to an eye, and a clickable lock icon even while click-through --------------------------

        private readonly HiddenEyeWindow _eye = new HiddenEyeWindow();
        private readonly DispatcherTimer _hoverTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        private bool _hoverInteractive;

        private void SetOverlayVisible(bool show)
        {
            if (show == _window.IsVisible) return;
            if (show) { _eye.Hide(); _window.Show(); return; }
            double scale = PresentationSource.FromVisual(_window)?.CompositionTarget?.TransformFromDevice.M11 ?? 1.0;
            var area = Screen.FromRectangle(new Rectangle((int)_window.Left, (int)_window.Top, Math.Max(1, (int)_window.Width), Math.Max(1, (int)_window.Height))).WorkingArea;
            _window.Hide();
            _eye.Left = area.Left * scale + 8;
            _eye.Top = area.Top * scale + 8;
            _eye.Show();
        }

        /// <summary>Click-through follows the lock; while locked it is briefly switched off whenever the pointer is over a header icon.</summary>
        private void ApplyClickThrough()
        {
            _hoverInteractive = false;
            ClickThrough.Set(_window, _locked);
        }

        private void HoverTick()
        {
            if (!_locked || !_window.IsVisible || _vm.IsEditing) return;
            var p = Cursor.Position;
            var pt = new System.Windows.Point(p.X, p.Y);
            bool over = false;
            foreach (var r in _window.HotspotsOnScreen()) if (r.Contains(pt)) { over = true; break; }
            if (over == _hoverInteractive) return;
            _hoverInteractive = over;
            ClickThrough.Set(_window, !over);
        }

        private AboutWindow? _aboutWindow;

        private void OpenAbout()
        {
            if (_aboutWindow != null) { _aboutWindow.Activate(); return; }
            _aboutWindow = new AboutWindow();
            _aboutWindow.Closed += (_, __) => _aboutWindow = null;
            _aboutWindow.Show();
        }

        private void OpenHotkeys()
        {
            if (_hotkeysWindow != null) { _hotkeysWindow.Activate(); return; }
            _hotkeysWindow = new HotkeysWindow(_visibleHotkey, _lockHotkey, TryApplyHotkeys);
            _hotkeysWindow.Closed += (_, __) => _hotkeysWindow = null;
            _hotkeysWindow.Show();
        }

        public OverlaySettings Snapshot() { var lib = _vm.Custom.ToLibrary(); return new OverlaySettings(
            _window.Left, _window.Top, _window.Width, _window.Height, _opacity, _locked, _vm.Decimals, _vm.ShowGpuName, _vm.Layout, null, lib.Layouts, lib.Active, _visibleHotkey, _lockHotkey, _tileOpacity, _fadeContent, _hotSpot); }

        public void SaveNow()
        {
            try { _store.Save(Snapshot()); }
            catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException) { /* settings are best-effort */ }
        }

        private LayoutEditorWindow? _editor;

        /// <summary>Switches to Custom, unlocks while editing, and opens the component picker.</summary>
        private void OpenEditor()
        {
            if (_editor != null) { _editor.Activate(); return; }
            _vm.Layout = OverlayLayout.Custom;
            _vm.IsEditing = true;
            ClickThrough.Set(_window, false);
            _editor = new LayoutEditorWindow(_vm.Custom, _vm, SetHotSpot) { Left = _window.Left + _window.Width + 12, Top = _window.Top };
            _editor.Closed += (_, __) =>
            {
                _editor = null;
                _vm.IsEditing = false;
                ApplyClickThrough();
                SaveNow();
            };
            _editor.Show();
        }

        private void ScheduleSave() { _saveTimer.Stop(); _saveTimer.Start(); }

        private void ToggleVisible()
        {
            SetOverlayVisible(!_window.IsVisible);
        }

        private void SetLocked(bool locked)
        {
            _locked = locked;
            _vm.IsLocked = locked;
            ApplyClickThrough();
            SaveNow();
        }

        private void SetHotSpot(HotSpotProvider value)
        {
            _hotSpot = value;
            _vm.HotSpotProvider = value;
            HotSpotChanged?.Invoke(value);
            SaveNow();
        }

        private void SetFadeContent(bool on)
        {
            _fadeContent = on;
            _window.SetFadeBoxContent(on);
            SaveNow();
        }

        private void SetTileOpacity(double value)
        {
            _tileOpacity = value;
            _window.SetTileOpacity(value);
            SaveNow();
        }

        private void SetOpacity(double value)
        {
            _opacity = value;
            _window.SetPanelOpacity(value);
            SaveNow();
        }

        private void ResetPlacement()
        {
            var d = OverlaySettings.Default;
            _window.Left = d.Left; _window.Top = d.Top; _window.Width = d.Width;
            _window.Height = MainWindow.DesignHeightFor(_vm.Layout);
            SaveNow();
        }

        private void RefreshMenu()
        {
            _showHide.Text = _window.IsVisible ? "Hide overlay" : "Show overlay";
            _showHide.ShortcutKeyDisplayString = string.IsNullOrEmpty(_visibleHotkey) ? null : _visibleHotkey;
            _lock.ShortcutKeyDisplayString = string.IsNullOrEmpty(_lockHotkey) ? null : _lockHotkey;
            _lock.Checked = _locked;
            _gpu.Checked = _vm.ShowGpuName;
            for (int i = 0; i < _layoutItems.Length; i++) _layoutItems[i].Checked = _vm.Layout == (OverlayLayout)i;
            var custom = _layoutItems[(int)OverlayLayout.Custom];
            custom.DropDownItems.Clear();
            var names = _vm.Custom.LayoutNames;
            for (int i = 0; i < names.Count; i++)
            {
                int index = i;
                custom.DropDownItems.Add(new ToolStripMenuItem(names[i], null, (_, __) =>
                {
                    if (_editor != null) _editor.SwitchLayout(index);   // asks about unsaved changes
                    else _vm.Custom.SwitchTo(index);
                    _vm.Layout = OverlayLayout.Custom;
                    SaveNow();
                }) { Checked = _vm.Layout == OverlayLayout.Custom && index == _vm.Custom.ActiveIndex });
            }
            for (int i = 0; i < _opacityItems.Length; i++) _opacityItems[i].Checked = Math.Abs(_opacity - OpacityChoices[i]) < 0.01;
            _fadeContentItem.Checked = _fadeContent;
            for (int i = 0; i < _hotSpotItems.Length; i++) _hotSpotItems[i].Checked = HotSpotChoices[i].Value == _hotSpot;
            for (int i = 0; i < _tileOpacityItems.Length; i++) _tileOpacityItems[i].Checked = Math.Abs(_tileOpacity - TileOpacityChoices[i]) < 0.01;
            for (int i = 0; i < _decimalItems.Length; i++) _decimalItems[i].Checked = _vm.Decimals == i + 1;
        }

        private static Icon MakeIcon()
        {
            var info = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/Assets/app.ico"));
            using var stream = info.Stream;
            return new Icon(stream, SystemInformation.SmallIconSize);
        }

        public void Dispose()
        {
            _saveTimer.Stop();
            SaveNow();
            _hoverTimer.Stop();
            _hotkeys.Dispose();
            _eye.Close();
            _tray.Visible = false;
            _tray.Dispose();
            _menu.Dispose();
        }
    }
}
