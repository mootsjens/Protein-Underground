using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>The Walk, Don't Run Act and the Assembly Limit (pure).</summary>
    public static class PublicOrderRules
    {
        /// <summary>Whether hurrying breaks the law here: only while the act is in force, and only in public.</summary>
        public static bool BreaksRunningBan(bool noRunning, bool hurrying, bool inPublic) => noRunning && hurrying && inPublic;

        /// <summary>Whether a point is in town: north of the checkpoint. The road out and Edda's farm lie south of it.</summary>
        public static bool InTown(Vector3 position, Bounds checkpoint) => position.z >= checkpoint.min.z;

        /// <summary>How many of <paramref name="positions"/> stand within <paramref name="radius"/> of the one at <paramref name="index"/>
        /// (counting it). Only the ones marked public count.</summary>
        public static int GroupSize(IReadOnlyList<Vector3> positions, IReadOnlyList<bool> inPublic, int index, float radius)
        {
            if (positions == null || index < 0 || index >= positions.Count || inPublic == null || !inPublic[index])
                return 0;
            var size = 0;
            var r2 = radius * radius;
            for (var i = 0; i < positions.Count; i++)
            {
                if (!inPublic[i])
                    continue;
                var d = positions[i] - positions[index];
                d.y = 0f;
                if (d.sqrMagnitude <= r2)
                    size++;
            }
            return size;
        }

        /// <summary>Whether a group of this size breaks the limit (0 = no limit).</summary>
        public static bool BreaksAssembly(int groupSize, int limit) => limit > 0 && groupSize > limit;

        /// <summary>Whether a player may be caught again (one catch per cooldown).</summary>
        public static bool CooledDown(float now, float lastCaught, float cooldown) => now - lastCaught >= cooldown;
    }
}
