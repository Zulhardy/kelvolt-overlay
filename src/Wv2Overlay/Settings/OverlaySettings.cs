using System.Collections.Generic;

namespace Wv2Overlay.Settings
{
    /// <summary>Which layout an older version showed: Basic, Power and All were fixed, Custom is one of the saved ones. Only read, by <see cref="PresetUpgrade"/>; it is always Custom now.</summary>
    public enum OverlayLayout { Basic = 0, Power = 1, All = 2, Custom = 3 }

    /// <summary>What Done in Settings does while the overlay is unlocked.</summary>
    public enum LockWhenDone { Ask = 0, Lock = 1, LeaveUnlocked = 2 }

    /// <summary>What happens to tiles beside each other when their overlay is let go at the left or right side of the screen.</summary>
    public enum SideColumn { Ask = 0, Column = 1, Stay = 2 }

    /// <summary>How often the graph lines move between readings: about 15 times a second, about 30, or only when a reading arrives.</summary>
    public enum GraphMotion { Balanced = 0, Smooth = 1, Off = 2 }

    /// <summary>How boxes are shaded: today's flat colours, shaded ones, or shaded with a soft light around them.</summary>
    public enum BoxLook { Flat = 0, Depth = 1, Glow = 2 }

    /// <summary>The colours of the menus: those Windows has for apps, or always dark or light. The overlay itself is always dark.</summary>
    public enum MenuColours { SameAsWindows = 0, Dark = 1, Light = 2 }

    /// <summary>What is on screen while a tied game is played: its overlay takes the everyday one's place, or an overlay shows only while the game is open, or only while it is in front.</summary>
    public enum GameMode { Change = 0, WhileOpen = 1, WhileInFront = 2 }

    public sealed record OverlaySettings(
        double Left,
        double Top,
        double Width,
        double Height,
        double Opacity,
        bool Locked,
        int Decimals,
        bool ShowGpuName,   // now the "Show overlay name" menu setting; the field keeps its name so saved settings still load
        OverlayLayout Layout = OverlayLayout.Basic,
        CustomLayoutSettings? Custom = null,
        NamedCustomLayout[]? CustomLayouts = null,
        int ActiveCustom = 0,
        string? VisibleHotkey = null,
        string? LockHotkey = null,
        string? NextHotkey = null,
        double TileOpacity = 1.0,
        bool FadeBoxContent = false,
        bool FpsSetupRequested = false,
        System.Collections.Generic.Dictionary<string, BoxStyle>? BoxStyles = null,   // only the boxes whose colours or limits the user changed
        string? OverlayName = null,   // the user's own name for the overlay; absent means the header shows the PC name
        AlertSettings? Alerts = null,   // alert mode; absent means off
        int CloseWaitSeconds = OverlaySettings.DefaultCloseWait,   // how long the header's X waits for its second click
        int DesignList = 0,   // which list of box designs the saved positions count in; 0 is a file from before Several readings was removed
        LockWhenDone LockWhenDone = LockWhenDone.Ask,
        SideColumn AtSide = SideColumn.Ask,
        bool TeachMove = true,      // the moving picture after a new layout is deployed
        bool AskRemove = true,
        bool AskReset = true,
        bool AskCombine = true,
        bool AskRemoveReading = true,      // the box with Undo after a reading is removed
        bool NameScreen = false,   // + Create overlay asks on a screen of its own instead of in the list
        GraphMotion GraphMotion = GraphMotion.Balanced,
        double GpuRamGB = 0,   // the graphics card's memory the saved GPU RAM limits belong to; 0 is not known yet
        bool FlowingGraphs = true,   // a minute on each line graph, newest stretched, smooth lines
        bool GraphGrid = false,   // grid lines behind the line graphs
        BoxLook Look = BoxLook.Flat,   // one style for every box
        bool? HideHeader = null,   // the top row fades away until the pointer rests on the overlay; null until the user chooses
        double WakeDelay = 0.5,   // how long the pointer rests before it comes back
        bool NextCyclesAll = false,     // false: the next-overlay key keeps to what is being done
        bool TellAboutUpdates = true,   // ask GitHub at each start whether there is a newer version
        System.Collections.Generic.Dictionary<string, string>? GroupColours = null,   // only the groups of the bar and text line whose colour the user changed
        PinSource PinSource = PinSource.Automatic,
        bool TightGrid = false,   // the window was saved around a Grid as wide as its tiles; older versions always made it four S tiles wide
        MenuColours MenuColours = MenuColours.SameAsWindows,
        bool FirstRunPending = false,   // the welcome is not over: no overlay has been deployed or skipped yet
        GameMode WithGames = GameMode.Change,
        bool ToldGameWait = false,   // the clock icon has said once that the overlay comes with the game
        bool PresetsGone = false,
        bool AskToSave = true,      // unsaved changes are asked about when another overlay comes in
        GameTie[]? KnownGames = null,   // games chosen or seen full screen, newest first, so they can be chosen without running
        GameTie[]? HiddenGames = null,   // programs the user took out of the Game list
        string? PieceHotkey = null,      // overlay 1's; 2 to 4 follow
        string? SettingsHotkey = null,
        Dictionary<string, string>? ActionHotkeys = null,      // by HotkeyAction; one that is not in it has its default, "" is off
        string[]? ToldTakenHotkeys = null)      // keys the user has been told another program holds
    {
        public static double ClampWake(double seconds) => double.IsNaN(seconds) ? 0.5 : System.Math.Clamp(seconds, 0.5, 3);

        public const int CurrentDesignList = 7;

        public const int DefaultCloseWait = 2, MinCloseWait = 1, MaxCloseWait = 10;

        public const string DefaultVisibleHotkey = "Ctrl+Alt+O", DefaultLockHotkey = "Ctrl+Alt+L", DefaultNextHotkey = "Ctrl+Alt+N",
            DefaultPieceHotkey = "Ctrl+Alt+1", DefaultSettingsHotkey = "Ctrl+Alt+S";

        /// <summary>The show/hide hotkey; null means the default and an empty string means disabled.</summary>
        public string EffectiveVisibleHotkey => VisibleHotkey ?? DefaultVisibleHotkey;
        public string EffectiveLockHotkey => LockHotkey ?? DefaultLockHotkey;
        public string EffectiveNextHotkey => NextHotkey ?? DefaultNextHotkey;
        public string EffectivePieceHotkey => PieceHotkey ?? DefaultPieceHotkey;
        public string EffectiveSettingsHotkey => SettingsHotkey ?? DefaultSettingsHotkey;

        public static string DefaultHotkey(Input.HotkeyAction action) => action switch
        {
            Input.HotkeyAction.OpacityUp => "Ctrl+Alt+PageUp",
            Input.HotkeyAction.OpacityDown => "Ctrl+Alt+PageDown",
            Input.HotkeyAction.TileUp => "Ctrl+Alt+Shift+PageUp",
            Input.HotkeyAction.TileDown => "Ctrl+Alt+Shift+PageDown",
            Input.HotkeyAction.AlarmSound => "Ctrl+Alt+Shift+M",
            Input.HotkeyAction.Alerts => "Ctrl+Alt+W",
            _ => "Ctrl+Alt+T",
        };

        public string HotkeyOf(Input.HotkeyAction action) =>
            ActionHotkeys != null && ActionHotkeys.TryGetValue(action.ToString(), out var keys) && keys != null ? keys : DefaultHotkey(action);

        public const int MaxOverlayNameLength = 32;

        /// <summary>A trimmed name of a sensible length, or null when there is nothing left.</summary>
        public static string? CleanOverlayName(string? name)
        {
            string text = (name ?? "").Trim();
            if (text.Length > MaxOverlayNameLength) text = text.Substring(0, MaxOverlayNameLength).TrimEnd();
            return text.Length == 0 ? null : text;
        }

        public const double MinWidth = 180;
        public const double MinHeight = 60;
        public const double MinOpacity = 0.2;

        /// <summary>Lowest box opacity: boxes can be faded but never made invisible.</summary>
        public const double MinBoxOpacity = 0.25;

        /// <summary>The saved Custom layouts; an old file with only a single <see cref="Custom"/> becomes one layout named "Custom 1".</summary>
        public NamedCustomLayout[]? Library() =>
            CustomLayouts ?? (Custom == null ? null : new[] { new NamedCustomLayout("Custom 1", Custom) });

        public static OverlaySettings Default { get; } =
            new OverlaySettings(200, 180, 520, 150, 0.72, false, 1, true, DesignList: CurrentDesignList);
    }
}
