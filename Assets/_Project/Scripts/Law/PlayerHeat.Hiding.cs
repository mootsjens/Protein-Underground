using ProteinUnderground.Player;
using Unity.Netcode;

namespace ProteinUnderground.Law
{
    /// <summary>Where this player is hiding from the officers, if anywhere. Written by the host (<see cref="HeatDirector"/>).</summary>
    public partial class PlayerHeat
    {
        readonly NetworkVariable<int> m_Hideout = new(HideRules.Nowhere);
        readonly NetworkVariable<double> m_BreathEnds = new();

        public int Hideout => m_Hideout.Value;
        public HideKind Hiding => HideRules.KindOf(m_Hideout.Value);
        public bool IsHidden => Hiding != HideKind.None;
        /// <summary>In a bin or on a mat: no walking until you leave it.</summary>
        public bool IsTuckedAway => Hiding is HideKind.Bin or HideKind.Yoga;
        /// <summary>Server time (real seconds) at which someone under water has to come up.</summary>
        public double BreathEnds => m_BreathEnds.Value;

        // Host only.
        internal float ServerBreath = HideRules.Breath;
        internal bool ServerGasping;
        internal double ServerHidAt;
        internal long ServerPosedBeat;

        internal void ServerHide(int place)
        {
            if (!IsServer || m_Hideout.Value == place)
                return;
            ServerHidAt = NetworkManager.ServerTime.Time;
            ServerPosedBeat = HideRules.BeatOnJoining(ServerHidAt); // the pose they walk in on doesn't count
            if (place == HideRules.Pond)
                m_BreathEnds.Value = ServerHidAt + ServerBreath;
            m_Hideout.Value = place;
        }

        void OnHideoutChanged(int previous, int current)
        {
            foreach (var place in new[] { previous, current })
            {
                var spot = HidingSpot.Find(place);
                if (!spot || spot.Kind != HideKind.Bin)
                    continue;
                spot.Rattle();
                Audio.GameAudio.Instance?.PlayAt(Audio.SoundId.Knock, spot.transform.position);
            }
            if (IsOwner && FirstPersonController.Local != null && FirstPersonController.Local.NetworkObject == NetworkObject)
                FirstPersonController.Local.ChangeHideout(previous, current);
            Changed?.Invoke();
        }
    }
}
