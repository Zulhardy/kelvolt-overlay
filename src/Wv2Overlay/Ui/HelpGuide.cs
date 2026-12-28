using System.Collections.Generic;
using System.Linq;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// One question of the guide: its steps in order, an optional note, and the settings page it is about, or the readings in the menu of an overlay. Scene is the moving picture above the steps;
    /// Frames says which frame of it each step shows, when that is not simply the first for the first and so on. Words are what else somebody may search for.
    /// </summary>
    public sealed record HelpTopic(string Title, string[] Steps, string Note = "", SettingsPage? Page = null, HelpScene Scene = HelpScene.None, int[]? Frames = null, string Words = "", bool Readings = false, Lesson? Lesson = null)
    {
        public int FrameOf(int step) => Frames?[step] ?? step;

        /// <summary>True when every word typed is somewhere in the topic, also as the start or the middle of a longer one.</summary>
        public bool Matches(string search)
        {
            string all = InlineText.Plain(string.Join(" ", Steps.Append(Title).Append(Note).Append(Words)));
            return search.Split(' ', System.StringSplitOptions.RemoveEmptyEntries).All(w => all.Contains(w, System.StringComparison.CurrentCultureIgnoreCase));
        }
    }

    /// <summary>A category: a picture on the start page, and its topics.</summary>
    public sealed record HelpSection(string Title, HelpTopic[] Topics);

    /// <summary>The times the Help page names, in seconds, as they are set now.</summary>
    public sealed record HelpTimes(int Close = Settings.OverlaySettings.DefaultCloseWait, int Delay = Settings.AlertSettings.DefaultDelay,
        int Stay = Settings.AlertSettings.DefaultStay, int Peek = Settings.AlertSettings.DefaultPeek, int Wait = Settings.AlarmTimes.DefaultWait)
    {
        private static string Seconds(int n) => n == 1 ? "1 second" : $"{n} seconds";

        public string Fill(string text) => text.Replace("{close}", Seconds(Close)).Replace("{stay}", Seconds(Stay)).Replace("{peek}", Seconds(Peek))
            .Replace("{delay}", Delay == 0 ? "as soon as a reading passes its Warning value" : $"once a reading has been past its Warning value for {Seconds(Delay)}");
    }

    /// <summary>The text of the Help page. **Double stars** mark what is written on screen; {show}, {lock} and {next} become the hotkeys, and {close}, {delay}, {stay} and
    /// {peek} the times set in Settings (<see cref="HelpTimes"/>).</summary>
    public static class HelpGuide
    {
        public static IReadOnlyList<HelpSection> Sections { get; } = new[]
        {
            new HelpSection("Getting started", new[]
            {
                new HelpTopic("Set up the overlay for the first time", new[]
                {
                    "At the first start, click **Create overlay**, name it and switch on the readings you want. **Load overlay** has ready-made layouts.",
                    "Click **Save and deploy**, then drag the overlay to where you want it. Drag an edge or corner to resize it.",
                    "Lock it before you play: click the padlock {i:padlock}, or press {lock}.",
                }, "In your game, choose **Borderless** or **Windowed fullscreen**. The overlay can't show over exclusive fullscreen. To have it ready every time, open the **Controls** menu and switch on **Start with Windows**.", Scene: HelpScene.Start, Words: "begin preset move startup sign in"),
                new HelpTopic("Create a new overlay", new[]
                {
                    "Open the **Overlays** menu and click **+ Create overlay**.",
                    "Click a ready-made layout, or **Empty** to choose your own readings.",
                    "For **Empty**, type a name and press Enter. If left empty, it defaults to “My overlay #1”, then #2 and so on. Pressing Esc cancels.",
                    "Click **Save and deploy** to deploy the overlay. **Save** keeps it without deploying it, and **Undo** drops your changes.",
                }, "New overlays and copies go to the end of the list. To type the name on a screen of its own, open the **Controls** menu and switch on **Show the name screen for a new overlay**; **Do not show again** on that screen switches it off. **12VHPWR Pins** needs a WireView or a graphics card with pin sensors. A ready-made layout remembers where you put it, so picking it again takes the overlay there.", SettingsPage.Overlays, HelpScene.Preset, Words: "preset template gamer top left right screen border pins new begin add name save ready-made layout start"),
                new HelpTopic("Lock the overlay in place", new[]
                {
                    "Click the padlock {i:padlock} in the title bar, or press {lock}.",
                    "It turns solid red {i:locked}. The overlay is locked in place and cannot be moved to protect you from accidentally dragging it away while gaming.",
                    "Click it again to unlock.",
                }, "The buttons in the title bar work even while the overlay is locked. To choose what happens when you click **Done**, use **When I click Done** in the **Controls** menu.",
                    SettingsPage.Controls, HelpScene.Lock, Words: "unlock click-through mouse", Lesson: Lesson.Lock),
                new HelpTopic("What the buttons in the title bar do", new[]
                {
                    "**X** {i:x} closes the app. The first click turns it red, and a second click within {close} closes it.",
                    "**Bell** {i:bell} turns on-screen alerts on or off. It is yellow when on.",
                    "**Eye** {i:eye} hides the overlay. Click the small eye {i:eye} in the corner of the screen to bring it back.",
                    "**Padlock** {i:padlock} locks or unlocks the overlay. It is solid red {i:locked} when locked.",
                }, "No title bar? Rest the cursor on the overlay. To change the time for the second click, use **Second click on X within** in the **Controls** menu.", Scene: HelpScene.Buttons, Words: "icons close quit exit hide"),
                new HelpTopic("Keyboard shortcuts", new[]
                {
                    "Press {show} to show or hide the overlay.",
                    "Press {lock} to lock or unlock it.",
                    "Press {next} to switch to the next overlay. Its name and place, such as “2 of 2”, show beside it for a moment.",
                    "To use other keys, open the **Controls** menu, click a hotkey, and enter your preferred combination.",
                }, "The hotkeys also work while you are in a game. While a game is open, {next} steps through that game's overlays; a game with one overlay steps between it and the overlays with no game. With no game open, it steps through the overlays with no game. To step through every overlay, pick **All my overlays** beside **The key goes through** in the **Controls** menu.", SettingsPage.Controls, HelpScene.Keys, Words: "hotkey shortcut keys next switch overlay"),
                new HelpTopic("Update to a new version of KelVolt", new[]
                {
                    "Open the **About** menu and click **Check for updates**.",
                    "If there is one, you see what is new in it. Click **Open the download page** to get it with your browser.",
                }, "To turn the check at startup on or off, use **Tell me about updates when the app starts** in the same menu.", SettingsPage.About, Words: "update download"),
            }),
            new HelpSection("Tiles and readings", new[]
            {
                new HelpTopic("Move and resize tiles", new[]
                {
                    "Mouse over the overlay and click its settings button {i:settings} beside it.",
                    "Drag a tile. Drag it further away from the overlay and it creates a new one.",
                    "Click a tile to open its menu. Under **Look** you pick its size and design.",
                    "The same menu adjusts its opacity.",
                    "Click **Done**, or **Undo** to revert changes since the menu opened.",
                }, "Only the overlay whose menu is open can be changed. In the **Arrange** option, select **Freeform** to place tiles anywhere. Drag an edge or corner to resize them.", Scene: HelpScene.Tiles, Words: "bigger smaller size order arrange"),
                new HelpTopic("Choose readings", new[]
                {
                    "Mouse over the overlay, click its settings button {i:settings} beside it and then **Readings**.",
                    "**On this overlay** lists the readings that are displayed. Switch one off to remove it. To add one, open a category below and switch the reading on.",
                    "Click **Done**, or **Undo** to revert changes since the menu opened.",
                }, "A right-click on the overlay, or on the KelVolt icon {i:app} in the system tray, has **Readings…** too. With several overlays, each has its own list, and switching on a reading that is in another overlay moves it here.",
                    Scene: HelpScene.Readings, Words: "add remove show sensor list", Readings: true, Lesson: Lesson.AddReading),
                new HelpTopic("Change how a reading looks", new[]
                {
                    "Right-click the reading on the overlay and choose the first line of the menu, such as **GPU Core Temp settings**.",
                    "**Look** has its name, size, design and colour, **Opacity** how much you see through it, and its alarm, such as **GPU Core Temp Alarm**, the **Alarm** switch and its **Warning** and **Critical** values.",
                    "Click **Done** to close the menu, or **Undo** to revert changes since it opened.",
                }, "With several overlays, the numbers beside **Overlay** move the reading to another one. While the menu of an overlay is open, you can also click a reading in it. Names belong to the layout, and the bar shows only new names of the probes.", Scene: HelpScene.Looks, Words: "rename", Lesson: Lesson.ChangeReading),
                new HelpTopic("Colours and limits", new[]
                {
                    "Click the overlay's settings button {i:settings}, then **Readings**, and click the reading's own settings button {i:wrench} beside one that is on, or its name.",
                    "Pick its colour.",
                    "Under the reading's alarm, such as **GPU Core Temp Alarm**, for **Warning** and **Critical**, type the value where each starts.",
                }, "Changes save right away. Warning and Critical values apply to every layout. **Tiles**, **Bar** and **Text line** each keep their own colours. **Reset to default** brings back the original colours and alarm.",
                    Scene: HelpScene.Colours, Words: "color red yellow", Readings: true),
                new HelpTopic("Adjust overlay opacity", new[]
                {
                    "Open the **Appearance** menu.",
                    "Drag **Background opacity** for the overlay's background, or **Tile opacity** for the tiles on it. These are global: for every layout, overlay and tile without its own.",
                    "Switch on **Fade all tiles' text and bars** to fade everything.",
                }, "For one tile, right-click it, choose the first line of the menu, then **Opacity**, and drag **This tile**; the round arrow {i:reset} beside it resets it to the global setting again. To change it separately for each overlay, click the overlay's settings button {i:settings} beside it. A tile keeps its opacity when it is past its limits, unless its **Alarm** is on.",
                    SettingsPage.Appearance, HelpScene.SeeThrough, Words: "opacity transparent global individual own"),
                new HelpTopic("Arrange the bar", new[]
                {
                    "Mouse over the overlay and click its settings button {i:settings} beside it. Beside **Show as**, pick **Bar**.",
                    "On the overlay, drag a group by its name. A blue line shows where it goes: beside another group, or above or below it. A reading moves the same way, inside its own group.",
                    "Under **Groups on the bar** in the menu, use the switch beside a group to turn all of it off or on.",
                    "Click its coloured square {i:square} for another colour, or **Change** to choose its readings.",
                    "Click **Done**, or **Undo** to revert changes since the menu opened.",
                }, "Drag a reading group away from the bar to create a new overlay, or onto another overlay to add it there. To order the readings of a group, click **Change**, then **Set order**, and click them one after another. **Reset to default** puts them back.",
                    Scene: HelpScene.Bar, Words: "order colour group"),
            }),
            new HelpSection("Your overlays", new[]
            {
                new HelpTopic("Change one overlay", new[]
                {
                    "Mouse over the overlay and click its settings button {i:settings} beside it, or right-click it and choose **Overlay 2 settings**, or whichever number it has.",
                    "Change **Background opacity**, **Show as** or **Arrange** for the currently selected overlay.",
                    "Drag its tiles on the overlay to put them where you want them. Drag a tile past the side of a grid and the grid grows. Drag it further away and it creates a new overlay.",
                    "Click **Readings** and switch on the ones you want. A reading that is in another overlay moves here.",
                    "Click **Done**, or **Undo** to revert changes since the menu opened.",
                }, "Move tiles that are beside each other to the left or right borders of your screen and KelVolt asks **Switch to Column?** Move them away and they go back to how they were. Tick **Do not ask again** to keep your answer; **At a side of the screen** in the menu of an overlay changes it. To change every overlay at once, use the **Appearance** menu in Settings.", Scene: HelpScene.One, Words: "wrench settings button menu wider larger grow shrink side add reading move number tick bar grid row column"),
                new HelpTopic("Split into several overlays, or combine them", new[]
                {
                    "Mouse over the overlay and click its settings button {i:settings} beside it.",
                    "On the overlay, drag a tile elsewhere on your screen and let go. It creates a new overlay.",
                    "Drag more tiles onto the new one. To bring a tile back, drag it back. While the menu is open, the tiles of every overlay can be dragged.",
                    "Drag **Move** {i:move} in the title bar to put that overlay where you want it. Drag an edge or corner to resize it.",
                    "Click **Done**, or **Undo** to revert changes since the menu opened.",
                }, "You can also click **New overlay** at the top of the menu, or in the right-click menu, and switch on the readings you want. A layout can have up to four overlays. To combine two, drop one on the other by its **Move** {i:move} handle and click **Yes**. **Undo** in the box that follows separates them again.", Scene: HelpScene.Separate, Words: "new add create another pieces separate split multiple several format own different mix freeform standing vertical"),
                new HelpTopic("Hide or remove an overlay", new[]
                {
                    "Right-click the overlay and choose **Hide overlay 2**, or whichever number it has. It disappears and its position is saved.",
                    "To bring it back, right-click another overlay, or the KelVolt icon {i:app} in the system tray, and choose **Show overlay 2**.",
                    "To take it out of the layout, right-click it and choose **Remove overlay 2**. Its readings go with it, so KelVolt asks first.",
                }, "**Undo** in the box that follows puts a removed overlay back. Tick **Do not ask again** to skip that question; **Tips and questions** in the **Controls** menu brings it back. **Hide** and **Remove** are also at the top of the menu of an overlay. A hidden overlay shows faintly while its own menu is open. The last one on screen stays on; **Hide all overlays** hides that one too. With **On-screen alerts** on, the readings of a hidden overlay can still set off an alert.", Scene: HelpScene.Hide, Words: "delete dismiss close show again bring back missing gone"),
                new HelpTopic("Sort, rename or delete your overlays", new[]
                {
                    "Open the **Overlays** menu. **Your overlays** shows each overlay as a tile.",
                    "Drag a tile to where you want it; Esc cancels. Or click a tile and press Alt with an arrow key.",
                    "Click an overlay. The buttons above the tiles have **Rename** {i:pencil}, **Duplicate** {i:copy} and **Delete** {i:bin} for it.",
                }, "The right-click and tray menus follow the same order. **Delete** asks first. When asked to save before changing overlays, tick **Do not ask again** and click **Yes**, and KelVolt saves for you from then on; **Tips and questions** in the **Controls** menu brings the question back. The game of an overlay is written under its name; when the overlay is named after the game, only the file name shows.", SettingsPage.Overlays, HelpScene.Order, Words: "order move drag copy remove list save layout tile"),
            }),
            new HelpSection("Games", new[]
            {
                new HelpTopic("Give each game its own overlay", new[]
                {
                    "Open the **Overlays** menu.",
                    "Click the overlay for your game, then **Game \u25BE**. Start your game first, and choose it in the list.",
                    "Under **With your games**, pick what happens. The small pictures show it.",
                    "To choose the overlay you see when no game is on, pick **Change overlay with the game**, click that overlay, then **Make everyday** (the house {i:house}).",
                    "Click **Save and deploy**, or **Save** to keep your choice without showing the overlay.",
                }, "Play in **Borderless** or **Windowed fullscreen**: overlays cannot show over a game in exclusive fullscreen. A game that is not in the list can be selected with **Browse for the game\u2026**, and **No game** removes it. Two games with the same file name are differentiated by their folder names, so choose the game again after moving or reinstalling it. An overlay that you show, hide or pick by hand stays that way until a game starts or closes; with **Show only while I am in the game**, overlays re-appear when you switch into or disappear when out of the game. An overlay you hid by hand stays hidden. With **On-screen alerts** on, a hidden overlay can still set off an alert.", SettingsPage.Overlays, HelpScene.Games, Words: "games per game automatic switch profile hide show only while playing alt tab desktop everyday wow save folder"),
                new HelpTopic("Use several overlays for one game", new[]
                {
                    "Open the **Overlays** menu, click an overlay and choose its game under **Game \u25BE**.",
                    "Click another overlay and choose the same game. The one the game opens keeps its yellow label with \u25B6; this one gets a grey label.",
                    "To have the game open this one instead, click **Use in game** (the play button {i:play}). Then click **Save and deploy**.",
                    "While you play, press {next} to go to the next one, or right-click the overlay and pick under **Layout**.",
                }, "Unless you chose **All my overlays** for the key, {next} cycles through that game's overlays only. It shows the name beside the overlay for a moment. The KelVolt icon {i:app} in the system tray has **Layout** too. An overlay you pick by hand stays until a game starts or closes.", SettingsPage.Overlays, HelpScene.Share, Words: "games same game switch two multiple profile healer raid tray next hotkey shortcut"),
            }),
            new HelpSection("Alarms and alerts", new[]
            {
                new HelpTopic("On-screen alerts only", new[]
                {
                    "Open the **Alarms and alerts** menu and switch on **On-screen alerts**.",
                    "Check the Warning values under **Readings in on-screen alerts** and click **Done**. The overlay hides, and a bell {i:bell} appears in the top left corner of your screen.",
                    "An alert appears {delay}, and stays for {stay} after the reading is back to normal.",
                    "Click the bell {i:bell} to see the whole overlay for {peek}, or press {show} to keep it up.",
                }, "**Add a reading** monitors another reading. **As in layout** beside a reading changes how its alert looks, and **Timing** changes the intervals. The overlay stays on screen while your cursor is on it.",
                    SettingsPage.Alerts, HelpScene.Alerts, Words: "warning hide notify too hot"),
                new HelpTopic("Make a reading pulsate when it is in warning or critical", new[]
                {
                    "Right-click the reading on the overlay and choose the first line of the menu, in this example, it's **GPU Core Temp settings**.",
                    "Under the reading's alarm, such as **GPU Core Temp Alarm**, switch on the **Alarm** switch. Past its Warning value the tile pulsates in yellow, or the number on a bar or in text, and past its Critical value, it pulsates in red twice as fast.",
                    "Click **Timing** to change how long it waits, pulsates and rests. The round arrow {i:reset} beside it resets to the global setting again.",
                }, "The **Alarms and alerts** menu has the times for every reading, and **All on** and **All off**. The pins have their alarm on from the start. While it rests, it keeps its colour until the reading is back to normal. With **On-screen alerts** on, the readings it watches pulsate instead.", SettingsPage.Alerts, Scene: HelpScene.Pulse, Words: "pulse alarm warning blink flash hot yellow red", Lesson: Lesson.SetAlarm),
                new HelpTopic("Hear a sound when alarms go off", new[]
                {
                    "Open the **Alarms and alerts** menu.",
                    "Beside **Alarm sound**, pick **Glass chime**, **Wooden tap** or **Soft pulse**. You hear the Warning sound and then the Critical one.",
                    "Drag **Volume** until it is right for your speakers or headphones, best tested with a game running.",
                }, "The reading that sets it off pulsates, and the top of the **Alarms and alerts** menu names it under **Going off now**. It repeats until the reading is back to normal, with one sound for Warning and another for Critical. Click **Repeat** below **Volume** to set how often each repeats; let go of a slider to hear it. It goes with the alarms, or with **On-screen alerts** when those are on. A hidden overlay is silent. **Off** switches it off.", SettingsPage.Alerts, HelpScene.Sound, Words: "sound alarm volume loud quiet mute beep chime noise audio"),
            }),
            new HelpSection("Fix a problem", new[]
            {
                new HelpTopic("It says “No pin source”", new[]
                {
                    "Check that the USB cable is firmly connected to the WireView.",
                    "Try another USB port or cable.",
                    "Unplug the cable, wait a few seconds and plug it back in.",
                }, "Some graphics cards have pin sensors of their own: open the **Controls** menu and click **Which cards work?** under **Where readings come from**. Neither? Total Power, Total Current and Average Voltage can come from GPU-Z, HWiNFO64 or AIDA64: pick yours beside **GPU tool** in the same place, where there is also a download link for each. “Unsupported device” means it is not a WireView this app knows.", Page: SettingsPage.Controls, Words: "WVP2 not detected USB connected"),
                new HelpTopic("I can't see the overlay", new[]
                {
                    "Press {show}, or click the KelVolt icon {i:app} in the system tray.",
                    "Only missing in a game? Set the game to **Borderless** or **Windowed fullscreen**.",
                    "Still missing? Right-click the KelVolt icon {i:app} in the system tray and choose **Reset position and size**.",
                }, "If on-screen alerts are on, the overlay stays hidden until a watched reading needs attention. Click the bell {i:bell} in the corner of the screen to see it."),
                new HelpTopic("I can't click or move the overlay", new[]
                {
                    "A solid red padlock {i:locked} means it is locked: clicks do not affect the overlay.",
                    "Click the padlock {i:padlock} in the title bar, or press {lock}.",
                }, "While the menu of an overlay is open, dragging one of its tiles moves only that tile. Drag **Move** {i:move} in the title bar to move the overlay.", Scene: HelpScene.Lock, Frames: new[] { 1, 2 }, Words: "stuck drag"),
                new HelpTopic("It uses a lot of my processor", new[]
                {
                    "Look at the bottom left of this window. It shows how much processor and memory this app uses right now.",
                    "Open the **Appearance** menu and set **Graph motion** to **Balanced** or **Off**. Moving graphs are most of the work.",
                    "Show fewer graphs: click the overlay's settings button {i:settings}, then a tile, and pick a **Design** without one.",
                }, "With **Off**, the graphs still update each time a new reading arrives.", SettingsPage.Appearance, Words: "CPU slow performance"),
                new HelpTopic("FPS shows no number", new[]
                {
                    "Mouse over the overlay, click its settings button {i:settings} and then **Readings**. If FPS needs setting up, a yellow card at the top of the list says so.",
                    "Click **Set up FPS** (it is on the Bar too), and say yes when Windows asks.",
                    "Sign out of Windows and back in once.",
                    "Start a game. FPS only shows while something is drawing on screen.",
                }, "No yellow card? Check that **FPS** is under **On this overlay** in the same menu. To take the permission back, click **Undo FPS setup** in the **Controls** menu in Settings.", Readings: true),
                new HelpTopic("GPU Hotspot Temp shows no number", new[]
                {
                    "On an AMD card it comes from the driver and needs nothing else.",
                    "On other cards it comes from another program. Start **GPU-Z**, **HWiNFO64** or **AIDA64** and leave it running.",
                    "In HWiNFO64, switch on **Shared Memory Support**. In AIDA64, switch on shared memory.",
                    "Open the **Controls** menu. Under **Where readings come from**, pick the program you use beside **GPU tool**.",
                }, Page: SettingsPage.Controls),
            }),
        };
    }
}
