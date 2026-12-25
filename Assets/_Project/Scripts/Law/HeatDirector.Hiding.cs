using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Player;
using ProteinUnderground.World;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>
    /// Getting away from officers, host-owned: who is in which hiding place, holding your breath in the pond, keeping up with the
    /// yoga class, and officers calling for backup.
    /// </summary>
    public partial class HeatDirector
    {
        readonly Dictionary<ulong, float> m_NextBackup = new();
        float m_BreathTicked;

        static double ServerNow => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening
            ? NetworkManager.Singleton.ServerTime.Time : Time.timeAsDouble;

        public static bool YogaClassOn => GameState.Instance != null && GameState.Instance.IsSpawned
                                          && YogaRules.IsOn(GameState.Instance.Now);

        /// <summary>The last ten seconds or so.</summary>
        public static bool YogaClassEnding => YogaClassOn && YogaRules.TryGetClass(GameState.Instance.Now, out var hours)
                                              && hours > YogaRules.Length - 0.25;

        /// <summary>The class changes pose at the same moment on every PC.</summary>
        public static long YogaBeat => HideRules.Beat(ServerNow);
        public static float SinceYogaPose => HideRules.SincePose(ServerNow);

        /// <summary>Whoever is hiding there, or null.</summary>
        public static PlayerHeat WhoIsIn(int place)
        {
            foreach (var player in PlayerHeat.All)
                if (player != null && player.IsSpawned && player.Hideout == place)
                    return player;
            return null;
        }

        // ================================================================ requests

        public void RequestHide(int place) => HideRpc(place);
        public void RequestLeaveHideout() => LeaveHideoutRpc();
        public void RequestPose() => PoseRpc();

        [Rpc(SendTo.Server)]
        void HideRpc(int place, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var player = FindPlayer(sender);
            var spot = HidingSpot.Find(place);
            if (player == null || spot == null || player.IsBusy || player.IsHidden)
                return;
            var body = player.GetComponent<FirstPersonController>();
            var muscle = player.GetComponent<Gains.PlayerMuscle>();
            if (muscle != null && (muscle.IsTraining || muscle.IsOutOfControl))
                return;
            HideRefusal? no = null;
            if (!InteractionRules.IsClientInRange(NetworkManager, sender, spot.transform.position)) no = HideRefusal.TooFar;
            else if (WhoIsIn(place) != null) no = HideRefusal.Taken;
            else if (Heist.HeistDirector.Carrying(player)) no = HideRefusal.HandsFull;
            else if (body != null && body.Riding) no = HideRefusal.OnBike;
            else if (spot.Kind == HideKind.Yoga && !YogaClassOn) no = HideRefusal.ClassOver;
            else
                foreach (var officer in OfficerNpc.All)
                    if (officer != null && officer.Pursuing(sender)
                        && (officer.Tackling || Vector3.Distance(officer.transform.position, player.transform.position) < HideRules.NoTimeRange))
                        no = HideRefusal.TooClose;
            if (no.HasValue)
            {
                NoticeRpc(sender, LawNotice.HideRefused, (ulong)no.Value);
                return;
            }
            ServerGoHide(player, place);
        }

        [Rpc(SendTo.Server)]
        void LeaveHideoutRpc(RpcParams rpcParams = default)
        {
            var player = FindPlayer(rpcParams.Receive.SenderClientId);
            if (player != null && player.IsTuckedAway)
                player.ServerHide(HideRules.Nowhere);
        }

        [Rpc(SendTo.Server)]
        void PoseRpc(RpcParams rpcParams = default)
        {
            var player = FindPlayer(rpcParams.Receive.SenderClientId);
            if (player == null || player.Hiding != HideKind.Yoga)
                return;
            var beat = YogaBeat;
            // On time counts once. Moving while everybody else stands still is as bad as not moving.
            if (player.ServerPosedBeat < beat && HideRules.InTime(SinceYogaPose))
                player.ServerPosedBeat = beat;
            else if (!HideRules.InTime(SinceYogaPose))
                ServerWobble(player);
        }

        // ================================================================ host

        /// <summary>Officers who are looking at them right now know where they went.</summary>
        void ServerGoHide(PlayerHeat player, int place)
        {
            foreach (var officer in OfficerNpc.All)
                if (officer != null && officer.IsSpawned)
                    officer.ServerNoteHide(player);
            player.ServerHide(place);
        }

        void ServerTickHideouts()
        {
            // The real time since the last tick: a tick is always a frame late, and the seconds of air on screen must be right.
            var seconds = Mathf.Min(1f, Time.time - m_BreathTicked);
            m_BreathTicked = Time.time;
            foreach (var player in PlayerHeat.All)
            {
                if (player == null || !player.IsSpawned)
                    continue;
                if (player.IsBusy)
                {
                    player.ServerHide(HideRules.Nowhere);
                    continue;
                }
                ServerTickPond(player, seconds);
                if (!player.IsTuckedAway)
                    continue;
                // Moved by something else (the day ended, a teleport), or the class packed up.
                var spot = HidingSpot.Find(player.Hideout);
                var settled = ServerNow - player.ServerHidAt > 1.5;
                if (spot == null || (settled && Vector3.Distance(player.transform.position, spot.Inside) > 2.5f)
                    || (spot.Kind == HideKind.Yoga && !YogaClassOn))
                {
                    if (spot != null && spot.Kind == HideKind.Yoga && !YogaClassOn)
                        NoticeRpc(player.OwnerClientId, LawNotice.HideRefused, (ulong)HideRefusal.ClassOver);
                    player.ServerHide(HideRules.Nowhere);
                    continue;
                }
                if (spot.Kind == HideKind.Yoga && player.ServerPosedBeat < YogaBeat && !HideRules.InTime(SinceYogaPose))
                {
                    player.ServerPosedBeat = YogaBeat;
                    ServerWobble(player);
                }
            }
        }

        void ServerTickPond(PlayerHeat player, float seconds)
        {
            var under = player.Hiding == HideKind.Pond;
            player.ServerBreath = HideRules.StepBreath(player.ServerBreath, under, seconds);
            if (player.IsTuckedAway)
                return;
            var body = player.GetComponent<FirstPersonController>();
            var ducked = body != null && body.IsCrouching && !body.Riding && !Heist.HeistDirector.Carrying(player)
                         && WillowPond.Depth(player.transform.position) > HideRules.DiveDepth;
            if (!ducked)
                player.ServerGasping = false; // stood up: ready for another go
            if (under && (!ducked || player.ServerBreath <= 0f))
            {
                player.ServerGasping = ducked;
                player.ServerHide(HideRules.Nowhere);
                if (ducked)
                    NoticeRpc(player.OwnerClientId, LawNotice.OutOfBreath, 0);
            }
            else if (!under && ducked && !player.ServerGasping && player.ServerBreath >= HideRules.BreathToDive)
                ServerGoHide(player, HideRules.Pond);
        }

        /// <summary>Out of step with the class: any officer who sees it knows a fake citizen when they see one.</summary>
        void ServerWobble(PlayerHeat player)
        {
            var seen = false;
            foreach (var officer in OfficerNpc.All)
                if (officer != null && officer.IsSpawned)
                    seen |= officer.ServerSpotWobble(player);
            NoticeRpc(player.OwnerClientId, LawNotice.Wobbled, seen ? 1ul : 0ul);
        }

        /// <summary>Host: an officer pulls somebody out of their hiding place.</summary>
        internal void ServerFoundHiding(PlayerHeat player, HideKind kind) => NoticeRpc(player.OwnerClientId, LawNotice.HideoutFound, (ulong)kind);

        /// <summary>Host: a long chase brings the nearest free officer running to where the player is now.</summary>
        internal void ServerCallBackup(PlayerHeat target)
        {
            var id = target.OwnerClientId;
            var days = Days.DayDirector.Instance;
            if (target.Heat < HideRules.BackupHeat && !(days != null && days.IsCurfewNow))
                return;
            if (World.SewerRules.Below(target.transform.position))
                return; // nobody in the street hears a whistle down there
            if (m_NextBackup.TryGetValue(id, out var next) && Time.time < next)
                return;
            m_NextBackup[id] = Time.time + HideRules.BackupEvery;
            OfficerNpc nearest = null;
            var best = HideRules.BackupRange;
            foreach (var officer in OfficerNpc.All)
            {
                if (officer == null || !officer.CanBackUp)
                    continue;
                var distance = Vector3.Distance(officer.transform.position, target.transform.position);
                if (distance >= best)
                    continue;
                best = distance;
                nearest = officer;
            }
            if (nearest == null)
                return;
            nearest.ServerInvestigate(target.transform.position);
            NoticeRpc(id, LawNotice.BackupCalled, id);
        }

        [Rpc(SendTo.Everyone)]
        void BangRpc(int place)
        {
            var spot = HidingSpot.Find(place);
            if (!spot)
                return;
            spot.Rattle();
            Audio.GameAudio.Instance?.PlayAt(Audio.SoundId.Knock, spot.transform.position);
        }

        /// <summary>Host: an officer bangs on a bin.</summary>
        internal void ServerBang(int place) => BangRpc(place);

        /// <summary>Host, development menu: the nearest patrolling officer comes after this player.</summary>
        public void ServerDebugChase(PlayerHeat player)
        {
            if (!IsServer || player == null)
                return;
            OfficerNpc nearest = null;
            foreach (var officer in OfficerNpc.All)
                if (officer != null && officer.CanBackUp && (nearest == null
                    || (officer.transform.position - player.transform.position).sqrMagnitude < (nearest.transform.position - player.transform.position).sqrMagnitude))
                    nearest = officer;
            if (nearest != null)
                nearest.ServerDebugChase(player);
        }
    }
}
