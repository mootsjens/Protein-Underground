using System;
using System.Collections.Generic;
using ProteinUnderground.Days;
using ProteinUnderground.Interaction;
using ProteinUnderground.Law;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Heist
{
    /// <summary>
    /// A Ministry crate (or one off the night boat, or out of the ration depot), drawn on every PC from the host's <see cref="CrateState"/>: in somebody's arms it follows them, on the ground
    /// it can be picked up, and at home it can be unpacked.
    /// </summary>
    public sealed class HeistCrate : MonoBehaviour, ISecondInteractable, IUsableWithFullHands
    {
        public const float Width = 0.58f, Tall = 0.36f, Deep = 0.42f;
        /// <summary>The bottom of the lowest crate in someone's arms, and how far in front of them it is.</summary>
        public const float ArmsHeight = 0.74f, ArmsReach = 0.46f;

        readonly List<UnityEngine.Object> m_Assets = new();
        BoxCollider m_Reach;
        Transform m_Filling;
        CrateState m_State;

        internal static HeistCrate Create(int id, bool fromBoat = false)
        {
            var go = new GameObject(fromBoat ? $"Boat crate {id}" : $"Ministry crate {id}");
            var crate = go.AddComponent<HeistCrate>();
            var m = new FarmMesh(go.transform, crate.m_Assets);
            Sculpt(m, fromBoat);
            m.Batch("Crate");
            for (var i = 0; i < 6; i++)
                m.Box(new((i % 3 - 1) * 0.16f, 0.055f, i / 3 * 0.17f - 0.085f), new(0.14f, 0.11f, 0.14f), i % 2 == 0 ? 0xF5EDD6 : i % 3 == 0 ? 0x4C93B8 : 0xD9A441, 0.02f, new(0f, i * 31 % 24 - 12, 0f));
            crate.m_Filling = m.Batch("Crate contents");
            m.Finish();
            crate.m_Reach = go.AddComponent<BoxCollider>();
            crate.m_Reach.isTrigger = true;
            crate.m_Reach.center = Vector3.up * (Tall * 0.5f);
            crate.m_Reach.size = new Vector3(Width + 0.1f, Tall + 0.12f, Deep + 0.1f);
            return crate;
        }

        internal static void Sculpt(FarmMesh m, bool fromBoat = false)
        {
            const int wood = 0xC79C63, dark = 0x9C7446;
            var stamp = fromBoat ? 0x24425C : 0x3F6B4C;
            m.Box(new(0f, 0.02f, 0f), new(Width, 0.04f, Deep), dark, 0.006f);
            foreach (var s in new[] { -1, 1 })
            {
                for (var i = 0; i < 3; i++)
                {
                    var y = 0.075f + i * 0.115f;
                    m.Box(new(0f, y, s * (Deep * 0.5f - 0.012f)), new(Width, 0.095f, 0.024f), i % 2 == 0 ? wood : 0xBF9259, 0.006f);
                    // The middle board of each end leaves a grip.
                    m.Box(new(s * (Width * 0.5f - 0.012f), y, 0f), new(0.024f, i == 2 ? 0.05f : 0.095f, Deep - 0.05f), wood, 0.006f);
                }
                foreach (var z in new[] { -1, 1 })
                    m.Box(new(s * (Width * 0.5f - 0.03f), Tall * 0.5f, z * (Deep * 0.5f - 0.035f)), new(0.05f, Tall, 0.05f), dark, 0.006f);
                m.Box(new(0f, 0.19f, s * (Deep * 0.5f + 0.004f)), new(0.24f, 0.13f, 0.01f), stamp, 0.004f);
                m.Box(new(0f, 0.19f, s * (Deep * 0.5f + 0.011f)), new(0.17f, 0.022f, 0.006f), 0xFFF1C7, 0f);
                m.Box(new(0f, 0.19f, s * (Deep * 0.5f + 0.011f)), new(0.022f, 0.09f, 0.006f), 0xFFF1C7, 0f);
            }
        }

        internal void Show(CrateState state)
        {
            m_State = state;
            var fill = Mathf.Clamp01(state.Kg / HeistRules.FullCrateKg);
            if (m_Filling.gameObject.activeSelf != state.Units > 0)
                m_Filling.gameObject.SetActive(state.Units > 0);
            // Always standing on the bottom: you can see in between the boards.
            m_Filling.localPosition = Vector3.up * 0.04f;
            m_Filling.localScale = new Vector3(1f, Mathf.Lerp(0.86f, 2.86f, fill), 1f);
            if (m_Reach.enabled == state.IsHeld)
                m_Reach.enabled = !state.IsHeld;
            var holder = state.IsHeld ? HeatDirector.FindPlayer(state.Holder) : null;
            if (holder == null)
            {
                transform.SetPositionAndRotation(state.Position, Quaternion.Euler(0f, state.Yaw, 0f));
                return;
            }
            var arms = holder.transform;
            transform.SetPositionAndRotation(arms.position + arms.forward * ArmsReach + Vector3.up * (ArmsHeight + state.Stacked * Tall), arms.rotation);
        }

        bool AtHome => DayDirector.Instance != null && DayDirector.Instance.IsInGarage(m_State.Position);

        public bool CanInteract => HeistDirector.Instance != null && !m_State.IsHeld;
        string Goods => HeistDirector.Amount(m_State.Product, m_State.Units);

        public string InteractionText => m_State.Price > 0 ? $"Buy for ${m_State.Price} and pick up: {Goods} ({m_State.Kg:0.#} kg)"
            : m_State.Labelled && m_State.Units > 0 ? $"Pick up the crate: {Goods} ({m_State.Kg:0.#} kg)"
            : $"Pick up the crate ({m_State.Kg:0.#} kg, {(m_State.Units == 0 ? "empty" : $"{m_State.Units} units")})";
        public void Interact() => HeistDirector.Instance.RequestPickUp(m_State.Id);
        public bool CanInteractSecond => CanInteract && AtHome;
        public string SecondInteractionText => m_State.Units == 0 ? "Break up the empty crate" : "Unpack into your backpack";
        public void InteractSecond() => HeistDirector.Instance.RequestUnpack(m_State.Id);

        void OnDestroy()
        {
            foreach (var asset in m_Assets)
                if (asset)
                    Destroy(asset);
        }
    }

    /// <summary>The stack of empty crates in the Evidence Room: two for every player.</summary>
    public sealed class EmptyCrateStack : MonoBehaviour, IUsableWithFullHands
    {
        const int k_Shown = 4;
        readonly GameObject[] m_Crates = new GameObject[k_Shown];

        internal static void Add(Transform owner, Vector3 at, Func<Transform, FarmMesh> mesh)
        {
            var go = new GameObject("Empty evidence crates") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(owner, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            var stack = go.AddComponent<EmptyCrateStack>();
            var m = mesh(go.transform);
            for (var i = 0; i < k_Shown; i++)
            {
                m.Space(new Vector3((i * 3 % 4 - 1.5f) * 0.02f, i * HeistCrate.Tall, 0f), i * 7 % 9 - 4);
                HeistCrate.Sculpt(m);
                stack.m_Crates[i] = m.Batch("Empty crate").gameObject;
            }
            m.Finish();
            var reach = go.AddComponent<BoxCollider>();
            reach.isTrigger = true;
            reach.center = Vector3.up * 0.8f;
            reach.size = new Vector3(0.75f, 1.6f, 0.65f);
        }

        public bool CanInteract => HeistDirector.Instance != null && HeistDirector.Instance.CanEnter && HeistDirector.Instance.EmptyCrates > 0;
        public string InteractionText => $"Take an empty crate ({HeistDirector.Instance.EmptyCrates} left)";
        public void Interact() => HeistDirector.Instance.RequestEmptyCrate();

        void Update()
        {
            if (!Application.isPlaying || HeistDirector.Instance == null || !HeistDirector.Instance.IsSpawned)
                return;
            var left = HeistDirector.Instance.IsOpen ? HeistDirector.Instance.EmptyCrates : k_Shown;
            for (var i = 0; i < k_Shown; i++)
                if (m_Crates[i] != null && m_Crates[i].activeSelf != i < left)
                    m_Crates[i].SetActive(i < left);
        }
    }
}
