using System.Collections.Generic;
using System.Linq;

namespace Wv2Overlay.Hardware
{
    /// <summary>A graphics card with a sensor on each pin of its power connector. Short is its name on a label.</summary>
    public sealed record PinSensorCard(uint Subsystem, string Name, string Short);

    /// <summary>
    /// The cards whose pin sensor can be read, by their PCI subsystem number. Which cards these are is known from RTXLens by Codeh4ck.
    /// Only a card on this list is ever asked: the same question could reach another part on another card.
    /// </summary>
    public static class PinSensorCards
    {
        public static IReadOnlyList<PinSensorCard> All { get; } = new[]
        {
            new PinSensorCard(0x89DF1043, "ROG Astral RTX 5080", "ROG Astral"),
            new PinSensorCard(0x89DE1043, "ROG Astral RTX 5080 OC", "ROG Astral"),
            new PinSensorCard(0x8A2B1043, "ROG Astral RTX 5080 White OC", "ROG Astral"),
            new PinSensorCard(0x8A451043, "ROG Astral RTX 5080 Hatsune Miku OC", "ROG Astral"),
            new PinSensorCard(0x89E31043, "ROG Astral RTX 5090 OC", "ROG Astral"),
            new PinSensorCard(0x8A2E1043, "ROG Astral RTX 5090 White OC", "ROG Astral"),
            new PinSensorCard(0x89EC1043, "ROG Astral LC RTX 5090", "ROG Astral"),
            new PinSensorCard(0x89EA1043, "ROG Astral RTX 5090D OC", "ROG Astral"),
            new PinSensorCard(0x8A5A1043, "ROG Astral RTX 5090 BTF OC", "ROG Astral"),
            new PinSensorCard(0x8A3C1043, "ROG Astral RTX 5090 BTF OC", "ROG Astral"),
            new PinSensorCard(0x8A611043, "ROG Matrix Platinum RTX 5090", "ROG Matrix"),
            new PinSensorCard(0x89FF1043, "Cooler Master RTX 5090 OEM", "Cooler Master"),
        };

        /// <summary>Null for every card that is not on the list.</summary>
        public static PinSensorCard? Find(GpuCard? card) =>
            card is { Brand: GpuBrand.Nvidia } ? All.FirstOrDefault(c => c.Subsystem == card.Subsystem) : null;
    }
}
