using System.Collections.Generic;

namespace Wv2Overlay.Ui
{
    /// <summary>One question of the guide: its steps in order, an optional note, and the settings page it is about.</summary>
    public sealed record HelpTopic(string Title, string[] Steps, string Note = "", SettingsPage? Page = null);

    public sealed record HelpSection(string Title, HelpTopic[] Topics);

    /// <summary>The times the Help page names, in seconds, as they are set now.</summary>
    public sealed record HelpTimes(int Close = Settings.OverlaySettings.DefaultCloseWait, int Delay = Settings.AlertSettings.DefaultDelay,
        int Stay = Settings.AlertSettings.DefaultStay, int Peek = Settings.AlertSettings.DefaultPeek)
    {
        private static string Seconds(int n) => n == 1 ? "1 second" : $"{n} seconds";

        public string Fill(string text) => text.Replace("{close}", Seconds(Close)).Replace("{stay}", Seconds(Stay)).Replace("{peek}", Seconds(Peek))
            .Replace("{delay}", Delay == 0 ? "as soon as a reading passes its warning number" : $"once a reading has been past its warning number for {Seconds(Delay)}");
    }

    /// <summary>The text of the Help page. **Double stars** mark what is written on screen; {show} and {lock} become the hotkeys, and {close}, {delay}, {stay} and
    /// {peek} the times set in Settings (<see cref="HelpTimes"/>).</summary>
    public static class HelpGuide
    {
        public static IReadOnlyList<HelpSection> Sections { get; } = new[]
        {
            new HelpSection("Get started", new[]
            {
                new HelpTopic("Set up the overlay for the first time", new[]
                {
                    "Drag the overlay to where you want it. Drag an edge or a corner to resize it.",
                    "Right-click the overlay and open **Layout**, then pick **Gaming**, **WireView Pro 2** or **Temperatures**.",
                    "Lock it before you play: click the padlock at the top of the overlay, or press {lock}.",
                }, "In your game, choose **Borderless** or **Windowed fullscreen**. The overlay can't show over exclusive fullscreen."),
                new HelpTopic("What the buttons at the top do", new[]
                {
                    "**X** closes the app. The first click turns it red, and a second click within {close} closes it. To change that time, use **Second click on X within** on the **Controls** page.",
                    "**Bell** turns alert mode on or off. It is yellow when on.",
                    "**Eye** hides the overlay. Click the small eye in the corner of the screen to bring it back.",
                    "**Padlock** locks or unlocks the overlay. It is amber when locked.",
                }, "These buttons work even while the overlay is locked."),
            }),
            new HelpSection("How to", new[]
            {
                new HelpTopic("Choose which readings to show", new[]
                {
                    "Open the **Readings** page.",
                    "Click a group to open it, then switch readings on or off.",
                    "Click **Save** at the bottom.",
                }, "This changes the layout that is showing. To put Gaming, WireView Pro 2 or Temperatures back as it was, open the **Layout** page, click **⋯** and then **Restore preset**.", SettingsPage.Boxes),
                new HelpTopic("Change one reading", new[]
                {
                    "Right-click the reading on the overlay and choose the first line of the menu, such as **GPU Core Temp settings**. This works on tiles, the bar and the text line.",
                    "Its options open beside the overlay, and Settings opens too.",
                    "Type a new **Name** for it, pick its colour, or click **Limits** for its **Warning** and **Critical** numbers and its alert. A tile also has its size, design and **Tile opacity** there.",
                    "Click another reading on the overlay to change that one, or ✕ to close the options. If they are in the way, drag them by the name at the top.",
                    "Click **Save** at the bottom of Settings to keep a new name, size, design or tile opacity, or a reading you removed.",
                }, "Colours and limits are saved straight away. Limits are the same in every layout. Tiles, the bar and the text line each have their own colours. Picking one changes only what is showing. Names belong to the layout, and the bar shows only new names of the probes.", SettingsPage.Layout),
                new HelpTopic("Move and resize tiles", new[]
                {
                    "Open the **Layout** page. Every tile on the overlay now has small buttons.",
                    "Drag a tile to move it.",
                    "Click its size button to cycle through Small, Medium and Large. Bigger tiles show more.",
                    "Click ◀ or ▶ for another design, ◐ to make the tile see-through, or ✕ to remove it.",
                    "Click **Save** at the bottom.",
                }, "Changed your mind? **Undo** goes back to the last save.", SettingsPage.Layout),
                new HelpTopic("Arrange the bar", new[]
                {
                    "Open the **Layout** page and pick **Bar**.",
                    "Under **Groups on the bar**, drag a group up or down. The bar on your screen changes as you drag.",
                    "Use the switch beside a group to turn all of it off or on.",
                    "Click the coloured square beside a group to change its colour. The text line uses the same colours.",
                    "Click **Change** to choose its readings with their switches.",
                    "To change their order, click **Set order**, then click the readings one after another. Each gets its number as you click.",
                    "Click **Save** at the bottom.",
                }, "A reading you turn off keeps its place, so it comes back where it was. **Reset to default** puts a group's readings back in the order they started in.", SettingsPage.Layout),
                new HelpTopic("Change colours and warning limits", new[]
                {
                    "Open the **Readings** page.",
                    "Click a group to open it, then click a reading's name. Its options open below it.",
                    "Pick its colour. For **Warning** and **Critical**, type the number where each starts, and click the square beside it to change its colour.",
                }, "These are saved straight away. Limits are the same in every layout. Tiles, the bar and the text line each have their own colours. **Reset colours and limits** puts back the usual ones. A reading can also be renamed there, for each layout.", SettingsPage.Boxes),
                new HelpTopic("Get an alert only when something is wrong", new[]
                {
                    "Open the **Alerts** page and switch on **Alert mode**.",
                    "Under **Watch these readings**, check each warning number; the round arrow puts back the usual one. Click **Add a reading** to watch another one, or ✕ to stop watching one.",
                    "To change how a reading's alert looks, click **As in layout** on its line. Pick a tile size and design, **Bar** or **Text**. **Use for all readings** gives the others the same look.",
                    "Under **When it happens**, pick what appears, and where on the screen.",
                    "An alert appears {delay}, and stays for {stay} after the reading is back to normal. To change this, open **Timing**.",
                    "Click **Done**. The overlay counts down and hides, and a small bell waits in the corner of the screen.",
                }, "Click that bell to see the whole overlay for {peek}, or press {show} to keep it up. It also stays while your mouse is on it: the countdown starts 3 seconds after the mouse leaves.", SettingsPage.Alerts),
                new HelpTopic("Show or lock the overlay with the keyboard", new[]
                {
                    "Press {show} to show or hide the overlay.",
                    "Press {lock} to lock or unlock it.",
                    "To use other keys, open the **Controls** page, click the keys and press the new ones together.",
                    "To choose whether **Done** asks to lock the overlay, use **When I click Done** on the same page.",
                }, "The hotkeys also work while you are in a game.", SettingsPage.Controls),
                new HelpTopic("Make the overlay more see-through", new[]
                {
                    "Open the **Appearance** page.",
                    "Drag **Background** for the panel, or **Tiles** for the tiles on it.",
                    "Switch on **Fade text and bars too** to fade everything.",
                    "For one tile, click it on the overlay while **Settings** is open and drag **Tile opacity**. Below it, **Fade text and bars too** counts for that tile only. **↺ Auto** makes either follow this page again.",
                }, "The page is saved straight away; one tile's own settings need **Save**. A tile over its Warning or Critical number is never faded.", SettingsPage.Appearance),
                new HelpTopic("Get a newer version", new[]
                {
                    "Open the **About** page and click **Check for updates**.",
                    "If there is a newer version, you see what is new in it. Click **Open the download page** to get it with your browser.",
                    "To be asked when the app starts, or not, use **Tell me about updates when the app starts** on the same page.",
                }, Page: SettingsPage.About),
            }),
            new HelpSection("Fix a problem", new[]
            {
                new HelpTopic("The overlay says “No pin source”", new[]
                {
                    "Check that the USB cable is firmly connected to the WireView.",
                    "Try another USB port or cable.",
                    "Unplug the cable, wait a few seconds and plug it back in.",
                }, "Some graphics cards have pin sensors of their own: see **Which cards work?** on the **Readings** page. Neither? Total Power, Total Current and Avg Voltage can come from GPU-Z, HWiNFO64 or AIDA64: pick yours beside **GPU tool** on the **Readings** page. “Unsupported device” means it is not a WireView this app knows."),
                new HelpTopic("I can't see the overlay", new[]
                {
                    "Press {show}, or click the app's icon in the apps tray near the Windows clock.",
                    "Only missing in a game? Set the game to **Borderless** or **Windowed fullscreen**.",
                    "Still missing? Right-click the icon near the clock and choose **Reset position and size**.",
                }, "If alert mode is on, the overlay stays hidden until a watched reading needs attention. Press the alarm bell on the top left to reveal the overlay."),
                new HelpTopic("I can't click or move the overlay", new[]
                {
                    "It is locked, so clicks pass through it to your game.",
                    "Click the amber padlock at the top of the overlay, or press {lock}.",
                }),
                new HelpTopic("The overlay uses a lot of my processor", new[]
                {
                    "Look at the bottom left of this window. It shows how much processor and memory this app uses right now.",
                    "Open the **Appearance** page and set **Graph motion** to **Balanced** or **Off**. Moving graphs are most of the work.",
                    "Show fewer graphs: open the **Layout** page and click ◀ or ▶ on a tile to pick a design without one.",
                }, "With **Off**, the graphs still update each time a new reading arrives.", SettingsPage.Appearance),
                new HelpTopic("The FPS readings are empty", new[]
                {
                    "Open the **Readings** page. If FPS needs setting up, a yellow card at the top says so.",
                    "Click **Set up FPS** (it is on the Bar too), and say yes when Windows asks.",
                    "Sign out of Windows and back in once.",
                    "Start a game. FPS only shows while something is drawing on screen.",
                }, "No yellow card? Under **Game performance** on the same page, check that **FPS** is switched on. To take the permission back, click **Undo FPS setup** there.", Page: SettingsPage.Boxes),
                new HelpTopic("Hot Spot Temp shows no number", new[]
                {
                    "On an AMD card it comes from the driver and needs nothing else.",
                    "On other cards it comes from another program. Start **GPU-Z**, **HWiNFO64** or **AIDA64** and leave it running.",
                    "In HWiNFO64, switch on **Shared Memory Support**. In AIDA64, switch on shared memory.",
                    "Open the **Readings** page and pick the program you use beside **GPU tool**.",
                }, Page: SettingsPage.Boxes),
            }),
        };
    }
}
