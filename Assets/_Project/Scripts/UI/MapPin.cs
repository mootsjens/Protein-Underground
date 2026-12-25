using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.UI
{
    /// <summary>A named place shown on the phone map, such as the garage or the checkpoint.</summary>
    public class MapPin : MonoBehaviour
    {
        static readonly List<MapPin> s_All = new List<MapPin>();

        [SerializeField] string m_Label = "PLACE";
        public bool requiresMapleHeights;
        public bool requiresCrownPark;
        public bool requiresHarbour;
        public bool requiresMinistry;
        [SerializeField] Color m_Color = new Color(0.95f, 0.85f, 0.4f);

        public static IReadOnlyList<MapPin> All => s_All;
        public string Label => requiresCrownPark && !Progress.ProgressDirector.CrownParkOpen
            ? m_Label + " (Kingpin)" : requiresMapleHeights && !Progress.ProgressDirector.MapleHeightsOpen
            ? m_Label + " (Supplier)" : requiresHarbour && !Progress.ProgressDirector.HarbourOpen
            ? m_Label + " (Distributor)" : requiresMinistry && !Progress.ProgressDirector.MinistryOpen
            ? m_Label + " (Liberator)" : m_Label;
        public Color Color => m_Color;

        internal void SetLabel(string label, Color color)
        {
            m_Label = label;
            m_Color = color;
        }

        void OnEnable() => s_All.Add(this);
        void OnDisable() => s_All.Remove(this);
    }
}
