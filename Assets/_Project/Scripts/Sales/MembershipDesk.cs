using System.Collections.Generic;
using ProteinUnderground.Gains;
using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    public sealed class MembershipDesk : MonoBehaviour, IInteractable
    {
        static readonly List<MembershipDesk> OpenDesks = new();
        YardGym[] stations;
        internal int Club;
        /// <summary>Metres from the street front to the training wing.</summary>
        internal float MainDepth;

        void OnEnable() => OpenDesks.Add(this);
        void OnDisable() => OpenDesks.Remove(this);

        /// <summary>The reception of an open gym. The wing, and the desk in it, is only active once the crew owns the conversion.</summary>
        internal static MembershipDesk Find(int club)
        {
            foreach (var desk in OpenDesks)
                if (desk && desk.Club == club) return desk;
            return null;
        }

        // The wing is the desk's parent. Its floor plan is in GymRules.
        internal Vector3 World(Vector3 local) => transform.parent.TransformPoint(local);
        internal Vector3 Local(Vector3 world) => transform.parent.InverseTransformPoint(world);

        internal YardGym Station(Exercise exercise)
        {
            stations ??= transform.parent.GetComponentsInChildren<YardGym>(true);
            foreach (var station in stations)
                if (station && station.Kind == exercise) return station;
            return null;
        }

        public bool CanInteract => SalesDirector.Instance && SalesDirector.Instance.IsSpawned;
        public string InteractionText
        {
            get
            {
                var sales = SalesDirector.Instance;
                if (sales.CanClearGym(Club)) return "Send everyone home before the inspection";
                int next = sales.NextApplicant(Club, out var members);
                int cap = MembershipRules.Capacity(Club), rate = MembershipRules.Rate(Club);
                string tally = $"{members}/{cap} members · ${members * rate}/day";
                if (members >= cap) return tally + " · Sold out";
                return next >= 0 ? $"Sign {sales.Roster.Get(next).DisplayName} for ${rate}/day · {tally}"
                    : $"{tally} · Need a buyer with {MembershipRules.Loyalty(Club)}+ loyalty and no membership";
            }
        }

        public void Interact()
        {
            var sales = SalesDirector.Instance;
            if (sales.CanClearGym(Club))
            {
                sales.ClearGymRpc(Club);
                return;
            }
            int next = sales.NextApplicant(Club, out _);
            if (next >= 0) sales.SubscribeRpc(Club, next);
        }
    }
}
