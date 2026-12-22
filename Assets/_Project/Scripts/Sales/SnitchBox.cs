using System.Collections.Generic;
using ProteinUnderground.Interaction;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>
    /// Local fixture: a yellow Ministry snitch box on a post beside a shop door. Every peer builds the same boxes in the same
    /// places; whether one is up, smashed or full of tips comes from <see cref="SalesDirector"/>.
    /// </summary>
    public sealed class SnitchBox : MonoBehaviour, ISecondInteractable
    {
        readonly List<Object> m_Owned = new();
        SalesDirector m_Sales;
        int m_Index;
        GameObject m_Whole, m_Wreck;
        BoxCollider m_Collider;

        internal static SnitchBox Install(SalesDirector sales, int index, BoxSite site)
        {
            var box = new GameObject($"Snitch box {index}").AddComponent<SnitchBox>();
            box.m_Sales = sales;
            box.m_Index = index;
            var ground = site.Position;
            if (Physics.Raycast(ground + Vector3.up * 3f, Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore))
                ground = hit.point;
            box.transform.SetPositionAndRotation(ground, Quaternion.LookRotation(site.Forward));

            var whole = new GameObject("Box");
            whole.transform.SetParent(box.transform, false);
            var mesh = new FarmMesh(whole.transform, box.m_Owned);
            mesh.Box(new Vector3(0f, 0.6f, 0f), new Vector3(0.08f, 1.2f, 0.08f), 0x344052, 0.01f);            // post
            mesh.Box(new Vector3(0f, 1.35f, 0.02f), new Vector3(0.46f, 0.56f, 0.3f), 0xFFBC35, 0.03f);         // box
            mesh.Box(new Vector3(0f, 1.66f, 0.02f), new Vector3(0.52f, 0.07f, 0.36f), 0x344052, 0.02f);        // lid
            mesh.Box(new Vector3(0f, 1.5f, 0.175f), new Vector3(0.28f, 0.035f, 0.02f), 0x1A1A1A, 0.005f);      // slot
            mesh.Box(new Vector3(0f, 1.3f, 0.175f), new Vector3(0.34f, 0.16f, 0.015f), 0xFFF1C7, 0.005f);      // label
            mesh.Box(new Vector3(-0.1f, 1.3f, 0.185f), new Vector3(0.07f, 0.07f, 0.01f), 0xC7523B, 0.003f);    // eye logo
            mesh.Batch("Snitch box");
            mesh.Finish();

            var wreck = new GameObject("Wreck");
            wreck.transform.SetParent(box.transform, false);
            var bits = new FarmMesh(wreck.transform, box.m_Owned);
            bits.Box(new Vector3(0f, 0.45f, 0f), new Vector3(0.08f, 0.9f, 0.08f), 0x344052, 0.01f, new Vector3(0f, 0f, 12f));
            bits.Box(new Vector3(0.35f, 0.08f, 0.2f), new Vector3(0.46f, 0.16f, 0.3f), 0xD59646, 0.03f, new Vector3(0f, 35f, 80f));
            bits.Box(new Vector3(-0.3f, 0.03f, 0.35f), new Vector3(0.2f, 0.02f, 0.14f), 0xFFF1C7, 0.003f, new Vector3(0f, 20f, 0f));
            bits.Batch("Smashed snitch box");
            bits.Finish();

            box.m_Whole = whole;
            box.m_Wreck = wreck;
            box.m_Collider = box.gameObject.AddComponent<BoxCollider>();
            box.m_Collider.isTrigger = true;
            box.m_Collider.center = new Vector3(0f, 1.3f, 0.05f);
            box.m_Collider.size = new Vector3(0.7f, 0.9f, 0.6f);
            box.Update();
            return box;
        }

        void OnDestroy()
        {
            foreach (var part in m_Owned)
                if (part) Destroy(part);
        }

        bool Decrees => Regime.RegimeDirector.Modifiers.Decrees.Count > 0;

        void Update()
        {
            if (m_Sales == null)
                return;
            var up = m_Sales.BoxUp(m_Index);
            var wrecked = !up && Decrees; // smashed; with no decrees in force the Ministry takes them down altogether
            if (m_Whole.activeSelf != up) m_Whole.SetActive(up);
            if (m_Wreck.activeSelf != wrecked) m_Wreck.SetActive(wrecked);
            if (m_Collider.enabled != up) m_Collider.enabled = up;
        }

        public bool CanInteract => m_Sales != null && m_Sales.BoxUp(m_Index);

        public string InteractionText
        {
            get
            {
                var tips = m_Sales != null ? m_Sales.TipsIn(m_Index) : 0;
                return tips > 0
                    ? $"Smash the snitch box · {tips} photo{(tips > 1 ? "s" : "")} inside"
                    : "Smash the snitch box · \"REPORT YOUR NEIGHBOURS. IT'S NEIGHBOURLY.\"";
            }
        }

        public void Interact() => m_Sales?.RequestSmash(m_Index);

        // ---------------------------------------------------------------- reporting a crew member

        /// <summary>The local player wants to report a crew member at this box: opens the form.</summary>
        public static event System.Action<int> ReportRequested;

        public bool CanInteractSecond => m_Sales != null && m_Sales.CanReportFriendAt(m_Index);

        public string SecondInteractionText => "Post a photo of a friend";

        public void InteractSecond() => ReportRequested?.Invoke(m_Index);
    }
}
