using ProteinUnderground.Regime;
using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>
    /// Host: how many officers walk a sniffer dog. Heat brings them out (the district's, or that of the hottest player), and so do
    /// some decrees. Dogs join and leave an officer only where nobody sees it.
    /// </summary>
    public partial class HeatDirector
    {
        int m_HeatDogs, m_DogsWanted;
        float m_NextDogCheck;

        /// <summary>Development menu: at least this many dogs, straight away.</summary>
        public int DebugDogs { get; set; }

        void ServerTickDogs()
        {
            if (Time.time < m_NextDogCheck)
                return;
            m_NextDogCheck = Time.time + 1f;

            var hottest = 0f;
            foreach (var player in PlayerHeat.All)
                if (player != null && player.IsSpawned)
                    hottest = Mathf.Max(hottest, player.Heat);
            m_HeatDogs = DogRules.ForHeat(m_DistrictHeat.Value, hottest, m_HeatDogs, m_Settings);
            var wanted = DogRules.Total(m_HeatDogs, RegimeDirector.Modifiers.PoliceDogs);
            // Day one teaches that packing works. That lesson comes first.
            if (Progress.StoryMission.Active)
                wanted = 0;
            wanted = Mathf.Max(wanted, Mathf.Min(DebugDogs, DogRules.MaxDogs));
            if (wanted > 0 && m_DogsWanted == 0)
                NoticeRpc(0, LawNotice.DogsOut, 0);
            m_DogsWanted = wanted;

            var dogs = 0;
            var taken = 0;
            foreach (var officer in OfficerNpc.All)
            {
                if (officer == null || !officer.IsSpawned || !officer.HasDog)
                    continue;
                if ((dogs >= wanted || officer.Mode == OfficerMode.OffDuty) && officer.CanReturnDog && officer.Unwatched())
                {
                    officer.ServerSetDog(-1);
                    continue;
                }
                dogs++;
                taken |= 1 << officer.DogIndex;
            }
            foreach (var officer in OfficerNpc.All)
            {
                if (dogs >= wanted)
                    break;
                if (officer == null || !officer.CanTakeDog || (DebugDogs == 0 && !officer.Unwatched()))
                    continue;
                var dog = 0;
                while (dog < DogRules.MaxDogs - 1 && (taken & (1 << dog)) != 0)
                    dog++;
                officer.ServerSetDog(dog);
                taken |= 1 << dog;
                dogs++;
            }
        }

        internal void ServerDogNotice(PlayerHeat player, LawNotice notice, int dog) =>
            NoticeRpc(player.OwnerClientId, notice, (ulong)Mathf.Max(0, dog));
    }
}
