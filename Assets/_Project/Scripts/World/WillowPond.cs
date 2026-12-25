using System.Collections.Generic;
using ProteinUnderground.Audio;
using ProteinUnderground.Law;
using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>The water in the Willow Green duck pond: how deep it is somewhere, how much it slows you down, and the ripples on
    /// top. Local only: every PC draws its own ripples from the same feet and ducks.</summary>
    public sealed class WillowPond : MonoBehaviour
    {
        /// <summary>Height of the water above the pond bed, and the distance from the middle to the waterline.</summary>
        public const float Level = .44f, Radius = 3.54f;
        /// <summary>The slowest you go, up to the knees in it.</summary>
        public const float SlowestPace = .5f;
        /// <summary>No sprinting in water deeper than this. Dry weather leaves .08 in the sewers, around feet that float a little.</summary>
        public const float NoSprint = .05f;
        const int MaxRipples = 16;

        static readonly int k_Ripples = Shader.PropertyToID("_Ripples"), k_Look = Shader.PropertyToID("_Look");
        static WillowPond s_Pond;

        readonly Vector4[] ripples = new Vector4[MaxRipples];
        readonly Dictionary<OfficerNpc, Vector3> waders = new();
        int next;
        float nextWade;
        Material water;
        DayNightLighting sky;

        internal static WillowPond Fill(Transform owner, Mesh surface, Material material)
        {
            var go = new GameObject("Pond water") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(owner, false);
            go.AddComponent<MeshFilter>().sharedMesh = surface;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var pond = go.AddComponent<WillowPond>();
            pond.water = material;
            for (int i = 0; i < MaxRipples; i++) pond.ripples[i] = new Vector4(0, 0, -100, 0);
            if (material)
            {
                material.SetVectorArray(k_Ripples, pond.ripples);
                material.SetVector(k_Look, new Vector4(1, 0, .15f, 0));
            }
            return s_Pond = pond;
        }

        void OnDestroy()
        {
            if (s_Pond == this) s_Pond = null;
        }

        /// <summary>The bank isn't a perfect circle: how far the waterline is out in this direction, against the average.</summary>
        public static float Lobe(float angle) => 1 + .05f * Mathf.Sin(2 * angle + .6f) + .03f * Mathf.Sin(3 * angle);

        /// <summary>Water above a point of the pond bed (pond space, y up from the bed); 0 on dry land and on the jetty.</summary>
        public static float DepthAt(Vector3 local)
        {
            float reach = Radius * Lobe(Mathf.Atan2(local.x, local.z));
            return local.x * local.x + local.z * local.z < reach * reach ? Mathf.Clamp(Level - local.y, 0, Level) : 0;
        }

        /// <summary>How deep feet at this world position stand in the pond, or in the sewer (metres).</summary>
        public static float Depth(Vector3 feet) => SewerRules.Below(feet) ? Sewers.Depth(feet) : s_Pond ? DepthAt(s_Pond.transform.InverseTransformPoint(feet)) : 0;

        public static float PaceFor(float depth) => Mathf.Lerp(1, SlowestPace, depth / (Level * .8f));

        /// <summary>Speed multiplier for anyone walking here.</summary>
        public static float Pace(Vector3 feet) => PaceFor(Depth(feet));

        /// <summary>A foot (or a duck) disturbs the water.</summary>
        public static void Ripple(Vector3 at, float strength)
        {
            var pond = s_Pond;
            if (!pond || !pond.water || SewerRules.Below(at)) return;
            pond.ripples[pond.next] = new Vector4(at.x, at.z, Time.time, strength);
            pond.next = (pond.next + 1) % MaxRipples;
            pond.water.SetVectorArray(k_Ripples, pond.ripples);
        }

        void Update()
        {
            if (!water) return;
            if (!sky) sky = FindAnyObjectByType<DayNightLighting>();
            if (sky) water.SetVector(k_Look, new Vector4(sky.DaylightLevel, sky.Conditions.Rain, sky.Conditions.Wind, 0));
            // An officer who follows you in gets wet too.
            if (Time.time < nextWade) return;
            nextWade = Time.time + .38f;
            foreach (var officer in OfficerNpc.All)
            {
                if (!officer) continue;
                var at = officer.transform.position;
                bool moved = !waders.TryGetValue(officer, out var before) || (at - before).sqrMagnitude > .01f;
                waders[officer] = at;
                if (!moved || Depth(at) <= .1f) continue;
                Ripple(at, .8f);
                GameAudio.Instance?.Motion(MotionSound.Splash, .5f, .9f, at);
            }
        }
    }
}
