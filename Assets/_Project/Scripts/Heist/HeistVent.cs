using System;
using ProteinUnderground.Interaction;
using ProteinUnderground.Law;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Heist
{
    /// <summary>The loose vent between the cell and the Evidence Room. Crates don't fit through it.</summary>
    public sealed class HeistVent : MonoBehaviour, IInteractable
    {
        const int k_Slits = 6;

        internal static void Add(Transform owner, Vector3 at, Func<Transform, FarmMesh> mesh)
        {
            var go = new GameObject("Cell vent") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(owner, false);
            go.transform.localPosition = at + Vector3.forward * 0.1f;
            go.AddComponent<HeistVent>();
            var m = mesh(go.transform);
            foreach (var side in new[] { -1, 1 })
            {
                m.Box(new(0f, 0.05f, side * 0.115f), new(1f, 0.78f, 0.03f), 0x5B6B74, 0.01f, new(0f, 0f, 3f)); // hanging by one screw
                if (side < 0) // the cell's side has light in its slits instead
                    for (var i = 0; i < k_Slits; i++)
                        Slit(m, i, side, 0x26333A);
                m.Oval(new(0.44f, 0.4f, side * 0.14f), new(0.025f, 0.025f, 0.012f), 0xF3AE40, 8);
            }
            m.Batch("Vent grate");
            for (var i = 0; i < k_Slits; i++)
                Slit(m, i, 1, 0x9A6433);
            m.Batch("Vent glow", true).GetComponent<MeshRenderer>().sharedMaterial.SetColor("_EmissionColor", new Color(0.2f, 0.11f, 0.035f));
            m.Finish();
            // The Evidence Room's lamp leaks through, so the way out can be found in a dark cell.
            var glow = new GameObject("Vent light") { hideFlags = HideFlags.DontSave };
            glow.transform.SetParent(go.transform, false);
            glow.transform.localPosition = new Vector3(0f, 0.05f, 0.45f);
            var light = glow.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 2.2f;
            light.intensity = 0.16f;
            light.color = new Color(1f, 0.74f, 0.42f);
            light.shadows = LightShadows.None;
            // Sticks out between the bars, so a prisoner can reach it.
            var reach = go.AddComponent<BoxCollider>();
            reach.isTrigger = true;
            reach.center = new Vector3(0f, 0.1f, 0.1f);
            reach.size = new Vector3(1.2f, 1f, 0.7f);
        }

        static void Slit(FarmMesh m, int i, int side, int colour) =>
            m.Box(new(0f, -0.22f + i * 0.108f, side * 0.135f), new(0.86f, 0.05f, 0.02f), colour, 0.004f, new(0f, 0f, 3f));

        static bool Prisoner => PlayerHeat.Local != null && PlayerHeat.Local.IsJailed;

        public bool CanInteract => HeistDirector.Instance != null && HeistDirector.Instance.CanEnter && (Prisoner || AnyoneInside());

        static bool AnyoneInside()
        {
            foreach (var player in PlayerHeat.All)
                if (player != null && player.IsJailed)
                    return true;
            return false;
        }

        public string InteractionText => Prisoner ? "Crawl out through the loose vent\nIt comes out in the Evidence Room" : "Pull your friend out through the vent";

        public void Interact() => HeistDirector.Instance.RequestVent();
    }
}
