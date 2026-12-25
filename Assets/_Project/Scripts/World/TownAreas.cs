using ProteinUnderground.Progress;
using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>The parts of town, in the order they open. Assets store the numbers, so only ever add to the end.</summary>
    public enum TownArea { Burrows, MapleHeights, CrownPark, Harbour, Ministry }

    public static class TownAreas
    {
        /// <summary>The gate is open, so people come and go. The Burrows always are.</summary>
        public static bool IsOpen(TownArea area) => area switch
        {
            TownArea.MapleHeights => ProgressDirector.MapleHeightsOpen,
            TownArea.CrownPark => ProgressDirector.CrownParkOpen,
            TownArea.Harbour => ProgressDirector.HarbourOpen,
            TownArea.Ministry => ProgressDirector.MinistryOpen,
            _ => true
        };

        /// <summary>Which side of the gates a place is on. Maple Heights starts at the old north wall, Crown Park at its
        /// east gate, the Harbour where the old rail tunnel bends north, and the Ministry Quarter at its west gate.</summary>
        public static TownArea At(Vector3 position) =>
            position.z < 64f ? TownArea.Burrows
            : position.z > 150f || (position.x > 97f && position.z > 90f) ? TownArea.Harbour
            : position.x > 26f ? position.z > 99f ? TownArea.CrownPark : TownArea.Burrows
            : position.x > -26f ? TownArea.MapleHeights : position.z > 67f ? TownArea.Ministry : TownArea.Burrows;
    }
}
