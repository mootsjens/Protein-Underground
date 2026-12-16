using System;
using System.Collections.Generic;
using ProteinUnderground.Gains;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>What a raging customer goes for.</summary>
    public enum RageTarget : byte
    {
        /// <summary>Nothing in reach: they shout at the sky.</summary>
        Nothing,
        /// <summary>A Ministry billboard.</summary>
        Billboard,
        /// <summary>An officer. Bold.</summary>
        Officer,
    }

    /// <summary>When an angry customer kicks off, and at what (pure).</summary>
    public static class RageRules
    {
        /// <summary>Chance that an Angry or Raging customer kicks off over <paramref name="hours"/> game hours.</summary>
        public static float OutburstChance(AngerLevel level, double hours, SalesSettings s)
        {
            if (s == null || hours <= 0)
                return 0f;
            var perHour = level == AngerLevel.Raging ? s.RagingOutburstPerHour : level == AngerLevel.Angry ? s.AngryOutburstPerHour : 0f;
            perHour = Mathf.Clamp01(perHour);
            return perHour <= 0f ? 0f : 1f - Mathf.Pow(1f - perHour, (float)hours);
        }

        /// <summary>The closest point within <paramref name="radius"/>, or -1.</summary>
        public static int Nearest(Vector3 from, IReadOnlyList<Vector3> points, float radius)
        {
            var best = -1;
            var bestDistance = radius * radius;
            if (points == null)
                return best;
            for (var i = 0; i < points.Count; i++)
            {
                var d = points[i] - from;
                d.y = 0f;
                if (d.sqrMagnitude <= bestDistance)
                {
                    best = i;
                    bestDistance = d.sqrMagnitude;
                }
            }
            return best;
        }

        /// <summary>The nearest billboard or officer in reach, whichever is closer.</summary>
        public static RageTarget PickTarget(Vector3 from, IReadOnlyList<Vector3> billboards, IReadOnlyList<Vector3> officers, float radius, out int index)
        {
            var board = Nearest(from, billboards, radius);
            var officer = Nearest(from, officers, radius);
            if (board < 0 && officer < 0)
            {
                index = -1;
                return RageTarget.Nothing;
            }
            if (officer >= 0 && (board < 0 || Flat(officers[officer] - from) < Flat(billboards[board] - from)))
            {
                index = officer;
                return RageTarget.Officer;
            }
            index = board;
            return RageTarget.Billboard;
        }

        /// <summary>District heat for an outburst: more for hitting an officer.</summary>
        public static float Heat(RageTarget target, SalesSettings s) =>
            s == null ? 0f : target == RageTarget.Officer ? s.RageHeat * 2f : s.RageHeat;

        /// <summary>Anger left after the outburst: letting it out helps.</summary>
        public static float Vented(float anger, SalesSettings s) => Math.Max(0f, anger - (s != null ? s.RageVent : 0f));

        /// <summary>Hidden anger from what was in the goods: aggressive additives and Pump Dust, per unit.</summary>
        public static float FromGoods(float additiveAngerPerUnit, int dustDose, int units, SalesSettings s) =>
            Math.Max(0, units) * (Math.Max(0f, additiveAngerPerUnit) + Math.Max(0, dustDose) * (s != null ? s.AngerPerDustDose : 0f));

        static float Flat(Vector3 v) => v.x * v.x + v.z * v.z;
    }
}
