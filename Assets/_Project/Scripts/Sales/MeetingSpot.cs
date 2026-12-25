using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>A named place in town where customers will meet you, such as an alley.</summary>
    public class MeetingSpot : MonoBehaviour
    {
        [SerializeField] string m_DisplayName = "Meeting spot";
        public bool requiresMapleHeights;
        public bool requiresCrownPark;
        public bool requiresHarbour;
        public bool requiresMinistry;
        public bool Available => (!requiresMapleHeights || Progress.ProgressDirector.MapleHeightsOpen)
            && (!requiresCrownPark || Progress.ProgressDirector.CrownParkOpen)
            && (!requiresHarbour || Progress.ProgressDirector.HarbourOpen)
            && (!requiresMinistry || Progress.ProgressDirector.MinistryOpen);

        public World.TownArea Area => requiresCrownPark ? World.TownArea.CrownPark
            : requiresMapleHeights ? World.TownArea.MapleHeights
            : requiresHarbour ? World.TownArea.Harbour
            : requiresMinistry ? World.TownArea.Ministry : World.TownArea.Burrows;

        public string DisplayName => m_DisplayName;

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.55f, 0.85f, 0.3f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, 1.5f);
        }
    }
}
