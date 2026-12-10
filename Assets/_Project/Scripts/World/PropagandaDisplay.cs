using ProteinUnderground.Regime;
using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>
    /// A billboard or screen whose slogan follows the regime's mood (active decrees, arrests, district heat).
    /// Every peer works the text out from synced state, so all players read the same slogan. Presentation only.
    /// </summary>
    public class PropagandaDisplay : MonoBehaviour
    {
        [SerializeField] TextMesh[] m_Texts;
        [Tooltip("Which slogan in the rotation this display shows; neighbours with different slots show different slogans.")]
        [SerializeField] int m_Slot;
        [SerializeField] string m_Fallback = "STAY WEAK.\nSTAY COMPLIANT.";

        float m_NextUpdate;
        string m_Shown;

        public int Slot => m_Slot;
        public string Shown => m_Shown;

        void Awake()
        {
            // Before a game starts, a billboard keeps whatever it was built with.
            if (m_Texts != null && m_Texts.Length > 0 && m_Texts[0] != null && !string.IsNullOrEmpty(m_Texts[0].text))
                m_Fallback = m_Texts[0].text;
        }

        void Update()
        {
            if (Time.unscaledTime < m_NextUpdate)
                return;
            m_NextUpdate = Time.unscaledTime + 1f;
            var regime = RegimeDirector.Instance;
            var text = regime != null && regime.IsSpawned ? regime.SloganFor(m_Slot) : string.Empty;
            if (string.IsNullOrEmpty(text))
                text = m_Fallback;
            if (text == m_Shown)
                return;
            m_Shown = text;
            if (m_Texts == null)
                return;
            foreach (var mesh in m_Texts)
                if (mesh != null)
                    mesh.text = text;
        }
    }
}
