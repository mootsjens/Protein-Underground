using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Gains
{
    /// <summary>
    /// What anger does to a player. Above 50 no delicate work (packing, blending, pouring, cooking). Above 60 you can only deal
    /// with someone just as angry. Above 75 you shake and officers notice you faster. At 100 you lose control for a while: you
    /// sprint faster, and an officer who tries to stop you gets flattened instead. Then you crash.
    /// </summary>
    public partial class PlayerMuscle
    {
        // Server time (NetworkManager.ServerTime) until which this player is out of control; 0 when not.
        readonly NetworkVariable<double> m_OutOfControlUntil = new NetworkVariable<double>();

        /// <summary>Lost control at full anger (any machine).</summary>
        public bool IsOutOfControl => IsSpawned && m_OutOfControlUntil.Value > 0 && NetworkManager.ServerTime.Time < m_OutOfControlUntil.Value;

        /// <summary>Shaking with anger (any machine): officers notice faster. The hook for the shaking visuals.</summary>
        public bool IsShaking => Settings != null && (IsOutOfControl || AngerRules.IsShaking(Anger, Settings));

        public bool CanDoDelicateWork => AngerRules.CanDoDelicateWork(Anger, IsOutOfControl, Settings);

        public bool CanDealWith(float buyerAnger) => AngerRules.CanDeal(Anger, buyerAnger, IsOutOfControl, Settings);

        /// <summary>How much faster officers' suspicion of this player builds because of anger.</summary>
        public float AngerSuspicionMultiplier => Settings == null ? 1f
            : IsOutOfControl ? Mathf.Max(Settings.ShakeSuspicionMultiplier, 1f) : AngerRules.SuspicionMultiplier(Anger, Settings);

        // ---------------------------------------------------------------- local checks, with the reason

        /// <summary>Local player: null when their hands are steady enough, or why not.</summary>
        public static string LocalDelicateBlock()
        {
            var me = Local;
            if (me == null || me.CanDoDelicateWork)
                return null;
            return me.IsOutOfControl ? "You've lost it. Hit something first, delicate work later."
                : "Your hands are shaking with rage. Calm down before you try anything fiddly.";
        }

        /// <summary>Local player: null when they can deal with someone this angry, or why not.</summary>
        public static string LocalDealBlock(float buyerAnger)
        {
            var me = Local;
            if (me == null || me.CanDealWith(buyerAnger))
                return null;
            return me.IsOutOfControl ? "You're screaming at a lamp post. Nobody's buying anything from you right now."
                : "You're too wound up. They back away from you. (Only someone just as angry would deal with you now.)";
        }

        /// <summary>Host: true (and the player is told) when this player is too angry for delicate work.</summary>
        public static bool ServerBlocksDelicate(ulong clientId)
        {
            var muscle = Find(clientId);
            if (muscle == null || muscle.CanDoDelicateWork)
                return false;
            muscle.ServerTellTooAngry(muscle.IsOutOfControl ? "You've lost it. Hit something first, delicate work later."
                : "Your hands are shaking with rage. Calm down before you try anything fiddly.");
            return true;
        }

        /// <summary>Host: true (and the player is told) when this player is too angry to deal with someone this angry.</summary>
        public static bool ServerBlocksDeal(ulong clientId, float buyerAnger)
        {
            var muscle = Find(clientId);
            if (muscle == null || muscle.CanDealWith(buyerAnger))
                return false;
            muscle.ServerTellTooAngry("You're too wound up. They backed away from you.");
            return true;
        }

        /// <summary>Host: tell the owner why something was refused.</summary>
        public void ServerTellTooAngry(string text) => TooAngryRpc(text, RpcTarget.Single(OwnerClientId, RpcTargetUse.Temp));

        [Rpc(SendTo.SpecifiedInParams)]
        void TooAngryRpc(string text, RpcParams rpcParams) => UI.PhoneController.Toast("Too angry", text, true);

        // ---------------------------------------------------------------- development menu

        /// <summary>Development menu (editor and development builds only): add anger, or set it outright.</summary>
        public void RequestDevAnger(float amount, bool set)
        {
            if (Debug.isDebugBuild)
                DevAngerRpc(amount, set);
        }

        [Rpc(SendTo.Server)]
        void DevAngerRpc(float amount, bool set, RpcParams rpcParams = default)
        {
            // Only in editor/development builds, and only for your own player.
            if (!Debug.isDebugBuild || rpcParams.Receive.SenderClientId != OwnerClientId)
                return;
            if (set)
            {
                ServerLoadAnger(amount);
                if (amount < AngerRules.Max - 0.01f)
                    m_OutOfControlUntil.Value = 0; // set below full: back in control at once, no crash
                ServerCheckAnger();
                if (AngerRules.LosesControl(m_Anger.Value))
                    ServerLoseControl();
            }
            else
                ServerAddAnger(amount);
        }

        // ---------------------------------------------------------------- losing control (host)

        void ServerLoseControl()
        {
            var s = Settings;
            if (!IsServer || s == null || IsOutOfControl)
                return;
            m_OutOfControlUntil.Value = NetworkManager.ServerTime.Time + s.LoseControlSeconds;
            ControlRpc(true, RpcTarget.Single(OwnerClientId, RpcTargetUse.Temp));
        }

        /// <summary>Host: once it's over, you crash back down to the crash anger.</summary>
        void ServerCheckControl()
        {
            var s = Settings;
            var state = GameState.Instance;
            if (!IsServer || s == null || state == null || m_OutOfControlUntil.Value <= 0 || IsOutOfControl)
                return;
            m_OutOfControlUntil.Value = 0;
            m_Anger.Value = Mathf.Min(m_Anger.Value, s.CrashAnger);
            m_AngerSince.Value = state.Now;
            ServerCheckAnger();
            ControlRpc(false, RpcTarget.Single(OwnerClientId, RpcTargetUse.Temp));
        }

        // Movement is owner-authoritative. Only report an actual contact while moving into the officer.
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (!IsOwner || !IsOutOfControl || !hit.collider.TryGetComponent<OfficerNpc>(out var officer)
                || !officer.IsSpawned || !officer.IsOnDuty || officer.Mode == OfficerMode.Search) return;
            var travel = Vector3.ProjectOnPlane(hit.moveDirection, Vector3.up);
            if (Vector3.Dot(travel, hit.normal) < -.15f)
                OfficerContactRpc(officer.NetworkObject);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void OfficerContactRpc(NetworkObjectReference reference)
        {
            if (!IsOutOfControl || IsTraining || !reference.TryGet(out var target)
                || !target.TryGetComponent<OfficerNpc>(out var officer) || officer.Mode == OfficerMode.Search
                || !officer.IsOnDuty || !TryGetComponent<PlayerHeat>(out var heat) || heat.IsBusy) return;
            // Allow a short lead for the owner's interpolated position on the host.
            var delta = officer.transform.position - transform.position;
            if (Mathf.Abs(delta.y) > 1.6f || delta.sqrMagnitude > 2.25f * 2.25f) return;
            ServerKnockedDown(officer);
        }

        /// <summary>Host: an officer tried to stop this player while they're out of control.</summary>
        public void ServerKnockedDown(OfficerNpc officer)
        {
            var s = Settings;
            if (!IsServer || !IsOutOfControl || s == null || officer == null || !officer.IsOnDuty)
                return;
            officer.ServerKnockDown(s.KnockdownSeconds, GetComponent<PlayerHeat>());
            HeatDirector.Instance?.ServerAddDistrictHeat(s.KnockdownHeat);
            TooAngryRpc($"You flattened {officer.DisplayName}. RUN.", RpcTarget.Single(OwnerClientId, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void ControlRpc(bool lost, RpcParams rpcParams)
        {
            if (lost)
                UI.PhoneController.Toast("ROID RAGE", "You've lost it. You're fast, you're loud, and any officer who grabs you hits the floor. " +
                                                      "No dealing, no fiddly work.", true);
            else
                UI.PhoneController.Toast("The crash", "It's over. You're shaky, embarrassed and a little bit sore.", false);
        }
    }
}
