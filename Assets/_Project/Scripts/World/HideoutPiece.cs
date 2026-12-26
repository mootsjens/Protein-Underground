using System;
using System.Collections.Generic;
using ProteinUnderground.Base;
using ProteinUnderground.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProteinUnderground.World
{
    /// <summary>
    /// The look of the things you live with in the garage and the lock-up. Colliders, stations and sizes belong to the object it
    /// sits on; this only draws. Local +Z is the side you stand on.
    /// </summary>
    [ExecuteAlways]
    public sealed partial class HideoutPiece : GeneratedModel
    {
        // Saved as a number in the scene: only add at the end.
        public enum Kind { Fridge, Blender, Gym, Bed, Sink, Envelope, WageTin, CashDrop, ForSale, LabTable, FlatPack }
        public Kind kind;

        const int Ink = 0x202736, Night = 0x2C3440, Brass = 0xE8A443, Gold = 0xFFCE57, Cream = 0xFFF0CC, Paper = 0xF4E7C8;
        const int Coral = 0xE15137, Cherry = 0xAB2639, Teal = 0x24898D, Chrome = 0xCBD6DA, Steel = 0x94A3AA, SteelDark = 0x65757E;
        const int Oak = 0xA85833, Walnut = 0x67332B, Pine = 0xC08A4E, Leaf = 0x5E9A4B, Mint = 0xB9DCCB;

        // The rough blocks this model replaces. They stay in the scene, unseen.
        static readonly string[][] Blocks =
        {
            new[] { "Body", "FreezerSeam", "Handle", "Label" },
            new[] { "Top", "Shelf", "Leg", "Motor", "Button", "Label", "Jug", "Tray", "LampPole", "LampArm", "LampShade", "LampBulb", "Tub", "TubLabel", "TubLid" },
            new[] { "BenchCrate", "RackCrate_L", "RackCrate_R", "Bar", "Plate" },
            new[] { "Frame", "Mattress", "Pillow", "Headboard" },
            new[] { "Cabinet", "Basin", "Tap" },
            new[] { "Envelope", "Flap", "Label" },
            new[] { "Shelf", "Tin", "Lid" },
            new[] { "Crate", "Slot" },
            new[] { "RollerDoor", "Slat", "ForSaleSign" },
            new[] { "Table" },
            Array.Empty<string>()
        };
        protected override string[] PlaceholderNames => Array.Empty<string>();

        public static HideoutPiece Dress(GameObject on, Kind kind)
        {
            if (on.TryGetComponent<HideoutPiece>(out var there)) return there;
            var active = on.activeSelf;
            on.SetActive(false);
            var piece = on.AddComponent<HideoutPiece>();
            piece.kind = kind;
            on.SetActive(active);
            return piece;
        }

        protected override void Sculpt()
        {
            foreach (Transform child in transform)
                if (child != model && Array.IndexOf(Blocks[(int)kind], child.name) >= 0)
                    foreach (var block in child.GetComponentsInChildren<MeshRenderer>(true))
                        if (!block.TryGetComponent<NameTag>(out _)) HidePlaceholder(block);
            switch (kind)
            {
                case Kind.Fridge: Fridge(); break;
                case Kind.Blender: Blender(); break;
                case Kind.Gym: Gym(); break;
                case Kind.Bed: Bed(); break;
                case Kind.Sink: Sink(); break;
                case Kind.Envelope: Envelope(); break;
                case Kind.WageTin: WageTin(); break;
                case Kind.CashDrop: CashDrop(); break;
                case Kind.ForSale: ForSale(); break;
                case Kind.LabTable: LabTable(); break;
                case Kind.FlatPack: FlatPack(); break;
            }
            // Not bought yet, or still in its box.
            if (TryGetComponent<Furniture>(out var furniture) && !furniture.Shown) model.gameObject.SetActive(false);
        }

        static void NoShadow(Transform part) => part.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

        Transform Glowing(string label, Color light)
        {
            var part = m.Batch(label, true);
            NoShadow(part);
            part.GetComponent<MeshRenderer>().sharedMaterial.SetColor("_EmissionColor", light);
            return part;
        }

        /// <summary>Writing on the front, for someone who looks at it from +Z.</summary>
        void Front(string text, float x, float y, float z, float height, int colour, float weight = .16f, float shake = 0, float fit = 0) =>
            m.Write(text, new Vector3(x, y, z), Vector3.left, Vector3.up, height, colour, weight, shake, fit);

        /// <summary>Writing around a tin or a tub, with the middle at +Z.</summary>
        void Around(string text, Vector3 at, float radius, float height, int colour, float weight = .17f, float shake = 0)
        {
            for (int i = 0; i < text.Length; i++)
            {
                float a = (i - (text.Length - 1) * .5f) * height * .98f / radius;
                var outward = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a));
                m.Write(text[i].ToString(), at + outward * radius, Vector3.Cross(outward, Vector3.up), Vector3.up, height, colour, weight, shake);
            }
        }

        void Screw(float x, float y, float z, float r, int colour)
        {
            m.Turn(colour, new(x, y, z), new(90, 0, 0), 12, (0, r), (r * .3f, r * .9f), (r * .55f, r * .45f), (r * .6f, .0005f));
            m.Box(new(x, y, z + r * .58f), new(r * 1.2f, r * .22f, r * .12f), Ink, 0, new(0, 0, x * 400 + y * 900));
        }
    }
}
