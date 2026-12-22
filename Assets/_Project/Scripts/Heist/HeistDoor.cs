using System;
using ProteinUnderground.Interaction;
using ProteinUnderground.World;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Heist
{
    /// <summary>One of the Evidence Room's two doors. Part of the generated room; the host decides whether it's open.</summary>
    public sealed class HeistDoor : MonoBehaviour, IUsableWithFullHands
    {
        HeistDoorKind m_Kind;
        Transform m_Leaf;
        BoxCollider m_Solid;
        NavMeshObstacle m_Carve;
        float m_Amount;

        internal static void Add(Transform owner, HeistDoorKind kind, Vector3 at, float yaw, float width, float height, Func<Transform, FarmMesh> mesh)
        {
            var go = new GameObject(kind == HeistDoorKind.Quiet ? "Evidence room door" : "Evidence room back door") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(owner, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var door = go.AddComponent<HeistDoor>();
            door.m_Kind = kind;
            door.m_Leaf = new GameObject("Leaf") { hideFlags = HideFlags.DontSave }.transform;
            door.m_Leaf.SetParent(go.transform, false);
            door.m_Leaf.localPosition = Vector3.left * (width * 0.5f);

            var m = mesh(door.m_Leaf);
            var back = kind == HeistDoorKind.Back;
            int paint = back ? 0x5C6C78 : 0x5E8F6B, dark = 0x26333A, brass = 0xF3AE40;
            m.Box(new(width * 0.5f, height * 0.5f, 0f), new(width, height, 0.09f), paint, 0.015f);
            foreach (var side in new[] { -1, 1 })
            {
                if (back)
                    for (var i = 0; i < 4; i++)
                        m.Box(new(width * 0.5f, 0.35f + i * 0.56f, side * 0.05f), new(width - 0.12f, 0.09f, 0.03f), dark, 0.01f);
                else
                    foreach (var y in new[] { 0.62f, 1.72f })
                        m.Box(new(width * 0.5f, y, side * 0.05f), new(width - 0.3f, 0.86f, 0.025f), 0xB8DBB3, 0.012f);
                m.Box(new(width - 0.13f, 1.08f, side * 0.055f), new(0.13f, 0.3f, 0.02f), dark, 0.01f);
                m.Oval(new(width - 0.13f, 1.13f, side * 0.1f), Vector3.one * 0.05f, brass, 12);
                m.Box(new(width - 0.13f, 1f, side * 0.067f), new(0.02f, 0.05f, 0.01f), brass, 0f);
            }
            m.Batch("Door leaf");
            m.Finish();

            door.m_Solid = go.AddComponent<BoxCollider>();
            door.m_Solid.center = Vector3.up * (height * 0.5f);
            door.m_Solid.size = new Vector3(width + 0.08f, height, 0.14f);
            door.m_Solid.enabled = Application.isPlaying; // the navmesh goes through; a closed door carves it
            if (!Application.isPlaying)
                return;
            door.m_Carve = go.AddComponent<NavMeshObstacle>();
            door.m_Carve.shape = NavMeshObstacleShape.Box;
            door.m_Carve.center = Vector3.up * (height * 0.5f);
            door.m_Carve.size = new Vector3(width + 0.4f, height, 0.4f);
            door.m_Carve.carving = true;
            door.m_Carve.carveOnlyStationary = false;
        }

        static HeistDirector Director => HeistDirector.Instance;
        bool Open => Director != null && Director.DoorOpen(m_Kind);

        public bool CanInteract => Director != null && Director.IsOpen && !Open;

        public string InteractionText
        {
            get
            {
                if (!Director.CanEnter)
                    return "Try the Evidence Room door\nStill full of officers. Come back after curfew";
                if (Player.FirstPersonController.Local != null && EvidenceRoom.Contains(Player.FirstPersonController.Local.transform.position))
                    return "Open the door from the inside";
                return m_Kind == HeistDoorKind.Quiet
                    ? HeistDirector.GaryHelps() ? "Unlock with Officer Gary's key\nQuiet" : "Try the Evidence Room door\nOfficer Gary has the key"
                    : $"Shoulder the back door open\nLoud, and takes {HeistRules.BackDoorMuscle:0} muscle";
            }
        }

        public void Interact() => Director.RequestDoor(m_Kind);

        void Update()
        {
            if (!Application.isPlaying)
                return;
            var open = Open;
            if (m_Solid.enabled == open)
                m_Solid.enabled = !open;
            if (m_Carve != null && m_Carve.enabled == open)
                m_Carve.enabled = !open;
            var goal = open ? 1f : 0f;
            if (Mathf.Approximately(m_Amount, goal))
                return;
            m_Amount = Mathf.MoveTowards(m_Amount, goal, Time.deltaTime / (m_Kind == HeistDoorKind.Back ? 0.22f : 0.7f));
            // Into the room.
            m_Leaf.localRotation = Quaternion.Euler(0f, 100f * Mathf.SmoothStep(0f, 1f, m_Amount), 0f);
        }
    }
}
