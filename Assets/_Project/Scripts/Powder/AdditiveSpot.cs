using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Powder
{
    /// <summary>
    /// A place where an additive turns up every few days (0.1.28): a beehive, an old gym locker, a drain. The host decides when there
    /// is something (<see cref="BlendDirector.IsFindReady"/>); this only shows it, with a small glint, and asks for it.
    /// </summary>
    public class AdditiveSpot : MonoBehaviour, IInteractable
    {
        [Tooltip("Position in the blend settings' additives + 1.")]
        [SerializeField] int m_Extra;
        [Tooltip("Position in the blend director's list of spots.")]
        [SerializeField] int m_Index;
        [Tooltip("Shown while there is something to take.")]
        [SerializeField] GameObject m_Goods;
        [SerializeField] Transform m_Glint;
        [SerializeField] Collider m_Reach;

        public int Extra => m_Extra;

        BlendAdditive Additive => BlendDirector.Instance != null ? AdditiveRules.Get(m_Extra, BlendDirector.Instance.Settings) : null;

        public bool CanInteract => BlendDirector.Instance != null && BlendDirector.Instance.IsFindReady(m_Index) && Additive?.Product != null;

        public string InteractionText => Additive?.Product != null ? $"Take the {Additive.Product.DisplayName}\n{Additive.Line}" : string.Empty;

        public void Interact() => BlendDirector.Instance.RequestPickUp(m_Index);

        void Update()
        {
            var ready = CanInteract;
            if (m_Goods != null && m_Goods.activeSelf != ready)
                m_Goods.SetActive(ready);
            if (m_Reach != null && m_Reach.enabled != ready)
                m_Reach.enabled = ready;
            if (ready && m_Glint != null)
            {
                m_Glint.Rotate(0f, 120f * Time.deltaTime, 0f);
                m_Glint.localScale = Vector3.one * (0.07f + 0.03f * Mathf.Sin(Time.time * 4f));
            }
        }
    }
}
