using System.Collections.Generic;
using ProteinUnderground.Law;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Player
{
    /// <summary>Hiding from officers: inside a bin, on a yoga mat, or under water with a duck on your head.</summary>
    public partial class FirstPersonController
    {
        readonly List<Object> m_DecoyAssets = new();
        GameObject m_Decoy;
        bool m_OnMat;
        float m_NextThrow;

        internal bool IsCrouching => m_Crouching.Value;
        internal bool TuckedAway => riderHeat && riderHeat.IsTuckedAway;
        bool InBin => riderHeat && riderHeat.Hiding == HideKind.Bin;
        bool UnderWater => riderHeat && riderHeat.Hiding == HideKind.Pond;

        /// <summary>Owner: the host let us in or out.</summary>
        internal void ChangeHideout(int previous, int current)
        {
            var to = HidingSpot.Find(current);
            if (to)
            {
                TeleportTo(to.Inside, to.Yaw);
                return;
            }
            // Only climb out if we're still there: jail or a new day may already have moved us.
            var from = HidingSpot.Find(previous);
            if (from && (transform.position - from.Inside).sqrMagnitude < 4f)
                TeleportTo(from.Exit, from.Yaw);
        }

        void StayPut()
        {
            m_VerticalVelocity = 0f;
            if (m_Hurrying.Value)
                m_Hurrying.Value = false;
        }

        /// <summary>Every peer: what the others see.</summary>
        void ShowHiding()
        {
            if (!riderHeat || !m_Identity)
                return;
            var kind = riderHeat.Hiding;
            var body = m_Identity.Model;
            if (body)
            {
                var visible = kind is not (HideKind.Bin or HideKind.Pond);
                if (body.gameObject.activeSelf != visible)
                    body.gameObject.SetActive(visible);
                var mat = kind == HideKind.Yoga ? HidingSpot.Find(riderHeat.Hideout) : null;
                body.YogaPose = mat ? HideRules.PoseOf(HeatDirector.YogaBeat) : -1;
                if (mat)
                    body.transform.rotation = mat.transform.rotation; // look around without spinning on the mat
                else if (m_OnMat)
                    body.transform.localRotation = Quaternion.identity;
                m_OnMat = mat;
            }
            ShowDecoy(kind == HideKind.Pond && !IsOwner);
        }

        void ShowDecoy(bool show)
        {
            if (!show)
            {
                if (m_Decoy && m_Decoy.activeSelf)
                    m_Decoy.SetActive(false);
                return;
            }
            if (!m_Decoy)
            {
                m_Decoy = new GameObject("Suspicious duck");
                var paint = new FarmMesh(m_Decoy.transform, m_DecoyAssets);
                Bird.Duck(paint, m_Decoy.transform, true);
                paint.Finish();
            }
            if (!m_Decoy.activeSelf)
                m_Decoy.SetActive(true);
            var at = transform.position;
            at.y += WillowPond.Depth(at) + 0.02f * Mathf.Sin(Time.time * 2.3f);
            m_Decoy.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
        }

        void RemoveDecoy()
        {
            if (m_Decoy)
                Destroy(m_Decoy);
            foreach (var asset in m_DecoyAssets)
                if (asset)
                    Destroy(asset);
            m_DecoyAssets.Clear();
        }

        /// <summary>Owner: eyes just above the water, or behind the slit under the lid.</summary>
        void HidingView()
        {
            if (!m_CameraRoot)
                return;
            if (UnderWater)
                m_CameraRoot.localPosition = Vector3.up * (WillowPond.Depth(transform.position) + 0.1f);
            if (!InBin)
                return;
            var bin = HidingSpot.Find(riderHeat.Hideout);
            if (!bin)
                return;
            // Peeking out, not turning around in there.
            m_Yaw = bin.Yaw + Mathf.Clamp(Mathf.DeltaAngle(bin.Yaw, m_Yaw), -65f, 65f);
            m_Pitch = Mathf.Clamp(m_Pitch, -25f, 20f);
            m_CameraRoot.SetPositionAndRotation(bin.transform.TransformPoint(0f, 0.98f, 0.53f), Quaternion.Euler(m_Pitch, m_Yaw, 0f));
        }

        internal static bool HoldsSomethingToThrow =>
            Local && Local.HeldSlot >= 0 && Economy.InventoryContainer.LocalBackpack
            && HeatDirector.CanThrow(Economy.InventoryContainer.LocalBackpack.Get(Local.HeldSlot));

        /// <summary>Owner: throw one of what's in your hand, where you look.</summary>
        void ThrowHeld(Economy.InventoryContainer bag)
        {
            if (HeldSlot < 0 || Time.time < m_NextThrow || HeatDirector.Instance == null || !m_CameraRoot)
                return;
            if (!HeatDirector.CanThrow(bag.Get(HeldSlot)))
                return;
            m_NextThrow = Time.time + HideRules.ThrowCooldown;
            HeatDirector.Instance.RequestThrow(HeldSlot, m_CameraRoot.forward);
        }
    }
}
