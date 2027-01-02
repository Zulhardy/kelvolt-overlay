using System;
using Wv2Overlay.Display;
using Wv2Overlay.Input;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    public sealed partial class OverlayController
    {
        /// <summary>Show or hide by its shortcut, and what came of it. Held on screen by Settings or a lesson, that is said instead.</summary>
        internal void ShowOrHideByKey()
        {
            if (Withheld || OnScreen && SaysHeld()) return;
            ToggleVisible();
            Announce(_choice switch { VisibleChoice.Hidden => "Overlay hidden", VisibleChoice.Auto => "Overlay hidden until an alert", _ => "Overlay shown" });
        }

        internal void LockByKey()
        {
            SetLocked(!_locked);
            if (!Withheld) Announce(_locked ? "Overlay locked" : "Overlay unlocked");
        }

        /// <summary>A refusal has its own words beside the title bar.</summary>
        internal void PieceByKey(int piece)
        {
            if (piece >= _vm.Custom.PieceCount) return;
            bool up = OnScreen, hidden = _vm.Custom.IsHidden(piece);
            TogglePiece(piece);
            if (_lesson != null || Withheld || up == OnScreen && hidden == _vm.Custom.IsHidden(piece)) return;
            if (!up) Announce("Overlay shown");
            else Announce($"Overlay {piece + 1} {(hidden ? "shown" : "hidden")}", piece);
        }

        /// <summary>What a shortcut of the second group does; each says so beside the overlay.</summary>
        internal void Do(HotkeyAction action)
        {
            if (_lesson != null || _question != null || Withheld) return;
            switch (action)
            {
                case HotkeyAction.OpacityUp: StepOpacity(0.1); break;
                case HotkeyAction.OpacityDown: StepOpacity(-0.1); break;
                case HotkeyAction.TileUp: StepTileOpacity(0.1); break;
                case HotkeyAction.TileDown: StepTileOpacity(-0.1); break;
                case HotkeyAction.AlarmSound:
                    _vm.Alerts = _vm.Alerts.ToggleSound();
                    ScheduleSave();
                    Announce(_vm.Alerts.Sound switch
                    {
                        AlarmSound.GlassChime => "Alarm sound: Glass chime",
                        AlarmSound.WoodenTap => "Alarm sound: Wooden tap",
                        AlarmSound.SoftPulse => "Alarm sound: Soft pulse",
                        _ => "Alarm sound off",
                    });
                    break;
                case HotkeyAction.Alerts:
                    ToggleAlerts();
                    Announce(_vm.Alerts.On ? "On-screen alerts on" : "On-screen alerts off");
                    break;
                case HotkeyAction.ShowAs:
                    StepShowAs();
                    break;
            }
            if (_menu.IsOpen) _menu.Refresh();
        }

        private static (ShowAs What, string Name) After(ShowAs now) => now switch
        {
            ShowAs.Tiles => (ShowAs.Bar, "Bar"),
            ShowAs.Bar => (ShowAs.Text, "Text line"),
            _ => (ShowAs.Tiles, "Tiles"),
        };

        /// <summary>The overlay whose menu is open; otherwise every overlay, each from what it is shown as.</summary>
        private void StepShowAs()
        {
            var layout = _vm.Custom;
            if (MenuPiece is { } one)
            {
                var (what, name) = After(layout.FormatOf(one).ShowAs);
                ShowLayoutAs(what, one);
                Announce($"Overlay {one + 1}: show as {name}", one);
            }
            else if (layout.ShownByAll is { } all)
            {
                var (what, name) = After(all);
                ShowLayoutAs(what);
                Announce("Show as " + name);
            }
            else
            {
                ChangeLayout(() => { for (int p = 0; p < layout.PieceCount; p++) layout.SetShowAs(p, After(layout.FormatOf(p).ShowAs).What); });
                Announce("Show as: each overlay's next");
            }
        }

        /// <summary>The overlay whose menu is open, or that of the tile whose menu is; null for none, or when there is only one.</summary>
        private int? MenuPiece => _vm.Custom.PieceCount < 2 ? null
            : _menus.Overlay is { IsNew: false } menu ? menu.Piece
            : _menus.Reading is { } tile && _vm.Custom.PieceOf(tile.Id) is >= 0 and var piece ? piece : null;

        /// <summary>The overlay whose menu is open; otherwise all alike: the setting for all, and the ones with their own.</summary>
        private void StepOpacity(double by)
        {
            if (MenuPiece is { } one)
            {
                _vm.Custom.SetOwnOpacity(one, Math.Round((_vm.Custom.OwnOpacityOf(one) ?? _opacity) + by, 2));
                ScheduleSave();
                Announce($"Overlay {one + 1}: background opacity {Math.Round(_vm.Custom.OwnOpacityOf(one)!.Value * 100)}%", one);
                return;
            }
            SetOpacity(Math.Clamp(Math.Round(_opacity + by, 2), OverlaySettings.MinOpacity, 1));
            _vm.Custom.ShiftOwnOpacities(by);
            ScheduleSave();
            Announce($"Background opacity {Math.Round(_opacity * 100)}%");
        }

        private void StepTileOpacity(double by)
        {
            if (MenuPiece is { } one)
            {
                var now = _vm.Custom.ShiftPieceTileOpacities(one, by, _tileOpacity);
                ScheduleSave();
                if (now is { } value) Announce($"Overlay {one + 1}: tile opacity {Math.Round(value * 100)}%", one);
                return;
            }
            SetTileOpacity(Math.Clamp(Math.Round(_tileOpacity + by, 2), OverlaySettings.MinBoxOpacity, 1));
            _vm.Custom.ShiftTileOpacities(by);
            ScheduleSave();
            Announce($"Tile opacity {Math.Round(_tileOpacity * 100)}%");
        }
    }
}
