using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using ProteinUnderground.Player;
using UnityEngine;

namespace ProteinUnderground.Heist
{
    /// <summary>One spot on an evidence rack: some goods, an exhibit number, and whatever is written on the label.</summary>
    public sealed class EvidenceShelf : MonoBehaviour, IUsableWithFullHands
    {
        const int k_Shown = 4;
        /// <summary>How much bigger than in someone's hand, how far apart, and the top of the board below the spot.</summary>
        const float k_Scale = 1.8f, k_Apart = 0.34f, k_Board = 0.003f;
        int m_Spot, m_Exhibit = -1;
        TextMesh m_Label;
        BoxCollider m_Reach;
        HandProp[] m_Goods;
        // What the goods are drawn from last time, so nothing is touched while the shelf stays the same.
        EvidenceLot m_Drawn;

        internal static void Add(Transform owner, int spot, Vector3 at, float yaw, Material lettering)
        {
            var go = new GameObject("Evidence shelf") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(owner, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var shelf = go.AddComponent<EvidenceShelf>();
            shelf.m_Spot = spot;
            shelf.m_Reach = go.AddComponent<BoxCollider>();
            shelf.m_Reach.isTrigger = true;
            shelf.m_Reach.center = new Vector3(0f, 0.32f, 0.08f);
            shelf.m_Reach.size = new Vector3(1.5f, 0.78f, 0.62f);
            shelf.m_Reach.enabled = false;
            var text = new GameObject("Exhibit label") { hideFlags = HideFlags.DontSave };
            text.transform.SetParent(go.transform, false);
            text.transform.localPosition = new Vector3(0f, -0.05f, 0.29f);
            text.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            shelf.m_Label = text.AddComponent<TextMesh>();
            // Dark on Ron's yellow boards, cream on everybody else's steel.
            EvidenceRoom.SetUpText(shelf.m_Label, string.Empty, 0.012f, spot is >= HeistRules.RonSpotFrom and < HeistRules.RonSpotFrom + HeistRules.RonSpots
                ? EvidenceRoom.Ink : new Color(0.62f, 0.56f, 0.42f), lettering);
        }

        static HeistDirector Director => HeistDirector.Instance;

        public bool CanInteract => Director != null && Director.CanEnter && !Director.Lot(m_Spot).IsEmpty;
        public string InteractionText => Director.ShelfPrompt(m_Spot);
        public void Interact() => Director.RequestGrab(m_Spot);

        void Update()
        {
            if (!Application.isPlaying)
                return;
            var lot = Director != null && Director.IsSpawned ? Director.Lot(m_Spot) : default;
            if (m_Drawn.Equals(lot))
                return;
            m_Drawn = lot;
            m_Reach.enabled = !lot.IsEmpty;
            if (m_Exhibit != lot.Exhibit)
            {
                m_Exhibit = lot.Exhibit;
                m_Label.text = lot.Exhibit > 0 ? $"EXHIBIT {lot.Exhibit}" : string.Empty;
            }
            var catalog = GameState.Instance != null ? GameState.Instance.Catalog : null;
            var product = catalog != null && !lot.IsEmpty ? catalog.Get(lot.Product) : null;
            if (m_Goods == null)
            {
                m_Goods = new HandProp[k_Shown];
                for (var i = 0; i < k_Shown; i++)
                {
                    var go = new GameObject("Exhibit") { hideFlags = HideFlags.DontSave };
                    go.transform.SetParent(transform, false);
                    go.transform.localPosition = new Vector3((i - 1.5f) * k_Apart, 0f, i % 2 * 0.1f - 0.04f);
                    go.transform.localRotation = Quaternion.Euler(0f, 170f + (i * 37 + m_Spot * 23) % 30, 0f);
                    go.transform.localScale = Vector3.one * k_Scale;
                    m_Goods[i] = go.AddComponent<HandProp>();
                }
            }
            for (var i = 0; i < k_Shown; i++)
                m_Goods[i].Display(product != null && i < lot.Left ? product.Id : null);
            for (var i = 0; i < k_Shown; i++)
                Stand(m_Goods[i].transform);
        }

        /// <summary>On the board, not above it, and no wider than its share of it: every product has its own size.</summary>
        void Stand(Transform goods)
        {
            goods.localScale = Vector3.one * k_Scale;
            var shape = goods.GetComponentInChildren<MeshFilter>();
            if (shape == null)
                return;
            var bounds = shape.sharedMesh.bounds;
            var scale = Mathf.Min(k_Scale, k_Apart * 0.94f / Mathf.Max(0.01f, bounds.size.x));
            goods.localScale = Vector3.one * scale;
            var at = goods.localPosition;
            at.y = k_Board - (shape.transform.localPosition.y + bounds.min.y) * scale;
            goods.localPosition = at;
        }
    }
}
