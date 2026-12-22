using ProteinUnderground.Sales;
using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>The wellness inspector as everyone sees them. Like the raid squad, nothing is synced: each machine works out the
    /// round from the inspection's start time.</summary>
    public sealed class WellnessInspector : MonoBehaviour
    {
        internal static WellnessInspector Current { get; private set; }
        internal bool OnRound => body && body.activeSelf;
        internal Vector3 Position => body.transform.position;
        GameObject body;

        internal static void Install(Transform parent)
        {
            if (Current) return;
            var go = new GameObject("Wellness inspections");
            go.transform.SetParent(parent, false);
            Current = go.AddComponent<WellnessInspector>();
        }

        void Update()
        {
            var sales = SalesDirector.Instance;
            int club = sales ? sales.InspectedClub : 0;
            var desk = club != 0 ? MembershipDesk.Find(club) : null;
            float clock = desk ? sales.InspectionClock : 0;
            bool shown = desk && clock > -GymRules.ApproachSeconds && clock < GymRules.RoundSeconds + GymRules.LeaveSeconds;
            if (!shown)
            {
                if (body && body.activeSelf) body.SetActive(false);
                return;
            }
            if (!body) body = Build();
            var position = desk.World(GymRules.InspectorAt(clock, desk.MainDepth));
            bool entering = !body.activeSelf;
            var step = entering ? Vector3.zero : position - body.transform.position;
            step.y = 0;
            // Standing still means looking at the equipment.
            var facing = step.sqrMagnitude > .000001f ? step : desk.World(new Vector3(desk.Local(position).x * 1.4f,0,-1)) - position;
            facing.y = 0;
            body.transform.position = position;
            if (facing.sqrMagnitude > .000001f)
                body.transform.rotation = Quaternion.RotateTowards(body.transform.rotation, Quaternion.LookRotation(facing), 360 * Time.deltaTime);
            if (entering) body.SetActive(true);
        }

        public static NpcAppearance Look
        {
            get
            {
                var look = NpcAppearance.Default;
                look.hat = NpcAppearance.Hat.Officer;
                look.glasses = NpcAppearance.Eyewear.RoundGlasses;
                look.facialHair = NpcAppearance.Beard.Moustache;
                look.badge = NpcAppearance.Badge.NameTag;
                look.shirt = new Color(.87f,.93f,.84f);
                return look;
            }
        }

        GameObject Build()
        {
            var go = new GameObject("Wellness inspector");
            go.SetActive(false);
            go.transform.SetParent(transform, false);
            var npc = go.AddComponent<ModularNpc>();
            npc.appearance = Look;
            npc.muscle = 0;
            return go;
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }
    }
}
