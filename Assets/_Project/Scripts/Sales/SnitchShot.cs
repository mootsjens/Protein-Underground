using ProteinUnderground.Law;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>
    /// Host: a phone held up at a player, shared by citizens, customers and block wardens. Whoever holds it calls
    /// <see cref="Tick"/> each think. The player ruins it by getting out of sight or by stopping what they were doing.
    /// </summary>
    internal sealed class SnitchShot
    {
        PlayerHeat m_Target;
        float m_Aimed, m_Lost, m_LastTick;

        public PlayerHeat Target => m_Target;
        public PhotoUse Use { get; private set; }
        public float Heat { get; private set; }
        /// <summary>What the player was doing when last in view.</summary>
        public IllegalAct Act { get; private set; }
        public bool Active { get; private set; }

        public void Start(PlayerHeat target, PhotoUse use, float heat)
        {
            m_Target = target;
            Use = use;
            Heat = heat;
            m_Aimed = m_Lost = 0f;
            m_LastTick = Time.time;
            Act = SalesDirector.ServerActOf(target);
            Active = true;
        }

        public void End() => Active = false;

        public AimStep Tick(Vector3 eye, SnitchSettings s)
        {
            if (!Active || m_Target == null || !m_Target.IsSpawned || m_Target.IsBusy)
                return AimStep.Missed;
            var seconds = Time.time - m_LastTick;
            m_LastTick = Time.time;
            var act = SalesDirector.ServerActOf(m_Target);
            var inView = act != IllegalAct.None && SalesDirector.HasView(eye, m_Target, s.PhotoRange);
            if (inView)
                Act = act;
            return PhotoRules.Aim(ref m_Aimed, ref m_Lost, inView, seconds, s);
        }

        /// <summary>Every peer: who a phone is aimed at, from the synced value (0: nobody).</summary>
        public static Transform Subject(NetworkBehaviour holder, ulong synced) =>
            synced != 0 && holder.IsSpawned && holder.NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(synced - 1, out var player)
                ? player.transform
                : null;

        public static ulong Synced(PlayerHeat target) => target != null ? target.NetworkObjectId + 1 : 0;
    }
}
