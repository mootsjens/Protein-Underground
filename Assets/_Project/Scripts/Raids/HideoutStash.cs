using System.Collections.Generic;
using ProteinUnderground.Economy;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Raids
{
    /// <summary>
    /// A loose floorboard at home (0.1.30): a small <see cref="InventoryContainer"/> raids overlook the first time. Every raid it
    /// survives with goods in it wears it out, and the next one is likelier to check it (<see cref="RaidRules.StashChance"/>).
    /// </summary>
    [RequireComponent(typeof(InventoryContainer))]
    public class HideoutStash : NetworkBehaviour
    {
        static readonly List<HideoutStash> s_All = new List<HideoutStash>();

        readonly NetworkVariable<int> m_Survived = new NetworkVariable<int>();
        InventoryContainer m_Container;

        /// <summary>Sorted by name, so saves always list them in the same order.</summary>
        public static IReadOnlyList<HideoutStash> All => s_All;
        public InventoryContainer Container => m_Container != null ? m_Container : m_Container = GetComponent<InventoryContainer>();
        /// <summary>Raids it has come through with goods in it since it was last found.</summary>
        public int Survived => m_Survived.Value;

        void Awake()
        {
            s_All.RemoveAll(s => s == null);
            s_All.Add(this);
            s_All.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        }

        public override void OnDestroy()
        {
            s_All.Remove(this);
            base.OnDestroy();
        }

        /// <summary>What the storage panel says about it.</summary>
        public string Hint(RaidSettings s)
        {
            var chance = RaidRules.StashChance(Survived, s);
            return chance <= 0f ? "Raids don't look under here. Yet."
                : chance < 0.35f ? "The board squeaks now. There's a small chance they check it."
                : "The board is worn shiny. They may well look here next time.";
        }

        public void ServerSetSurvived(int raids)
        {
            if (IsServer)
                m_Survived.Value = Mathf.Max(0, raids);
        }
    }
}
