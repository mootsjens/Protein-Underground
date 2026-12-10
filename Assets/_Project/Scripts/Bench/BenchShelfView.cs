using System.Collections.Generic;
using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.Bench
{
    /// <summary>
    /// Local presentation: puts a prop on the workbench shelves for the empty packaging in the bench shelf container, so the
    /// shelves are bare when it is empty and fill up as packaging goes in. Every client builds this from the synced slots.
    /// The places are child transforms in fill order; the props are per cover (tofu box, oat-milk carton, kale bag).
    /// </summary>
    public class BenchShelfView : MonoBehaviour
    {
        [SerializeField] InventoryContainer m_Container;
        [SerializeField] BenchShelfSettings m_Settings;
        [Tooltip("Where props go, in the order they fill.")]
        [SerializeField] Transform[] m_Places = new Transform[0];
        [Tooltip("One prop per cover index (0 tofu box, 1 oat-milk carton, 2 kale smoothie bag). Placeholders until the real models.")]
        [SerializeField] GameObject[] m_CoverProps = new GameObject[0];

        readonly List<GameObject> m_Shown = new List<GameObject>();
        readonly List<int> m_ShownCover = new List<int>();

        public int PlaceCount => m_Places.Length;
        public int ShownCount
        {
            get
            {
                var n = 0;
                foreach (var go in m_Shown)
                    if (go != null && go.activeSelf)
                        n++;
                return n;
            }
        }

        void OnEnable()
        {
            if (m_Container != null)
                m_Container.Changed += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            if (m_Container != null)
                m_Container.Changed -= Refresh;
        }

        float m_NextCheck;

        // A slow re-check as well: on a client the container can sync before the packaging list (the director) is there.
        void Update()
        {
            if (Time.unscaledTime < m_NextCheck)
                return;
            m_NextCheck = Time.unscaledTime + 1f;
            Refresh();
        }

        public void Refresh()
        {
            var director = Law.DisguiseDirector.Instance;
            var state = GameState.Instance;
            var covers = m_Container != null && m_Container.IsSpawned && director != null && state != null
                ? BenchShelfRules.PropCovers(m_Container.Snapshot(), m_Places.Length, m_Settings != null ? m_Settings.UnitsPerProp : 1,
                    director.WrapperProducts(state.Catalog), director.StoreWrapperProducts(state.Catalog))
                : new int[0];
            for (var i = 0; i < m_Places.Length; i++)
            {
                var cover = i < covers.Length ? covers[i] : -1;
                while (m_Shown.Count <= i)
                {
                    m_Shown.Add(null);
                    m_ShownCover.Add(-1);
                }
                if (m_ShownCover[i] != cover && m_Shown[i] != null)
                {
                    Destroy(m_Shown[i]);
                    m_Shown[i] = null;
                }
                if (cover >= 0 && m_Shown[i] == null && cover < m_CoverProps.Length && m_CoverProps[cover] != null)
                    m_Shown[i] = Spawn(m_CoverProps[cover], i);
                m_ShownCover[i] = m_Shown[i] != null ? cover : -1;
            }
        }

        GameObject Spawn(GameObject prefab, int place)
        {
            var anchor = m_Places[place];
            var go = Instantiate(prefab, anchor, false);
            go.SetActive(true);
            // A steady, per-place wobble: the same on every client and every time.
            var random = new System.Random(place * 7919 + 17);
            var degrees = m_Settings != null ? m_Settings.PropJitterDegrees : 0f;
            var metres = m_Settings != null ? m_Settings.PropJitterMetres : 0f;
            go.transform.localRotation = Quaternion.Euler(0f, ((float)random.NextDouble() * 2f - 1f) * degrees, 0f);
            go.transform.localPosition = new Vector3(((float)random.NextDouble() * 2f - 1f) * metres, 0f, 0f);
            return go;
        }
    }
}
