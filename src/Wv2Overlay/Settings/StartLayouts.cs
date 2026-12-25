using System;
using System.Collections.Generic;
using System.Linq;

namespace Wv2Overlay.Settings
{
    /// <summary>Where a starting layout belongs on the screen: the middle of a side, or as it is said for each overlay.</summary>
    public enum StartSpot { Stay, Top, Left, Right }

    /// <summary>A ready-made layout to begin with. Unlike a preset it becomes an ordinary layout of the user, and it goes to its place on the screen.</summary>
    /// <param name="Spots">The place of each overlay.</param>
    public sealed record StartLayout(string Name, CustomLayoutSettings Layout, params StartSpot[] Spots)
    {
        public static IReadOnlyList<StartLayout> All { get; } = new[]
        {
            new StartLayout("Pins only", Tiles(0, 12, "pins"), StartSpot.Stay),
            new StartLayout("Gamer Top Bar", Tiles(0, 3, "fps", "fpsLow1", "gpuLoad", "gpuCore", "gpuPower", "cpuLoad", "vramUsed", "ramUsed") with { Bar = true }, StartSpot.Top),
            new StartLayout("Gamer Left Grid", Grid, StartSpot.Left),
            new StartLayout("Gamer Right Grid", Grid, StartSpot.Right),
            new StartLayout("Gamer 3 Overlays", ComponentCatalog.Blank with
            {
                Items = Items(0, 3, "fps", "fpsLow1", "frameTime").Concat(Items(1, 3, "gpuLoad", "gpuCore", "vramUsed")).Concat(Items(2, 3, "cpuLoad", "cpuClock", "ramUsed")).ToArray(),
                Pieces = new[] { new LayoutPiece(0, 0, Lies: true), new LayoutPiece(0, 0, Stands: true), new LayoutPiece(0, 0, Stands: true) },
            }, StartSpot.Top, StartSpot.Left, StartSpot.Right),
        };

        private static CustomLayoutSettings Grid => Tiles(0, 6, "fps", "fpsLow1", "gpuLoad", "gpuCore", "cpuLoad", "cpuClock", "vramUsed", "ramUsed");
        private static CustomLayoutSettings Tiles(int piece, int span, params string[] ids) => ComponentCatalog.Blank with { Items = Items(piece, span, ids) };
        private static LayoutItem[] Items(int piece, int span, params string[] ids) => ids.Select(id => new LayoutItem(id, span, Piece: piece)).ToArray();
    }
}
