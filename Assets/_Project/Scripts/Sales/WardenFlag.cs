using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>
    /// Local fixture: a Ministry flag over a block warden's door, and a lamp in the window above it that glows while they
    /// are home and watching. When they spot something, a phone comes out of the window, pointed at whoever did it.
    /// Use the flag to slip an envelope under the door.
    /// </summary>
    public sealed class WardenFlag : MonoBehaviour, IInteractable
    {
        readonly List<Object> m_Owned = new();
        SalesDirector m_Sales;
        int m_Index;
        Transform m_Lamp, m_Phone;

        internal static WardenFlag Install(SalesDirector sales, int index, WardenState warden)
        {
            var flag = new GameObject($"Warden flag {index}").AddComponent<WardenFlag>();
            flag.m_Sales = sales;
            flag.m_Index = index;
            var outward = warden.Outward.sqrMagnitude > 0.001f ? warden.Outward : Vector3.forward;
            flag.transform.SetPositionAndRotation(warden.Door, Quaternion.LookRotation(outward));

            var mesh = new FarmMesh(flag.transform, flag.m_Owned);
            // A pole out from the wall beside the door, with a green flag and the Ministry's leaf.
            mesh.Tube(0x344052, 0.025f, new Vector3(0.9f, 2.3f, 0.05f), new Vector3(0.9f, 2.75f, 0.75f));
            mesh.Box(new Vector3(0.9f, 2.45f, 0.55f), new Vector3(0.02f, 0.42f, 0.55f), 0x568D47, 0.005f, new Vector3(-35f, 0f, 0f));
            mesh.Oval(new Vector3(0.915f, 2.45f, 0.55f), new Vector3(0.01f, 0.1f, 0.1f), 0xFFF1C7);
            // A plaque by the door.
            mesh.Box(new Vector3(-0.8f, 1.5f, 0.06f), new Vector3(0.36f, 0.22f, 0.03f), 0xFFBC35, 0.01f);
            mesh.Box(new Vector3(-0.8f, 1.5f, 0.08f), new Vector3(0.3f, 0.05f, 0.01f), 0x344052, 0.003f);
            mesh.Batch("Block warden flag");
            mesh.Box(new Vector3(0f, 2.7f, 0.12f), new Vector3(0.5f, 0.4f, 0.03f), 0xFFE08A, 0.01f);
            flag.m_Lamp = mesh.Batch("Warden window lamp", true);
            mesh.Finish();

            // Two sleeves and a phone, leaning out of the window. Turned towards the subject while filming.
            flag.m_Phone = new GameObject("Warden phone").transform;
            flag.m_Phone.SetParent(flag.transform, false);
            flag.m_Phone.localPosition = new Vector3(0f, 2.6f, 0.4f);
            var phone = new FarmMesh(flag.m_Phone, flag.m_Owned);
            phone.Box(new Vector3(0f, 0f, 0.12f), new Vector3(0.2f, 0.105f, 0.014f), 0x203441, 0.006f);
            phone.Box(new Vector3(-0.065f, 0.02f, 0.13f), new Vector3(0.04f, 0.04f, 0.006f), 0x46586A, 0.003f);
            phone.Oval(new Vector3(-0.065f, 0.02f, 0.135f), new Vector3(0.012f, 0.012f, 0.004f), 0x0B1016);
            for (var side = -1; side <= 1; side += 2)
            {
                phone.Oval(new Vector3(side * 0.105f, -0.015f, 0.11f), new Vector3(0.03f, 0.042f, 0.032f), 0xE8B78E);
                phone.Tube(0x568D47, 0.042f, new Vector3(side * 0.115f, -0.04f, 0.09f), new Vector3(side * 0.2f, -0.16f, -0.3f));
            }
            phone.Batch("Raised phone");
            phone.Finish();

            var trigger = flag.gameObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1.1f, 0.45f);
            trigger.size = new Vector3(1.4f, 2.2f, 0.3f);
            flag.Update();
            return flag;
        }

        void OnDestroy()
        {
            foreach (var part in m_Owned)
                if (part) Destroy(part);
        }

        bool TryWarden(out WardenState warden)
        {
            warden = default;
            if (m_Sales == null || m_Index >= m_Sales.WardenCount)
                return false;
            warden = m_Sales.WardenAt(m_Index);
            return true;
        }

        void Update()
        {
            var lit = TryWarden(out var w) && w.LightOn;
            if (m_Lamp && m_Lamp.gameObject.activeSelf != lit)
                m_Lamp.gameObject.SetActive(lit);
            var subject = m_Sales != null ? SnitchShot.Subject(m_Sales, w.Filming) : null;
            if (!m_Phone)
                return;
            if (m_Phone.gameObject.activeSelf != (subject != null))
                m_Phone.gameObject.SetActive(subject != null);
            if (subject != null)
                m_Phone.LookAt(subject.position + Vector3.up * 1.2f);
        }

        public bool CanInteract => TryWarden(out _);

        public string InteractionText
        {
            get
            {
                if (!TryWarden(out var w))
                    return string.Empty;
                var name = m_Sales.Citizens?.Get(w.Citizen)?.DisplayName ?? "Block warden";
                var state = GameState.Instance;
                if (state != null && state.Now < w.BribedUntil)
                    return $"{name}, block warden · Paid off until {SalesText.Clock(w.BribedUntil)}";
                var watching = w.Filming != 0 ? "filming someone!" : w.LightOn ? "light on, watching" : "light off";
                return $"Slip ${m_Sales.Snitch.BribeCost} under {name}'s door · Block warden, {watching}";
            }
        }

        public void Interact()
        {
            if (TryWarden(out var w) && GameState.Instance != null && GameState.Instance.Now >= w.BribedUntil)
                m_Sales.RequestBribe(m_Index);
        }
    }
}
