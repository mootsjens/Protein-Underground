using System;
using ProteinUnderground.Interaction;
using ProteinUnderground.Player;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.World
{
    /// <summary>One of the Ministry's doors, or the bookcase that is one. The host decides whether it's open (<see cref="MinistryDirector"/>).
    /// Local X runs along the door; it swings towards local -Z.</summary>
    public sealed class MinistryDoor : MonoBehaviour, IUsableWithFullHands
    {
        MinistryDoorKind kind;
        Transform[] leaves;
        BoxCollider solid;
        NavMeshObstacle carve;
        float width, amount;

        internal static void Add(Transform owner, MinistryDoorKind kind, float yaw, float width, float height, Func<Transform, FarmMesh> mesh)
        {
            var go = new GameObject($"Ministry door {kind}") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(owner, false);
            go.transform.SetLocalPositionAndRotation(Ministry.DoorPoint(kind), Quaternion.Euler(0f, yaw, 0f));
            var door = go.AddComponent<MinistryDoor>();
            door.kind = kind;
            door.width = width;
            bool pair = width > 1.9f, shelf = kind == MinistryDoorKind.Bookcase;
            door.leaves = new Transform[pair ? 2 : 1];
            for (int i = 0; i < door.leaves.Length; i++)
            {
                int s = i == 0 ? 1 : -1; // the way the leaf runs from its hinge
                var leaf = new GameObject("Leaf") { hideFlags = HideFlags.DontSave }.transform;
                leaf.SetParent(go.transform, false);
                leaf.localPosition = shelf ? Vector3.zero : Vector3.left * (s * width / 2f);
                door.leaves[i] = leaf;
                var m = mesh(leaf);
                if (shelf) Books(m, width, height);
                else Leaf(m, kind, s, pair ? width / 2f - .004f : width - .02f, height);
                m.Batch("Door leaf");
                m.Finish();
            }

            door.solid = go.AddComponent<BoxCollider>();
            door.solid.center = new Vector3(0f, height / 2f, shelf ? -.12f : 0f);
            door.solid.size = new Vector3(width + .08f, height, shelf ? .42f : .16f);
            door.solid.enabled = Application.isPlaying; // the navmesh goes through; a closed door carves it
            if (!Application.isPlaying) return;
            door.carve = go.AddComponent<NavMeshObstacle>();
            door.carve.shape = NavMeshObstacleShape.Box;
            door.carve.center = Vector3.up * (height / 2f);
            door.carve.size = new Vector3(width + .4f, height, .4f);
            door.carve.carving = true;
            door.carve.carveOnlyStationary = false;
        }

        static void Leaf(FarmMesh m, MinistryDoorKind kind, int s, float w, float h)
        {
            bool plain = kind is MinistryDoorKind.Back or MinistryDoorKind.FireExit;
            int paint = kind switch { MinistryDoorKind.Back => 0x5c6c78, MinistryDoorKind.FireExit => 0xb23a2e, MinistryDoorKind.Studio => 0x27485c, _ => 0x5a3524 };
            int trim = plain ? 0x26333a : 0xf0b23e;
            m.Box(new(s * w / 2f, h / 2f, 0f), new(w, h, .1f), paint, .015f);
            foreach (int side in new[] { -1, 1 })
            {
                if (plain)
                    for (int i = 0; i < 3; i++)
                        m.Box(new(s * w / 2f, .4f + i * .7f, side * .055f), new(w - .14f, .1f, .03f), 0x26333a, .01f);
                else
                    foreach (float y in new[] { h * .27f, h * .72f })
                    {
                        m.Box(new(s * w / 2f, y, side * .052f), new(w - .26f, h * .38f, .03f), trim, .01f);
                        m.Box(new(s * w / 2f, y, side * .06f), new(w - .34f, h * .38f - .08f, .03f), paint, .01f);
                    }
                if (kind == MinistryDoorKind.FireExit && side > 0) // the side with the bar is the studio's
                    m.Box(new(s * w / 2f, 1.05f, .12f), new(w - .2f, .09f, .06f), 0xd9dfe2, .02f);
                else if (kind != MinistryDoorKind.FireExit)
                    m.Oval(new(s * (w - .14f), 1.08f, side * .11f), Vector3.one * .06f, 0xf0b23e, 12);
            }
        }

        /// <summary>His whole library. One book has been read.</summary>
        static void Books(FarmMesh m, float w, float h)
        {
            m.Box(new(0f, h / 2f, -.02f), new(w, h, .05f), 0x4a2b1e, 0f);
            foreach (int s in new[] { -1, 1 })
                m.Box(new(s * (w / 2f - .03f), h / 2f, -.18f), new(.07f, h, .34f), 0x5a3524, .01f);
            for (int row = 0; row <= 5; row++)
            {
                float y = .06f + row * (h - .12f) / 5f;
                m.Box(new(0f, y, -.18f), new(w, .06f, .34f), 0x6a4029, .01f);
                if (row == 5) break;
                float x = -w / 2f + .1f;
                for (int i = 0; x < w / 2f - .14f; i++)
                {
                    float thick = .05f + (i * 7 + row * 3) % 4 * .014f, tall = .27f + (i * 5 + row) % 3 * .03f;
                    bool salads = row == 2 && i == 9;
                    m.Box(new(x + thick / 2f, y + .03f + tall / 2f, salads ? -.27f : -.2f), new(thick, tall, .2f),
                        salads ? 0xd8432f : ((i + row) % 4) switch { 0 => 0x2f6a4b, 1 => 0x7c9a4e, 2 => 0xc9b98d, _ => 0x3d5a6b }, .006f);
                    x += thick + .012f;
                }
            }
        }

        bool Open => MinistryDirector.DoorOpen(kind);

        public bool CanInteract => Progress.ProgressDirector.MinistryOpen && !Open;

        public string InteractionText
        {
            get
            {
                var local = FirstPersonController.Local;
                bool inside = local && Ministry.IsInside(kind, local.transform.position);
                if (kind == MinistryDoorKind.Bookcase)
                    return "Take out \"1001 Salads\"\nThe only book here that has been read";
                if (inside) return "Open the door from the inside";
                if (!MinistryDirector.AfterHours)
                    return kind switch
                    {
                        MinistryDoorKind.Studio => "Try the studio door\nThey're filming \"Lettuce Pray\". Come back after curfew",
                        MinistryDoorKind.FireExit => "Try the fire exit\nNo handle on this side",
                        _ => "Try the staff door\nCome back after curfew",
                    };
                return kind switch
                {
                    MinistryDoorKind.Front => "Try the front doors\nLocked at curfew",
                    MinistryDoorKind.FireExit => "Try the fire exit\nNo handle on this side",
                    _ when MinistryDirector.HasKey => "Unlock with Clerk Parsnip's key\nQuiet",
                    _ => $"Shoulder the door open\nLoud, and takes {MinistryRules.DoorMuscle:0} muscle",
                };
            }
        }

        public void Interact()
        {
            if (MinistryDirector.Instance != null) MinistryDirector.Instance.RequestDoor(kind);
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            bool open = Open;
            if (solid.enabled == open) solid.enabled = !open;
            if (carve && carve.enabled == open) carve.enabled = !open;
            float goal = open ? 1f : 0f;
            if (Mathf.Approximately(amount, goal)) return;
            amount = Mathf.MoveTowards(amount, goal, Time.deltaTime / (kind == MinistryDoorKind.Bookcase ? 1.6f : .55f));
            float eased = Mathf.SmoothStep(0f, 1f, amount);
            if (kind == MinistryDoorKind.Bookcase)
            {
                leaves[0].localPosition = Vector3.right * (width * .98f * eased); // along the wall, in front of the panelling
                return;
            }
            for (int i = 0; i < leaves.Length; i++)
                leaves[i].localRotation = Quaternion.Euler(0f, (i == 0 ? 100f : -100f) * eased, 0f);
        }
    }

    /// <summary>The microphone in the TV studio: tell the town the truth, or tell it the prices.</summary>
    public sealed class MinistryMicrophone : MonoBehaviour, ISecondInteractable
    {
        internal static void Add(Transform owner)
        {
            var go = new GameObject("Studio microphone") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(owner, false);
            go.transform.localPosition = Ministry.MicPoint;
            var reach = go.AddComponent<BoxCollider>();
            reach.isTrigger = true;
            reach.size = new Vector3(2.6f, 1.2f, 1.3f);
            go.AddComponent<MinistryMicrophone>();
        }

        public bool CanInteract => MinistryDirector.AfterHours && !MinistryDirector.IsLive;
        public string InteractionText => !MinistryDirector.AirReady ? "Tap the microphone\nThey've unplugged it after last time"
            : MinistryDirector.SawTheSteak ? "Go on air: tell the town what he eats\nReputation, and every decree gets shakier"
            : "Go on air: tell the town the truth\nReputation, and every decree gets shakier";
        public void Interact() => MinistryDirector.Instance.RequestAir(CrewMessage.Truth);
        public bool CanInteractSecond => CanInteract && MinistryDirector.AirReady;
        public string SecondInteractionText => "Go on air: an advert for the crew (more orders for a day)";
        public void InteractSecond() => MinistryDirector.Instance.RequestAir(CrewMessage.Advert);
    }
}
