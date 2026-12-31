using System;
using System.Collections.Generic;
using System.Linq;

namespace Wv2Overlay.Settings
{
    /// <summary>One component in the Custom layout: its catalogue id and how many of the 12 columns it spans.</summary>
    /// <summary>Opacity is the box-background override for this component (0..1); null follows the global Box opacity. Fade says whether its text and bars fade along; null follows the global switch. Piece is the number of the separate piece it is in (see <see cref="LayoutPieces"/>). GridRow and GridColumn are the place the user gave it in a Grid; null when it follows the tile before it. Cell is the same in one number, row * 12 + column, and only read: it is from before a Grid could be wider.</summary>
    /// <summary>Alt is the second design of a box (kept so older settings files and versions still read); Variant is the design's position when a box offers three (0 = first).</summary>
    public sealed record LayoutItem(string Id, int Span, double? Opacity = null, bool Alt = false, int Variant = 0, FreeBox? Box = null, bool Swapped = false, bool? Fade = null, int Piece = 0, int? Row = null, int Line = 0, int? Cell = null, int? GridRow = null, int? GridColumn = null,
        LayoutShape? ColumnFrom = null)      // what its overlay was before it became a column at the side of the screen
    {
        /// <summary>The design position this item asks for: Variant, or 1 when only the older Alt flag is set.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public int Chosen => Variant > 0 ? Math.Min(Variant, MaxVariant) : Alt ? 1 : 0;

        /// <summary>Only guards against a damaged file: a box shows its last design when the position is past the end of its list (see BoxDesigns.For).</summary>
        public const int MaxVariant = 99;
    }

    /// <summary>Where a box sits in the Free shape, as fractions (0..1) of the area the boxes are drawn in, so resizing the window scales the arrangement.</summary>
    public sealed record FreeBox(double X, double Y, double W, double H);

    /// <summary>How a saved layout arranges its boxes: Grid is the 12-column layout, Row one line, Column one stack, Free anywhere.</summary>
    public enum LayoutShape { Grid = 0, Row = 1, Column = 2, Free = 3 }

    /// <summary>What a layout is drawn as.</summary>
    public enum ShowAs { Tiles, Bar, Text }

    /// <summary>Order of <see cref="Items"/> is the on-screen order; presence means ticked. Ids no longer in the catalogue (such as the old info lines) are dropped on load.</summary>
    /// <summary>Shape is how the boxes are arranged; Roomy picks the taller box size over the compact one; TextLine shows every reading as plain text instead of boxes, and Bar as a one-line bar. A file from before these existed opens as a roomy grid of boxes.</summary>
    public sealed record CustomLayoutSettings(LayoutItem[] Items, string External1Name, string External2Name, LayoutShape Shape = LayoutShape.Grid, bool Roomy = true, bool TextLine = false,
        double FreeWidth = 0, double FreeHeight = 0,   // the size, in design units, that the Free fractions are measured against; 0 = no free arrangement yet
        bool Bar = false,
        string[]? BarOrder = null,     // every reading in the order of the bar, group after group (see the BarOrder class); null when there is nothing to save
        LayoutItem[]? BarOff = null,   // the readings of the groups switched off on the bar, to bring back with them
        IReadOnlyDictionary<string, string>? Names = null,  // the readings the user renamed, by id; the probes keep the two fields older versions read
        LayoutPiece[]? Pieces = null,   // where the pieces are; null for a layout in one piece, which opens where the overlay is
        bool FreeTiles = false,   // a bar or text whose tiles were in Free, which they go back to
        LayoutPiece? Place = null)   // where a layout in one piece belongs, when it began as a ready-made one; null for one that opens where the overlay is
    {
        /// <summary>What the layout looks like; what the pieces without a format of their own follow.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public PieceFormat Format => new PieceFormat(Shape, Bar ? ShowAs.Bar : TextLine ? ShowAs.Text : ShowAs.Tiles, Roomy, FreeTiles).Clean();
    }

    /// <summary>One saved layout: a display name plus its arrangement, and for a preset which one it is (see <see cref="Presets"/>).</summary>
    public sealed record NamedCustomLayout(string Name, CustomLayoutSettings Layout, string? Preset = null,
        GameTie[]? Games = null,      // the games this overlay belongs to
        bool Everyday = false,    // the overlay that is there while no tied game is; only while some overlay is tied
        [property: System.Text.Json.Serialization.JsonPropertyName("Game")] GameTie? OldGame = null,      // read from 2.0.0 files only
        [property: System.Text.Json.Serialization.JsonPropertyName("Starts")] bool OldStarts = false,
        bool Off = false)    // turned off: kept as it is, but no game opens it and the next-overlay key passes it by
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public System.Collections.Generic.IReadOnlyList<GameTie> Tied => Games ?? System.Array.Empty<GameTie>();

        /// <summary>This overlay's tie to the game; null when it has none.</summary>
        public GameTie? TieFor(GameTie game) => System.Linq.Enumerable.FirstOrDefault(Tied, game.SameGame);
    }

    /// <summary>A game an overlay belongs to: the file name of its program, without ".exe", and the name shown.</summary>
    public sealed record GameTie(string Exe, string Title, string? Folder = null,
        bool Opens = false,      // of the overlays of this game, this is the one it opens
        string? Store = null, string? StoreId = null)      // a game found in a store's records
    {
        /// <summary>
        /// Two store games are one by the store's own name for them. A store game and a program are one when the program is in its folder.
        /// Otherwise one file name in two folders is two games, and where either folder is not known, the name has to do.
        /// </summary>
        public bool SameGame(GameTie other)
        {
            if (Store != null && other.Store != null) return Same(Store, other.Store) && Same(StoreId, other.StoreId);
            if ((Store != null || other.Store != null) && Folder != null && other.Folder != null)
                return Store != null ? Inside(other.Folder, Folder) : Inside(Folder, other.Folder);
            return Exe.Length > 0 && Same(Exe, other.Exe) && (Folder == null || other.Folder == null || Same(Folder, other.Folder));
        }

        /// <summary>Is this program the game: a store's by the folder it runs from, any other by its name and, where both are known, its folder.</summary>
        public bool Runs(string exe, string? folder)
        {
            if (Store != null && folder != null && Folder != null) return Inside(folder, Folder) && !IsHelper(exe) && !IsExtra(folder);
            return Exe.Length > 0 && Same(Exe, exe) && (folder == null || Folder == null || Same(folder, Folder));
        }

        /// <summary>Programs that come with games and are not the game.</summary>
        public static bool IsHelper(string exe) => exe.StartsWith("unins", StringComparison.OrdinalIgnoreCase) || Same(exe, "BEService")
            || Helpers.Any(h => exe.Contains(h, StringComparison.OrdinalIgnoreCase));
        private static readonly string[] Helpers = { "crashreport", "crashhandler", "crashpad", "anticheat", "redist", "dxsetup", "launcher" };

        private static bool IsExtra(string folder) => (folder + "\\").Contains(@"\__Installer\", StringComparison.OrdinalIgnoreCase) || (folder + "\\").Contains(@"\_CommonRedist\", StringComparison.OrdinalIgnoreCase);
        private static bool Inside(string folder, string root) => (folder.TrimEnd('\\') + "\\").StartsWith(root.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase);
        private static bool Same(string? a, string? b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        /// <summary>What the game goes by while it is watched.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public string Key => Store != null ? $"store:{Store}:{StoreId}" : Folder == null ? Exe : Exe + "|" + Folder;
    }

    /// <summary>Where a reading comes from, which is also how the editor groups it: the WireView Pro II, the GPU, the CPU, game frame statistics. Hot Spot shares the GPU's card, and the checks are on the card of the board temps.</summary>
    public enum ComponentGroup { WvpPower, WvpTemps, Gpu, GpuZReadings, Cpu, Performance }

    /// <summary>Title is the name the box itself shows, so menus and overlay always agree; Short is what a tile too small for it shows; Tip says more where that name is short.</summary>
    public sealed record ComponentInfo(string Id, string Title, string Short, ComponentGroup Group, int DefaultSpan, string? Tip = null);

    public static class ComponentCatalog
    {
        public const int Columns = 12, MaxNameLength = 16;

        /// <summary>The columns an S box takes. New boxes start here, so they match what the menu calls Small.</summary>
        public const int Small = 3;
        public const string DefaultExternal1 = "Probe 1 Temp", DefaultExternal2 = "Probe 2 Temp";

        public static IReadOnlyList<ComponentInfo> All { get; } = new[]
        {
            new ComponentInfo("pins", "12VHPWR Pins", "Pins", ComponentGroup.WvpPower, Small, "The current through each of the six pins"),
            new ComponentInfo("pinImbalance", "Pin Imbalance", "Gap", ComponentGroup.WvpPower, Small, "The highest pin minus the lowest"),
            new ComponentInfo("pinMax", "Max Pin Current", "Pin Max", ComponentGroup.WvpPower, Small, "The highest pin"),
            new ComponentInfo("totalCurrent", "Total Current", "Current", ComponentGroup.WvpPower, Small),
            new ComponentInfo("totalPower", "Total Power", "Power", ComponentGroup.WvpPower, Small),
            new ComponentInfo("avgVoltage", "Average Voltage", "Voltage", ComponentGroup.WvpPower, Small, "Average voltage of the pins"),
            new ComponentInfo("external1", DefaultExternal1, "Probe 1", ComponentGroup.WvpTemps, Small),
            new ComponentInfo("external2", DefaultExternal2, "Probe 2", ComponentGroup.WvpTemps, Small),
            new ComponentInfo("onboardIn", "Onboard In Temp", "In Temp", ComponentGroup.WvpTemps, Small, "Temperature on the WireView, input side"),
            new ComponentInfo("onboardOut", "Onboard Out Temp", "Out Temp", ComponentGroup.WvpTemps, Small, "Temperature on the WireView, output side"),
            new ComponentInfo("wvFan", "WireView Fan", "WV Fan", ComponentGroup.WvpTemps, Small, "The fan of a WireView Pro II: its speed on the Noctua Edition, 0 to 100 % on the other"),
            new ComponentInfo("checks", "WireView checks", "Checks", ComponentGroup.WvpPower, Small, "The WireView's own five checks: sensor temperature, current, wire current, power and imbalance"),
            new ComponentInfo("gpuCoreClock", "GPU Clock", "GPU Clock", ComponentGroup.Gpu, Small, "GPU core clock speed"),
            new ComponentInfo("gpuMemoryClock", "GPU Memory Clock", "VRAM Clock", ComponentGroup.Gpu, Small, "GPU memory clock speed"),
            new ComponentInfo("gpuCore", "GPU Temp", "GPU", ComponentGroup.Gpu, Small, "GPU core temperature"),
            new ComponentInfo("gpuMemory", "GPU Memory Temp", "VRAM Temp", ComponentGroup.Gpu, Small, "GPU memory temperature"),
            new ComponentInfo("gpuHotSpot", "GPU Hotspot Temp", "Hot Spot", ComponentGroup.GpuZReadings, Small, "The hottest point of the GPU"),
            new ComponentInfo("gpuLoad", "GPU Load", "GPU Load", ComponentGroup.Gpu, Small),
            new ComponentInfo("vramUsed", "GPU Memory Used", "VRAM", ComponentGroup.Gpu, Small),
            new ComponentInfo("gpuPower", "GPU Power", "GPU Power", ComponentGroup.Gpu, Small, "The whole graphics card's power"),
            new ComponentInfo("gpuFan", "GPU Fan", "Fan", ComponentGroup.Gpu, Small, "The fastest fan on the graphics card"),
            new ComponentInfo("cpuClock", "CPU Clock", "CPU Clock", ComponentGroup.Cpu, Small),
            new ComponentInfo("cpuTemp", "CPU Temp", "CPU Temp", ComponentGroup.Cpu, Small, "CPU package temperature, from a monitoring tool"),
            new ComponentInfo("cpuLoad", "CPU Load", "CPU Load", ComponentGroup.Cpu, Small),
            new ComponentInfo("ramUsed", "RAM Usage", "RAM", ComponentGroup.Cpu, Small, "Memory in use on this PC"),
            new ComponentInfo("ramClock", "RAM Clock", "RAM Clock", ComponentGroup.Cpu, Small, "The speed your memory is set to. It stays the same until you change it in the BIOS."),
            new ComponentInfo("fps", "FPS", "FPS", ComponentGroup.Performance, Small),
            new ComponentInfo("frameTime", "Frame Time", "Frame", ComponentGroup.Performance, Small),
            new ComponentInfo("fpsLow1", "1% Low FPS", "1% Low", ComponentGroup.Performance, Small),
            new ComponentInfo("fpsLow01", "0.1% Low FPS", "0.1% Low", ComponentGroup.Performance, Small),
        };

        /// <summary>The catalogue grouped for the editor, in group order.</summary>
        public static IReadOnlyList<(ComponentGroup Group, IReadOnlyList<ComponentInfo> Items)> Groups() =>
            Enum.GetValues(typeof(ComponentGroup)).Cast<ComponentGroup>()
                .Select(g => (g, (IReadOnlyList<ComponentInfo>)All.Where(c => c.Group == g).ToList())).ToList();

        /// <summary>The boxes drawn as shift lights or a VU meter rather than a fill bar.</summary>
        public static bool IsClock(string id) => id == "gpuCoreClock" || id == "gpuMemoryClock" || id == "cpuClock" || id == "ramClock";

        public static ComponentInfo? Find(string id) => All.FirstOrDefault(c => c.Id == id);

        public static string GroupTitle(ComponentGroup g) => g switch
        {
            ComponentGroup.WvpPower => "Connector readings",
            ComponentGroup.WvpTemps => "WireView readings",
            ComponentGroup.Gpu or ComponentGroup.GpuZReadings => "GPU",                // so is Hot Spot, which another tool feeds
            ComponentGroup.Cpu => "CPU and RAM",
            _ => "Game performance",
        };

        /// <summary>The group whose editor card shows this group's readings.</summary>
        public static ComponentGroup CardOf(ComponentGroup g) => g switch
        {
            ComponentGroup.GpuZReadings => ComponentGroup.Gpu,
            _ => g,
        };

        /// <summary>The checks are with the pins on the bar, but only a WireView has them, so they are on its card.</summary>
        public static ComponentGroup CardOf(ComponentInfo reading) => reading.Id == "checks" ? ComponentGroup.WvpTemps : CardOf(reading.Group);

        /// <summary>Where a group's readings come from, shown as its header's tooltip.</summary>
        public static string? GroupNote(ComponentGroup g) => g switch
        {
            ComponentGroup.WvpPower => "Read from a WireView over USB, or from the pin sensors of some graphics cards. Without either, Total Power, Total Current and Average Voltage come from HWiNFO64, AIDA64 or GPU-Z.",
            ComponentGroup.WvpTemps => "Read from a WireView over USB. Nothing else has them.",
            ComponentGroup.Gpu or ComponentGroup.GpuZReadings => "Read from the graphics card's own driver, or from Windows. Hot Spot may need GPU-Z, HWiNFO64 or AIDA64.",
            ComponentGroup.Cpu => "CPU load and clock, and system RAM, are read from Windows. CPU Temp needs HWiNFO64, AIDA64, MSI Afterburner or GPU-Z.",
            ComponentGroup.Performance => "FPS, frame time and the lows are read from Windows. No extra software needed; FPS needs a one-time permission.",
            _ => null,
        };

        public static CustomLayoutSettings Default => new CustomLayoutSettings(
            new[] { "pins", "totalCurrent", "totalPower", "avgVoltage", "gpuCore", "gpuMemory" }
                .Select(id => new LayoutItem(id, id == "pins" ? Columns : Small)).ToArray(),   // the pins across the top
            DefaultExternal1, DefaultExternal2);

        /// <summary>A layout with no boxes, for the editor's New button.</summary>
        public static CustomLayoutSettings Blank => new CustomLayoutSettings(Array.Empty<LayoutItem>(), DefaultExternal1, DefaultExternal2);

        /// <summary>Drops unknown/duplicate ids, clamps spans to 1..12 and repairs names; null or a missing list gives the default.</summary>
        public static CustomLayoutSettings Sanitize(CustomLayoutSettings? s)
        {
            var shape = s != null && Enum.IsDefined(typeof(LayoutShape), s.Shape) ? s.Shape : LayoutShape.Grid;
            if (s == null || s.Items == null) return Default with
            {
                External1Name = CleanName(s?.External1Name, DefaultExternal1),
                External2Name = CleanName(s?.External2Name, DefaultExternal2),
                Shape = shape, Roomy = s?.Roomy ?? true, TextLine = s?.TextLine ?? false, Bar = s?.Bar ?? false, Names = CleanNames(s?.Names),
            };
            var items = CleanItems(s.Items);
            bool bar = s.Bar && shape != LayoutShape.Free;
            var shown = items.Select(i => (BarOrder.GroupOf(i.Id), i.Piece)).ToHashSet();      // each overlay switches its own groups
            var ids = items.Select(i => i.Id).ToHashSet();
            var off = CleanItems(s.BarOff ?? Array.Empty<LayoutItem>()).Where(i => !ids.Contains(i.Id) && !shown.Contains((BarOrder.GroupOf(i.Id), i.Piece))).ToArray();
            var (numbered, numberedOff, pieces) = LayoutPieces.Repair(items, off, s.Pieces, s.Format);
            return new CustomLayoutSettings(numbered, CleanName(s.External1Name, DefaultExternal1), CleanName(s.External2Name, DefaultExternal2), shape, s.Roomy, s.TextLine && !s.Bar, CleanCanvas(s.FreeWidth), CleanCanvas(s.FreeHeight), bar,
                s.BarOrder == null ? null : BarOrder.ToSave(BarOrder.Clean(s.BarOrder), bar, items), numberedOff!.Length > 0 ? numberedOff : null, CleanNames(s.Names),
                pieces ?? (shape == LayoutShape.Free && s.Pieces is { Length: > 0 } ? new[] { new LayoutPiece(0, 0) } : null),
                s.FreeTiles && shape == LayoutShape.Grid && (bar || s.TextLine),
                pieces == null && s.Place != null ? LayoutPieces.Clean(s.Place) with { Format = null } : null);
        }

        /// <summary>The usual text of a reading's name box: for the pins the word before their number, for any other reading its name.</summary>
        public static string UsualName(string id) => id == "pins" ? "Pin" : Find(id)!.Title;

        /// <summary>The names that differ from the usual ones, in catalogue order; null for none.</summary>
        public static IReadOnlyDictionary<string, string>? CleanNames(IReadOnlyDictionary<string, string>? names)
        {
            var clean = new Dictionary<string, string>();
            foreach (var info in All)
                if (info.Id is not ("external1" or "external2") && names?.GetValueOrDefault(info.Id) is { } name
                    && CleanName(name, UsualName(info.Id)) is var own && own != UsualName(info.Id)) clean[info.Id] = own;
            return clean.Count > 0 ? clean : null;
        }

        /// <summary>The place in a Grid, no further away than every reading at Large side by side.</summary>
        private static (int Row, int Column)? CleanPlace(LayoutItem item) =>
            item.GridRow is { } row && item.GridColumn is { } column ? (Math.Clamp(row, 0, 99), Math.Clamp(column, 0, Columns * All.Count))
            : item.Cell is { } cell ? Math.DivRem(Math.Clamp(cell, 0, 100 * Columns - 1), Columns) : null;

        private static List<LayoutItem> CleanItems(IEnumerable<LayoutItem?> from)
        {
            var seen = new HashSet<string>();
            var items = new List<LayoutItem>();
            foreach (var item in from)
            {
                if (item?.Id == null || Find(item.Id) == null || !seen.Add(item.Id)) continue;
                double? opacity = item.Opacity is double o && !double.IsNaN(o) && !double.IsInfinity(o) ? Math.Min(1.0, Math.Max(OverlaySettings.MinBoxOpacity, o)) : null;
                var at = CleanPlace(item);
                items.Add(new LayoutItem(item.Id, Math.Min(Columns, Math.Max(1, item.Span)), opacity, item.Chosen == 1, item.Chosen, CleanBox(item.Box), item.Swapped, item.Fade, item.Piece, item.Row is { } row ? Math.Clamp(row, 0, 99) : null, Math.Clamp(item.Line, 0, 99),
                    null, at?.Row, at?.Column, item.ColumnFrom is { } was && Enum.IsDefined(was) ? was : null));
            }
            return items;
        }

        /// <summary>Far wider than every reading at Large in one row (13,000), so only a damaged file is cut.</summary>
        private const double MaxCanvas = 100000;

        private static double CleanCanvas(double v) => double.IsFinite(v) && v > 0 ? Math.Min(v, MaxCanvas) : 0;

        /// <summary>Keeps a box inside the area and big enough to exist; one with a value that is not a number is dropped (it gets a new place).</summary>
        private static FreeBox? CleanBox(FreeBox? b)
        {
            if (b == null || !double.IsFinite(b.X) || !double.IsFinite(b.Y) || !double.IsFinite(b.W) || !double.IsFinite(b.H)) return null;
            double w = Math.Clamp(b.W, 0.01, 1), h = Math.Clamp(b.H, 0.01, 1);
            return new FreeBox(Math.Clamp(b.X, 0, 1 - w), Math.Clamp(b.Y, 0, 1 - h), w, h);
        }

        public const int MaxLayoutNameLength = 24;

        public static string CleanLayoutName(string? name, string fallback)
        {
            string n = (name ?? "").Trim();
            if (n.Length > MaxLayoutNameLength) n = n.Substring(0, MaxLayoutNameLength).TrimEnd();
            return n.Length == 0 ? fallback : n;
        }

        /// <summary>The wanted name, or "name 2", "name 3"... if another layout already has it (case-insensitive).</summary>
        public static string UniqueLayoutName(string wanted, IEnumerable<string> others)
        {
            var taken = new HashSet<string>(others, StringComparer.OrdinalIgnoreCase);
            if (!taken.Contains(wanted)) return wanted;
            for (int n = 2; ; n++)
            {
                string suffix = " " + n;
                string baseName = wanted.Length + suffix.Length > MaxLayoutNameLength ? wanted.Substring(0, MaxLayoutNameLength - suffix.Length).TrimEnd() : wanted;
                if (!taken.Contains(baseName + suffix)) return baseName + suffix;
            }
        }

        /// <summary>
        /// Repairs a saved layout list: null/blank names, duplicate names, bad layouts, out-of-range active index. Null/empty gives (null, 0).
        /// A preset has the app's name; a mark that is unknown or there twice is dropped, which leaves an ordinary layout. The user's own names are only
        /// kept apart from each other, so a layout that was called "Gaming" before there was a preset of that name stays "Gaming".
        /// </summary>
        public static (NamedCustomLayout[]? Layouts, int Active) SanitizeLibrary(NamedCustomLayout[]? layouts, int active)
        {
            if (layouts == null) return (null, 0);
            var result = new List<NamedCustomLayout>();
            var tied = new List<GameTie>();      // each game as it was first written
            bool marked = false;
            foreach (var l in layouts)
            {
                if (l == null) continue;
                var games = new List<GameTie>();
                foreach (var written in l.Games ?? (l.OldGame == null ? Array.Empty<GameTie>() : new[] { l.OldGame with { Opens = l.OldStarts } }))
                {
                    if (games.Count == MaxTiedGames || CleanGame(written) is not { } game || games.Any(game.SameGame)) continue;
                    if (tied.FirstOrDefault(game.SameGame) is { } known) game = known with { Opens = game.Opens };      // overlays of one game say it alike
                    else tied.Add(game);
                    games.Add(game);
                }
                var mine = games.Count == 0 ? null : games.ToArray();
                bool everyday = l.Everyday && !marked;
                marked |= everyday;
                if (Presets.Find(l.Preset) is { } preset && result.All(r => r.Preset != preset.Preset))
                {
                    result.Add(preset with { Layout = Sanitize(l.Layout ?? preset.Layout), Games = mine, Everyday = everyday, Off = l.Off });
                    continue;
                }
                var own = result.Where(r => r.Preset == null).Select(r => r.Name).ToList();
                result.Add(new NamedCustomLayout(UniqueLayoutName(CleanLayoutName(l.Name, "Custom " + (own.Count + 1)), own), Sanitize(l.Layout), null, mine, everyday, Off: l.Off));
            }
            if (result.Count == 0) return (null, 0);
            if (tied.Count == 0) result = result.Select(r => r with { Everyday = false }).ToList();
            MarkStarters(result);
            int loaded = Math.Min(result.Count - 1, Math.Max(0, active));
            if (result.All(r => r.Off)) result[loaded] = result[loaded] with { Off = false };      // one is always on
            return (result.ToArray(), loaded);
        }

        /// <summary>Every game in use opens exactly one of its overlays: the marked one, or else the first.</summary>
        public static void MarkStarters(IList<NamedCustomLayout> layouts)
        {
            var starter = new Dictionary<string, (int At, bool Marked)>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < layouts.Count; i++)
                foreach (var game in layouts[i].Tied)
                    if (!starter.TryGetValue(game.Key, out var first) || game.Opens && !first.Marked) starter[game.Key] = (i, game.Opens);
            for (int i = 0; i < layouts.Count; i++)
            {
                if (layouts[i].Tied.All(g => g.Opens == (starter[g.Key].At == i))) continue;
                layouts[i] = layouts[i] with { Games = layouts[i].Tied.Select(g => g with { Opens = starter[g.Key].At == i }).ToArray() };
            }
        }

        public const int MaxGameTitleLength = 40, MaxKnownGames = 50, MaxRemovedGames = 200, MaxTiedGames = 200;

        /// <summary>Each game once, in the order given.</summary>
        public static GameTie[] RememberGames(IEnumerable<GameTie?> games, int most = MaxKnownGames)
        {
            var kept = new List<GameTie>();
            foreach (var found in games)
                if (CleanGame(found) is { } game && !kept.Any(game.SameGame)) kept.Add(game with { Opens = false });
            return kept.Take(most).ToArray();
        }

        /// <summary>The tie as it can be used; null when it names no program.</summary>
        public static GameTie? CleanGame(GameTie? game)
        {
            string exe = (game?.Exe ?? "").Trim();
            if (exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) exe = exe[..^4];
            if (game == null || exe.Length == 0 && (string.IsNullOrEmpty(game.Store) || string.IsNullOrEmpty(game.StoreId))) return null;
            string title = (game.Title ?? "").Trim();
            if (title.Length > MaxGameTitleLength) title = title[..MaxGameTitleLength].TrimEnd();
            string folder = (game.Folder ?? "").Trim().TrimEnd('\\', '/');
            bool store = folder.Contains(@"\WindowsApps\", StringComparison.OrdinalIgnoreCase);      // renamed by every update
            return game with { Exe = exe, Title = title.Length == 0 ? exe : title, Folder = folder.Length == 0 || store ? null : folder };
        }

        /// <summary>A trimmed name of a sensible length. "External 1" and "External 2" are the names older layouts saved for probes nobody renamed.</summary>
        public static string CleanName(string? name, string fallback)
        {
            string n = (name ?? "").Trim();
            if (n.Length > MaxNameLength) n = n.Substring(0, MaxNameLength).TrimEnd();
            return n.Length == 0 || n is "External 1" or "External 2" ? fallback : n;
        }
    }
}
