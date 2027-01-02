using System.Collections.Generic;
using System.Linq;

namespace Wv2Overlay.Ui
{
    /// <summary>A question under a topic's steps. Link names the option its "Show me" link goes to, on Page; both are left out when there is nothing to change.</summary>
    public sealed record HelpPoint(string Question, string Answer, string Link = "", SettingsPage? Page = null);

    /// <summary>
    /// One topic of the guide: its steps in order, and the settings page it is about, or the readings in the menu of an overlay. Scene is the moving picture above the steps;
    /// Frames says which frame of it each step shows, when that is not simply the first for the first and so on. Words are what else somebody may search for.
    /// Under the steps, Must is what everybody needs to know, and Points are the questions that open on a click.
    /// </summary>
    public sealed record HelpTopic(string Title, string[] Steps, SettingsPage? Page = null, HelpScene Scene = HelpScene.None, int[]? Frames = null, string Words = "", bool Readings = false, Lesson? Lesson = null, string Must = "", HelpPoint[]? Points = null)
    {
        /// <summary>The questions under the steps.</summary>
        public HelpPoint[] Points { get; init; } = Points ?? System.Array.Empty<HelpPoint>();

        /// <summary>Every text of the topic: its steps, then what stands under them.</summary>
        public IEnumerable<string> Texts => Steps.Append(Must).Concat(Points.SelectMany(p => new[] { p.Question, p.Answer }));

        public int FrameOf(int step) => Frames?[step] ?? step;

        /// <summary>True when every word typed is somewhere in the topic, also as the start or the middle of a longer one.</summary>
        public bool Matches(string search)
        {
            string all = InlineText.Plain(string.Join(" ", Texts.Append(Title).Append(Words)));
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

    /// <summary>The text of the Help page. **Double stars** mark what is written on screen; {show}, {lock}, {next}, {pieces} and {settings} become the hotkeys, and {close}, {delay}, {stay} and
    /// {peek} the times set in Settings (<see cref="HelpTimes"/>).</summary>
    public static class HelpGuide
    {
        public static IReadOnlyList<HelpSection> Sections { get; } = new[]
        {
            new HelpSection("Getting started", new[]
            {
                new HelpTopic("Set up the overlay for the first time", new[]
                {
                    "At the first start, click **Create overlay**, name it and switch on the readings you want. **Load overlay** has ready-made ones.",
                    "Click **Save and show**, then drag the overlay to where you want it. Drag an edge or corner to resize it.",
                    "Lock it before you play: click the padlock {i:padlock}, or press {lock}.",
                }, Scene: HelpScene.Start, Words: "begin preset move startup sign in", Must: "In your game, choose **Borderless** or **Windowed fullscreen**. The overlay can't show over exclusive fullscreen.", Points: new HelpPoint[]
                {
                    new("Can it be ready every time I start my PC?",
                        "Switch on **Start with Windows** in **Controls**.", "Start with Windows", SettingsPage.Controls),
                }),
                new HelpTopic("Create a new overlay", new[]
                {
                    "Open the **Overlays** menu and click **+ Create overlay**.",
                    "Click a ready-made overlay, or **Empty** to choose your own readings.",
                    "For **Empty**, type a name and press Enter. If left empty, it defaults to “My overlay #1”, then #2 and so on. Pressing Esc cancels.",
                    "Click **Save and show** to put the overlay on screen. **Save** keeps it without showing it, and **Undo** drops your changes.",
                }, Page: SettingsPage.Overlays, Scene: HelpScene.Preset, Words: "preset template gamer top left right screen border pins new begin add name save ready-made layout start", Points: new HelpPoint[]
                {
                    new("Where does my new overlay go?",
                        "To the end of the list including overlay copies as well.", "Your overlays", SettingsPage.Overlays),
                    new("Can I name the new overlay like how I did when I launched KelVolt for the first time?",
                        "In **Controls**, switch on **Show the name screen for a new overlay**. **Do not show again** on that screen switches it off.", "Show the name screen for a new overlay", SettingsPage.Controls),
                    new("What does 12VHPWR Pins reading need?",
                        "A WireView Pro 2, or a supported graphics card with pin sensors.", "Which cards work?", SettingsPage.Controls),
                    new("Where does my overlay appear?",
                        "Where you last put it. Off screen or lost? Right-click the tray icon and choose **Reset position and size**."),
                }),
                new HelpTopic("Lock the overlay in place", new[]
                {
                    "Click the padlock {i:padlock} in the title bar, or press {lock}.",
                    "It turns solid red {i:locked}. The overlay is locked in place and cannot be moved to protect you from accidentally dragging it away while gaming.",
                    "Click it again to unlock.",
                },
                    SettingsPage.Controls, HelpScene.Lock, Words: "unlock click-through mouse", Lesson: Lesson.Lock, Points: new HelpPoint[]
                {
                    new("Can I still use the controls in the title bar while locked?",
                        "Yes. The buttons in the title bar work while the overlay is locked."),
                    new("Can it lock by itself when I finish?",
                        "Choose what happens with **When I click Done** in **Controls**.", "When I click Done", SettingsPage.Controls),
                }),
                new HelpTopic("What the buttons in the title bar do", new[]
                {
                    "**X** {i:x} closes the app. The first click turns it red, and a second click within {close} closes it.",
                    "**Bell** {i:bell} turns on-screen alerts on or off. It is yellow when on. Once on, move the mouse away: the overlay stays while the bell counts down, then hides.",
                    "**Eye** {i:eye} hides the overlay. Click the small eye {i:eye} in the corner of the screen to bring it back.",
                    "**Padlock** {i:padlock} locks or unlocks the overlay. It is solid red {i:locked} when locked.",
                }, Scene: HelpScene.Buttons, Words: "icons close quit exit hide", Points: new HelpPoint[]
                {
                    new("I can't see the title bar",
                        "Rest the cursor on the overlay for a short while."),
                    new("Can I change the time for the second click on X?",
                        "Use **Second click on X within** in **Controls**.", "Second click on X within", SettingsPage.Controls),
                }),
                new HelpTopic("Keyboard shortcuts", new[]
                {
                    "Press {show} to show or hide the overlay. A short note beside it says what a shortcut did.",
                    "Press {lock} to lock or unlock it.",
                    "Press {next} to switch to the next overlay. Its name and place, such as “2 of 2”, show beside it for a moment.",
                    "Press {pieces} to hide or show one overlay, by its number.",
                    "Press {settings} to open Settings. Press it again to minimize the window.",
                    "Press Ctrl+Alt+PageUp or PageDown to change the background opacity; add Shift for the tiles. With an overlay's menu open, this and Ctrl+Alt+T change only that one.",
                    "Press Ctrl+Alt+Shift+M for the alarm sound, Ctrl+Alt+W for on-screen alerts, or Ctrl+Alt+T for Tiles, Bar or Text line.",
                    "To use other keys, open the **Controls** menu, click a hotkey, and enter your preferred combination. The switch beside it turns it off.",
                }, Page: SettingsPage.Controls, Scene: HelpScene.Keys, Words: "hotkey shortcut keys next switch overlay settings minimize hide one number", Points: new HelpPoint[]
                {
                    new("Do the shortcut keys work in a game?",
                        "Yes. You can change them in **Controls**.", "Hotkeys", SettingsPage.Controls),
                    new("Which overlays does {next} go to?",
                        "In a game: it cycles through that game's overlays. If the game has only one, it cycles between that one and your other non-game overlays. On the desktop: it cycles through your non-game overlays.", "The shortcut cycles through", SettingsPage.Controls),
                    new("Can it go through all of them?",
                        "In **Controls**, select **All my overlays** beside **The shortcut cycles through**. To jump straight to one, right-click and select it under **Your overlays**.", "The shortcut cycles through", SettingsPage.Controls),
                }),
                new HelpTopic("Update to a new version of KelVolt", new[]
                {
                    "Open the **About** menu and click **Check for updates**.",
                    "If there is one, you see what is new in it. Click **Open the download page** to get it with your browser.",
                }, Page: SettingsPage.About, Words: "update download", Points: new HelpPoint[]
                {
                    new("Can I stop it checking at startup?",
                        "Use **Tell me about updates when the app starts** in **About**.", "Tell me about updates when the app starts", SettingsPage.About),
                }),
            }),
            new HelpSection("Tiles and readings", new[]
            {
                new HelpTopic("Move and resize tiles", new[]
                {
                    "Mouse over the overlay and click its settings button {i:settings} beside it.",
                    "Drag a tile. Drag it further away from the overlay and it creates a new one.",
                    "Click a tile to open its menu. Under **Look** you select its size and design.",
                    "The same menu adjusts its opacity.",
                    "Click **Done**, or **Undo** to revert changes since the menu opened.",
                }, Scene: HelpScene.Tiles, Words: "bigger smaller size order arrange", Points: new HelpPoint[]
                {
                    new("Why can I only move some tiles?",
                        "Only the tiles whose overlay menu is open can be moved."),
                    new("Can I put tiles anywhere?",
                        "Under **Arrangement**, choose **Freeform**."),
                    new("How do I resize a tile?",
                        "In **Freeform**, drag its edge or corner. In **Grid**, drag its corner to make it Small, Medium or Large."),
                }),
                new HelpTopic("Choose readings", new[]
                {
                    "Mouse over the overlay, click its settings button {i:settings} beside it and then **Readings**.",
                    "**On this overlay** lists the readings that are displayed. Switch one off to remove it. To add one, open a category below and switch the reading on.",
                    "Click **Done**, or **Undo** to revert changes since the menu opened.",
                },
                    Scene: HelpScene.Readings, Words: "add remove show sensor list", Readings: true, Lesson: Lesson.AddReading, Points: new HelpPoint[]
                {
                    new("Is there a quicker way to the list?",
                        "Right-click the overlay, or the tray icon {i:app}, and choose **Readings…**."),
                    new("What if I have several overlays?",
                        "Each has its own list. Switching on a reading that is in another overlay moves it here."),
                    new("Stop the box after I remove a reading",
                        "Tick **Do not ask again** in it and click **OK**. **Tips and questions** in **Controls** brings it back.", "Tips and questions", SettingsPage.Controls),
                }),
                new HelpTopic("Change how a reading looks", new[]
                {
                    "Mouse over the overlay and click its settings button {i:settings} beside it.",
                    "Click a reading on the overlay. Its menu opens.",
                    "**Look** has its name, size, design and colour, **Opacity** how much you see through it, and its alarm, such as **GPU Temp Alarm**, the **Alarm** switch and its **Warning** and **Critical** values.",
                    "Click **Done** to close the menu, or **Undo** to revert changes since it opened.",
                }, Scene: HelpScene.Looks, Words: "rename", Lesson: Lesson.ChangeReading, Points: new HelpPoint[]
                {
                    new("Can I move a reading to another overlay?",
                        "Use the numbers beside **Overlay**, or right-click its tile and choose **Move to its own overlay**."),
                    new("Is there another way to its menu?",
                        "While Settings is on **Overlays**, just click the reading. Or right-click it and choose the first line of the menu, such as **GPU Temp settings**."),
                    new("Does a new name show everywhere?",
                        "Names belong to the overlay, and the bar shows only new names of the probes."),
                }),
                new HelpTopic("Colours and limits", new[]
                {
                    "Click the overlay's settings button {i:settings}, then **Readings**, and click the reading's own settings button {i:wrench} beside one that is on, or its name.",
                    "Select its colour.",
                    "Under the reading's alarm, such as **GPU Temp Alarm**, for **Warning** and **Critical**, type the value where each starts.",
                },
                    Scene: HelpScene.Colours, Words: "color red yellow", Readings: true, Points: new HelpPoint[]
                {
                    new("Do I need to save?",
                        "No. Changes save right away."),
                    new("Do limits apply to all my overlays?",
                        "Yes, **Warning** and **Critical** values apply to every overlay. **Tiles**, **Bar** and **Text line** each keep their own colours."),
                    new("Can I get the default colours back?",
                        "**Reset to default** brings back the original colours."),
                }),
                new HelpTopic("Adjust overlay opacity", new[]
                {
                    "Open the **Appearance** menu.",
                    "Drag **Background opacity** for the overlay's background and title bar, or **Tile opacity** for the tiles on it. These are global: for every overlay and tile without its own.",
                    "Switch on **Fade all text and bars** to fade everything.",
                },
                    SettingsPage.Appearance, HelpScene.SeeThrough, Words: "opacity transparent global individual own", Points: new HelpPoint[]
                {
                    new("Can one tile be different?",
                        "Click the overlay's settings button {i:settings}, click the tile, then drag **This tile** under **Opacity**. The round arrow {i:reset} puts it back to the global setting."),
                    new("Can each overlay be different?",
                        "Click the overlay's settings button {i:settings} beside it."),
                    new("Why is a tile still solid?",
                        "A tile keeps its opacity past its limits, unless its **Alarm** is on."),
                }),
                new HelpTopic("Arrange the bar", new[]
                {
                    "Mouse over the overlay and click its settings button {i:settings} beside it. Beside **Show as**, select **Bar**.",
                    "On the overlay, drag a group by its name. A blue line shows where it goes: beside another group, or above or below it. A reading moves the same way, inside its own group.",
                    "Under **Groups on the bar** in the menu, use the switch beside a group to turn all of it off or on.",
                    "Click its coloured square {i:square} for another colour, or **Change** to choose its readings.",
                    "Click **Done**, or **Undo** to revert changes since the menu opened.",
                },
                    Scene: HelpScene.Bar, Words: "order colour group", Points: new HelpPoint[]
                {
                    new("Can I split the bar overlay?",
                        "Drag a reading group away to make a new overlay, or onto another overlay to add it there."),
                    new("Can I change the order inside a group?",
                        "Click **Change**, then **Set order**, and click the readings one after another."),
                    new("Can I undo my order?",
                        "**Reset to default** puts it back."),
                }),
            }),
            new HelpSection("Your overlays", new[]
            {
                new HelpTopic("Change one overlay", new[]
                {
                    "Mouse over the overlay and click its settings button {i:settings} beside it, or right-click it and choose **Overlay 2 settings**, or whichever number it has.",
                    "Change **Background opacity**, **Show as** or **Arrangement** for the currently selected overlay.",
                    "Drag its tiles on the overlay to put them where you want them. Drag a tile past the side of a grid and the grid grows. Drag it further away and it creates a new overlay.",
                    "Click **Readings** and switch on the ones you want. A reading that is in another overlay moves here.",
                    "Click **Done**, or **Undo** to revert changes since the menu opened.",
                }, Scene: HelpScene.One, Words: "wrench settings button menu wider larger grow shrink side add reading move number tick bar grid row column", Must: "To change every overlay at once, use the **Appearance** menu in Settings.", Points: new HelpPoint[]
                {
                    new("It asks \"Switch to Column?\"",
                        "That happens when tiles are moved to the left or right edge of the screen. Move them away and they go back. **Do not ask again** keeps your answer."),
                    new("Can I change that answer later?",
                        "Use **At a side of the screen** under **Controls** in Settings.", "At a side of the screen", SettingsPage.Controls),
                }),
                new HelpTopic("Split into several overlays, or combine them", new[]
                {
                    "Mouse over the overlay and click its settings button {i:settings} beside it.",
                    "On the overlay, drag a tile elsewhere on your screen and let go. It creates a new overlay.",
                    "Drag more tiles onto the new one. To bring a tile back, drag it back. While the menu is open, the tiles of every overlay can be dragged.",
                    "Drag **Move** {i:move} in the title bar to put that overlay where you want it. Drag an edge or corner to resize it.",
                    "Click **Done**, or **Undo** to revert changes since the menu opened.",
                }, Scene: HelpScene.Separate, Words: "new add create another pieces separate split multiple several format own different mix freeform standing vertical", Points: new HelpPoint[]
                {
                    new("Is there a button for a new overlay?",
                        "Click **New overlay** at the top of the menu, or in the right-click menu, and switch on the readings you want."),
                    new("How many can I have?",
                        "Up to four at a time."),
                    new("How do I combine two?",
                        "Drop one on the other by its **Move** {i:move} handle and click **Combine**. **Undo** in the box that follows separates them."),
                }),
                new HelpTopic("Hide or remove an overlay", new[]
                {
                    "Right-click the overlay and choose **Hide overlay 2**, or whichever number it has. It disappears and its position is saved.",
                    "To bring it back, right-click another overlay, or the KelVolt icon {i:app} in the system tray, and choose **Show overlay 2**.",
                    "To remove it, right-click it and choose **Remove overlay 2**. Its readings go with it, so KelVolt asks first.",
                }, Scene: HelpScene.Hide, Words: "delete dismiss close show again bring back missing gone", Points: new HelpPoint[]
                {
                    new("I removed one by mistake",
                        "Click **Undo** in the box that follows."),
                    new("Stop asking before it removes",
                        "Tick **Do not ask again**. **Tips and questions** in **Controls** brings the question back.", "Tips and questions", SettingsPage.Controls),
                    new("Is there another way to do this?",
                        "{pieces} hides or shows one. **Hide** and **Remove** are at the top of the overlay's menu, and the bin {i:bin} beside the overlay removes it. The eye {i:eye} in the title bar, or {show}, hides everything."),
                    new("I can't hide the last overlay",
                        "Press {show}, or choose **Hide all overlays**."),
                    new("Can a hidden overlay still warn me?",
                        "Yes, with **On-screen alerts** on: click the bell {i:bell} in the title bar, or choose it in the right-click menu.", "On-screen alerts", SettingsPage.Alerts),
                }),
                new HelpTopic("Sort, rename or delete your overlays", new[]
                {
                    "Open the **Overlays** menu. **Your overlays** shows each overlay as a tile.",
                    "Drag a tile to where you want it; Esc cancels. Or click a tile and press Alt with an arrow key.",
                    "Click an overlay. The buttons above the tiles have **Rename** {i:pencil}, **Duplicate** {i:copy} and **Delete** {i:bin} for it.",
                }, Page: SettingsPage.Overlays, Scene: HelpScene.Order, Words: "order move drag copy remove list save layout tile", Points: new HelpPoint[]
                {
                    new("Will Delete ask me first?",
                        "Yes."),
                    new("Stop asking me to save",
                        "When asked, tick **Do not ask again** and click **Save**. **Tips and questions** in **Controls** brings the question back.", "Tips and questions", SettingsPage.Controls),
                    new("Why do some overlays show only a file name underneath?",
                        "That line is the overlay's game. When the overlay is already named after the game, only the file name shows."),
                }),
            }),
            new HelpSection("Games", new[]
            {
                new HelpTopic("Give each game its own overlay", new[]
                {
                    "Open the **Overlays** menu.",
                    "Click the overlay for your game, then **Assign games**. Tick your games and click **Continue**. A new overlay takes the game's name, and pointing at its tile lists its games.",
                    "Under **Game overlay behaviour**, select what happens. The small pictures show it.",
                    "To choose the overlay you see when no game is on, select **Automatically switch overlays**, click that overlay, then **Set as desktop overlay** (the house {i:house}).",
                    "Click **Save and show**, or **Save** to keep your choice without showing the overlay.",
                }, Page: SettingsPage.Overlays, Scene: HelpScene.Games, Words: "games per game automatic switch profile hide show only while playing alt tab desktop everyday wow save folder", Must: "Play in **Borderless** or **Windowed fullscreen**. Overlays can't show over exclusive fullscreen.", Points: new HelpPoint[]
                {
                    new("My game isn't in the list",
                        "The list has your installed games, the programs now running and those that have filled the screen while KelVolt was running. So play your game once, and it stays in the list after you quit it. If it doesn't, or Windows does not let KelVolt see where it runs from, use **Browse…**. The ✕ beside a program takes it out of the list; **Removed** at the bottom shows those, each with **Restore**. Untick a game to take it off the overlay.", "Game", SettingsPage.Overlays),
                    new("I moved or reinstalled a game",
                        "Tick it again. Two games with the same file name are told apart by their folders.", "Game", SettingsPage.Overlays),
                    new("I showed or hid an overlay myself",
                        "It stays that way until a game starts or closes. {show} shows or hides, and {next} goes to the next one."),
                    new("What happens when I Alt+Tab?",
                        "With **Show only when the game is active**, the overlay goes when you leave and comes back when you return. One you hid stays hidden.", "Game overlay behaviour", SettingsPage.Overlays),
                    new("Can a hidden overlay still warn me?",
                        "Yes, with **On-screen alerts** on: click the bell {i:bell} in the title bar, or choose it in the right-click menu.", "On-screen alerts", SettingsPage.Alerts),
                }),
                new HelpTopic("Use several overlays for one game", new[]
                {
                    "Open the **Overlays** menu, click an overlay, then **Assign games** and tick its game.",
                    "Click another overlay and tick the same game. The one the game opens keeps its yellow label with \u25B6; this one gets a grey label.",
                    "To have the game open this one instead, click **Set as default game overlay** (the play button {i:play}). Then click **Save and show**.",
                    "While you play, press {next} to go to the next one, or right-click the overlay and select one under **Your overlays**.",
                }, Page: SettingsPage.Overlays, Scene: HelpScene.Share, Words: "games same game switch two multiple profile healer raid tray next hotkey shortcut", Points: new HelpPoint[]
                {
                    new("Which overlays does {next} go to?",
                        "That game's only, unless you chose **All my overlays** for the key. It shows the name beside the overlay for a moment.", "The shortcut cycles through", SettingsPage.Controls),
                    new("Can I select one without the keys?",
                        "The tray icon {i:app} has **Your overlays** too."),
                    new("Can I stop a game using one of them?",
                        "Yes. Click it in **Overlays**, then **Turn off**, the power button. Its tiles and games stay. No game opens it until you turn it on again, and no other overlay takes its place."),
                    new("Will the game switch back?",
                        "An overlay you select by hand stays until a game starts or closes."),
                }),
            }),
            new HelpSection("Alarms and alerts", new[]
            {
                new HelpTopic("On-screen alerts only", new[]
                {
                    "Open the **Alarms and alerts** menu and switch on **On-screen alerts**.",
                    "Check the Warning values under **Readings with an alarm** and click **Done**. The overlay hides, and a bell {i:bell} appears in the top left corner of your screen.",
                    "An alert appears {delay}, and stays for {stay} after the reading is back to normal.",
                    "Click the bell {i:bell} to see the whole overlay for {peek}, or press {show} to keep it up.",
                },
                    SettingsPage.Alerts, HelpScene.Alerts, Words: "warning hide notify too hot", Points: new HelpPoint[]
                {
                    new("Can I create an alert/alarm for another reading?",
                        "Use **Add a reading**.", "Readings with an alarm", SettingsPage.Alerts),
                    new("Can I change how an alert looks or how long it stays?",
                        "**As in overlay** beside a reading changes the look, and **Timing** changes the times.", "Timing", SettingsPage.Alerts),
                    new("Why is the overlay not hiding?",
                        "It stays on screen while your cursor is on it."),
                }),
                new HelpTopic("Make a reading pulsate when it is in warning or critical", new[]
                {
                    "Mouse over the overlay and click its settings button {i:settings} beside it.",
                    "Click a reading on the overlay, in this example **GPU Temp**.",
                    "Under the reading's alarm, such as **GPU Temp Alarm**, switch on the **Alarm** switch. Past its Warning value the tile pulsates in yellow, or the number on a bar or in text, and past its Critical value, it pulsates in red twice as fast.",
                    "Click **Timing** to change how long it waits, pulsates and rests. The round arrow {i:reset} beside it resets to the global setting again.",
                }, Page: SettingsPage.Alerts, Scene: HelpScene.Pulse, Words: "pulse alarm warning blink flash hot yellow red", Lesson: Lesson.SetAlarm, Points: new HelpPoint[]
                {
                    new("Can I set it for every reading at once?",
                        "**Alarms and alerts** has the times for every reading, and **All on** and **All off**.", "All on", SettingsPage.Alerts),
                    new("Which readings have it on already?",
                        "The pins, GPU Hotspot Temp and GPU Memory Temp."),
                    new("Why is it still coloured while it rests?",
                        "It keeps its colour until the reading goes back to normal."),
                    new("What changes with On-screen alerts on?",
                        "A reading with its alarm on pops up only when it is past its limits.", "On-screen alerts", SettingsPage.Alerts),
                }),
                new HelpTopic("Hear a sound when alarms go off", new[]
                {
                    "Open the **Alarms and alerts** menu.",
                    "Beside **Alarm sound**, select **Glass chime**, **Wooden tap** or **Soft pulse**. You hear the Warning sound and then the Critical one.",
                    "Drag **Volume** until it is right for your speakers or headphones, best tested with a game running.",
                }, Page: SettingsPage.Alerts, Scene: HelpScene.Sound, Words: "sound alarm volume loud quiet mute beep chime noise audio", Points: new HelpPoint[]
                {
                    new("Which reading is making the sound?",
                        "The readings that pulsate. **Alarms and alerts** names them under **Going off now**.", "Going off now", SettingsPage.Alerts),
                    new("How often does it repeat?",
                        "Until the reading is back to normal, with one sound for Warning and another for Critical. Set the pace with **Repeat**, below **Volume**; let go of a slider to hear it.", "Repeat", SettingsPage.Alerts),
                    new("Why don't I hear anything?",
                        "A hidden overlay is silent: {show} brings it back. With **On-screen alerts** on, the sound follows the alerts. Check **Volume** too.", "Volume", SettingsPage.Alerts),
                    new("How do I switch it off?",
                        "Select **Off**.", "Alarm sound", SettingsPage.Alerts),
                }),
            }),
            new HelpSection("Fix a problem", new[]
            {
                new HelpTopic("It says “No pin source”", new[]
                {
                    "Check that the USB cable is firmly connected to the WireView.",
                    "Try another USB port or cable.",
                    "Unplug the cable, wait a few seconds and plug it back in.",
                }, Page: SettingsPage.Controls, Words: "WVP2 not detected USB connected", Points: new HelpPoint[]
                {
                    new("I have no WireView Pro 2. Can I use my graphics card?",
                        "Only supported cards that have pin sensors of their own.", "Which cards work?", SettingsPage.Controls),
                    new("My card has no pin sensors either",
                        "Total Power, Total Current and Average Voltage can come from HWiNFO64, AIDA64 or GPU-Z. Leave one running; there is nothing to select. Under **Where readings come from** there is a download link for each.", "Download links", SettingsPage.Controls),
                    new("What does “Unsupported device” mean?",
                        "It is not a WireView this app knows."),
                }),
                new HelpTopic("I can't see the overlay", new[]
                {
                    "Press {show}, or click the KelVolt icon {i:app} in the system tray.",
                    "Only missing in a game? Set the game to **Borderless** or **Windowed fullscreen**.",
                    "Still missing? Right-click the KelVolt icon {i:app} in the system tray and choose **Reset position and size**.",
                }, Points: new HelpPoint[]
                {
                    new("I have on-screen alerts on",
                        "Then the overlay stays hidden until a reading with its alarm on needs attention. Click the bell {i:bell} in the corner of the screen to see it.", "On-screen alerts", SettingsPage.Alerts),
                }),
                new HelpTopic("I can't click or move the overlay", new[]
                {
                    "A solid red padlock {i:locked} means it is locked: clicks do not affect the overlay.",
                    "Click the padlock {i:padlock} in the title bar, or press {lock}.",
                }, Scene: HelpScene.Lock, Frames: new[] { 1, 2 }, Words: "stuck drag", Points: new HelpPoint[]
                {
                    new("Only one tile moves when I drag",
                        "The menu of the overlay is open. Drag **Move** {i:move} in the title bar to move the whole overlay."),
                }),
                new HelpTopic("It uses a lot of my CPU", new[]
                {
                    "Look at the bottom left of this window. It shows how much CPU and memory this app uses right now.",
                    "Open the **Appearance** menu and set **Graph motion** to **Balanced** or **Off**. Moving graphs are most of the work.",
                    "Show fewer graphs: click the overlay's settings button {i:settings}, then a tile, and select a **Design** without one.",
                }, Page: SettingsPage.Appearance, Words: "CPU slow performance", Points: new HelpPoint[]
                {
                    new("With Off, do graphs still update?",
                        "Yes, each time a new reading arrives.", "Graph motion", SettingsPage.Appearance),
                }),
                new HelpTopic("FPS shows no number", new[]
                {
                    "Mouse over the overlay, click its settings button {i:settings} and then **Readings**. If FPS needs setting up, a yellow card at the top of the list says so.",
                    "Click **Set up FPS** (it is on the Bar too), and say yes when Windows asks.",
                    "Sign out of Windows and back in once.",
                    "Start a game. FPS only shows while something is drawing on screen.",
                }, Readings: true, Points: new HelpPoint[]
                {
                    new("There is no yellow card",
                        "Check that **FPS** is under **On this overlay** in the same menu."),
                    new("How do I take the permission back?",
                        "Click **Undo FPS setup** in **Controls**.", "Undo FPS setup", SettingsPage.Controls),
                }),
                new HelpTopic("GPU Hotspot Temp shows no number", new[]
                {
                    "On an AMD card it comes from the driver and needs nothing else.",
                    "On other cards it comes from another program. Start **HWiNFO64**, **AIDA64** or **GPU-Z** and leave it running.",
                    "In HWiNFO64, switch on **Shared Memory Support**. In AIDA64, switch on shared memory.",
                    "There is nothing to select: the tile takes the first of the three that has it, and says which.",
                }, Page: SettingsPage.Controls),
                new HelpTopic("CPU Temp shows no number", new[]
                {
                    "It comes from another program. Start **HWiNFO64**, **AIDA64**, **MSI Afterburner** or **GPU-Z** and leave it running.",
                    "In HWiNFO64, switch on **Shared Memory Support**. In AIDA64, share **CPU Package**. In Afterburner, open **Settings**, then **Monitoring**, and tick **CPU temperature**.",
                    "There is nothing to select: the tile takes the first of them that has it, in that order, and says which.",
                    "No program yet? Open the **Controls** menu. Under **Where readings come from** there are download links.",
                }, Page: SettingsPage.Controls, Words: "processor package temperature"),
            }),
        };
    }
}
