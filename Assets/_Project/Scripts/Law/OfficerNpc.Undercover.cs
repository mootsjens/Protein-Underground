using ProteinUnderground.World;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Law
{
    /// <summary>The officer behind the fake moustache. He waits at the station while the stranger (<see cref="Sales.StrangerNpc"/>) is
    /// out, takes the stranger's place when the trap closes, and walks back to the station after the chase.</summary>
    public partial class OfficerNpc
    {
        [Tooltip("Only appears when an undercover officer throws off the disguise.")]
        [SerializeField] bool m_Undercover;

        internal static OfficerNpc Undercover
        {
            get
            {
                foreach (var officer in s_All)
                    if (officer && officer.IsSpawned && officer.m_Undercover)
                        return officer;
                return null;
            }
        }

        /// <summary>He was the buyer.</summary>
        internal bool HoldsEvidence => m_Undercover;

        /// <summary>Host: at the station, so somebody can be sent out in disguise.</summary>
        internal bool ReadyForDisguise => IsServer && Mode == OfficerMode.OffDuty && FlatDistance(transform.position, m_Station) < 5f;

        /// <summary>Every peer: the same face as the stranger, now in uniform.</summary>
        internal void WearFace(NpcAppearance stranger, float height)
        {
            if (!TryGetComponent<ModularNpc>(out var body))
                return;
            var look = body.appearance;
            look.skin = stranger.skin;
            look.eyes = stranger.eyes;
            look.hair = stranger.hair;
            look.hairColour = stranger.hairColour;
            look.facialHair = stranger.facialHair;
            body.appearance = look;
            body.height = height;
            body.Refresh();
        }

        /// <summary>Host: the disguise is off. After them, and he saw them sell.</summary>
        internal void ServerSpringTrap(PlayerHeat target, Vector3 position, Quaternion rotation)
        {
            if (!IsServer || Mode != OfficerMode.OffDuty || !NavMesh.SamplePosition(position, out var hit, 3f, NavMesh.AllAreas))
                return;
            GetComponent<NetworkTransform>().Teleport(hit.position, rotation, transform.localScale);
            m_Agent.Warp(hit.position);
            m_Witnessed.Add(target.OwnerClientId);
            StartPlayerChase(target);
        }
    }
}
