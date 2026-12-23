using System.Collections.Generic;
using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>A compost bin or a free yoga mat you can hide in. Part of a generated model; the host decides who is in it
    /// (<see cref="HeatDirector"/>). Local +Z is the side you climb out of.</summary>
    public sealed class HidingSpot : MonoBehaviour, IInteractable
    {
        static readonly List<HidingSpot> s_All = new();
        public static IReadOnlyList<HidingSpot> All => s_All;

        Transform m_Lid;
        float m_Rattle;

        public int Id { get; private set; }
        public HideKind Kind => HideRules.KindOf(Id);
        /// <summary>Where you are while hidden, and where you stand when you come out.</summary>
        public Vector3 Inside => transform.TransformPoint(0f, 0.05f, 0f);
        public Vector3 Exit => transform.TransformPoint(0f, 0.05f, Kind == HideKind.Bin ? 1.05f : 0f);
        public float Yaw => transform.eulerAngles.y;

        internal static HidingSpot Add(Transform owner, int id, Vector3 at, float yaw, Vector3 centre, Vector3 size, bool solid)
        {
            var go = new GameObject(HideRules.KindOf(id) == HideKind.Bin ? "Compost bin" : "Free yoga mat") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(owner, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var spot = go.AddComponent<HidingSpot>();
            spot.Id = id;
            var box = go.AddComponent<BoxCollider>();
            box.center = centre;
            box.size = size;
            box.isTrigger = !solid;
            return spot;
        }

        /// <summary>A mat nobody has unrolled yet can't be looked at or used.</summary>
        internal void SetOpen(bool open)
        {
            if (TryGetComponent<BoxCollider>(out var box) && box.enabled != open)
                box.enabled = open;
        }

        internal void SetLid(Transform lid) => m_Lid = lid;

        public static HidingSpot Find(int id)
        {
            foreach (var spot in s_All)
                if (spot && spot.Id == id)
                    return spot;
            return null;
        }

        void OnEnable() => s_All.Add(this);
        void OnDisable() => s_All.Remove(this);

        /// <summary>Someone climbs in or out, or an officer bangs on it.</summary>
        internal void Rattle() => m_Rattle = 1f;

        void Update()
        {
            if (!m_Lid || m_Rattle <= 0f)
                return;
            m_Rattle = Mathf.MoveTowards(m_Rattle, 0f, Time.deltaTime * 1.6f);
            // Flies open, then claps shut with a little bounce. The hinge is at the back.
            m_Lid.localRotation = Quaternion.Euler(-68f * m_Rattle * Mathf.Abs(Mathf.Cos((1f - m_Rattle) * 7f)), 0f, 0f);
        }

        bool Occupied => HeatDirector.WhoIsIn(Id) != null;

        public bool CanInteract => PlayerHeat.Local != null && !PlayerHeat.Local.IsBusy && HeatDirector.Instance != null
                                   && HeatDirector.Instance.IsSpawned && (Kind != HideKind.Yoga || HeatDirector.YogaClassOn);

        public string InteractionText => Occupied ? Kind == HideKind.Bin ? "This bin says \"occupied\"" : "This mat is taken"
            : Kind == HideKind.Bin ? "Hide in the compost bin" : "Join the Mandatory Mindfulness class";

        public void Interact() => HeatDirector.Instance.RequestHide(Id);
    }
}
