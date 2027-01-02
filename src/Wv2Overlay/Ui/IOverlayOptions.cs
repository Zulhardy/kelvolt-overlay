using System;

namespace Wv2Overlay.Ui
{
    /// <summary>The app-wide settings the layout editor offers beside the tray menu. Setting one applies and saves it at once.</summary>
    public interface IOverlayOptions
    {
        /// <summary>Dark or light menus, or the same as Windows.</summary>
        Settings.MenuColours MenuColours { get; set; }
        double Opacity { get; set; }
        double BoxOpacity { get; set; }
        bool FadeBoxContent { get; set; }
        int Decimals { get; set; }
        bool ShowPcName { get; set; }
        /// <summary>The name in the header: the user's own, else the PC name. Set it blank to go back to the PC name.</summary>
        string OverlayName { get; set; }
        /// <summary>Seconds the header's X waits for the second click that closes the app.</summary>
        int CloseWaitSeconds { get; set; }
        /// <summary>How often the graph lines move; fewer moves use less processor time.</summary>
        Settings.GraphMotion GraphMotion { get; set; }
        /// <summary>Line graphs show a minute with the newest readings stretched out, as smooth lines.</summary>
        bool FlowingGraphs { get; set; }
        /// <summary>Grid lines behind the line graphs.</summary>
        bool GraphGrid { get; set; }
        Settings.BoxLook Look { get; set; }
        /// <summary>The top row fades away until the pointer rests on the overlay.</summary>
        bool HideHeader { get; set; }
        double WakeSeconds { get; set; }
        bool Locked { get; set; }
        /// <summary>Whether Done asks to lock the overlay, or does the same thing each time without asking.</summary>
        Settings.LockWhenDone LockWhenDone { get; set; }
        /// <summary>Show the moving picture after a new layout is deployed.</summary>
        bool TeachMove { get; set; }
        /// <summary>Ask before an overlay is removed, and before the board is reset.</summary>
        bool AskRemove { get; set; }
        bool AskReset { get; set; }
        /// <summary>Unsaved changes are asked about when another overlay comes in; off, they are saved.</summary>
        bool AskToSave { get; set; }
        bool AskCombine { get; set; }
        bool AskRemoveReading { get; set; }
        /// <summary>A new overlay is named on a screen of its own, not in the list.</summary>
        bool NameScreen { get; set; }
        /// <summary>Look for a newer version once after each start, and say so when there is one.</summary>
        bool TellAboutUpdates { get; set; }
        /// <summary>Empty means the hotkey is switched off.</summary>
        string VisibleHotkey { get; }
        string LockHotkey { get; }
        string NextHotkey { get; }
        /// <summary>The next-overlay key goes through every overlay, not only those that fit what is being done.</summary>
        bool NextCyclesAll { get; set; }
        /// <summary>The hotkey for the next overlay: false, and the old one stays, when another program already uses it.</summary>
        bool SetNextHotkey(string next);
        /// <summary>Puts both hotkeys in force, or neither: false for one that another program already uses, or that is the same as the other.</summary>
        (bool VisibleOk, bool LockOk) SetHotkeys(string visible, string lockKey);
        /// <summary>The keys for overlay 1; 2 to 4 follow with the same Ctrl, Alt, Shift or Win.</summary>
        /// <summary>Keys of shortcuts that do nothing, because another program has them.</summary>
        System.Collections.Generic.ISet<string> TakenHotkeys { get; }
        string PieceHotkey { get; }
        /// <summary>False, and the old keys stay, when another program already uses one of the four.</summary>
        bool SetPieceHotkey(string first);
        string SettingsHotkey { get; }
        bool SetSettingsHotkey(string keys);
        string Hotkey(Input.HotkeyAction action);
        /// <returns>False when another program has those keys; the old ones stay.</returns>
        bool SetHotkey(Input.HotkeyAction action, string keys);
        /// <summary>While new keys are being pressed the hotkeys do nothing.</summary>
        bool HotkeysPaused { set; }
        void ResetPosition();
        /// <summary>A setting was changed, here or from the tray menu.</summary>
        event Action? Changed;
    }
}
