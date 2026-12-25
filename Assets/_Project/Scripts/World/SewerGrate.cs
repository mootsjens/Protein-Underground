using System;
using ProteinUnderground.Interaction;
using ProteinUnderground.UI;
using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>One end of a ladder: the grate in the street, or the foot of the ladder below. The host decides (<see cref="SewerDirector"/>).</summary>
    public sealed class SewerGrate : MonoBehaviour, IInteractable
    {
        int index;
        bool below;
        GameObject closed, open;
        MapPin pin;

        internal static SewerGrate Add(Transform owner, int index, bool below, Vector3 at, Vector3 size, Vector3 centre)
        {
            var go = new GameObject(below ? "Sewer ladder" : "Sewer grate") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(owner, false);
            go.transform.localPosition = at;
            var grate = go.AddComponent<SewerGrate>();
            grate.index = index;
            grate.below = below;
            var reach = go.AddComponent<BoxCollider>();
            reach.isTrigger = true;
            reach.center = centre;
            reach.size = size;
            return grate;
        }

        internal void Lids(GameObject shut, GameObject aside)
        {
            closed = shut;
            open = aside;
            Show(false);
        }

        void Show(bool isOpen)
        {
            if (closed && closed.activeSelf == isOpen) closed.SetActive(!isOpen);
            if (open && open.activeSelf != isOpen) open.SetActive(isOpen);
        }

        public bool CanInteract => SewerDirector.Known;

        public string InteractionText => SewerDirector.IsOpen(index)
            ? below ? $"Climb up\nYou come up {Sewers.Grates[index].Where}" : $"Climb down into the sewers\n{SewerRules.Describe(SewerDirector.Water)}"
            : below ? $"Push the grate open\nIt's {Sewers.Grates[index].Where}" : "Try the sewer grate";

        public void Interact()
        {
            if (SewerDirector.Instance != null)
                SewerDirector.Instance.RequestGrate(index, below);
        }

        void Update()
        {
            if (below) return;
            bool isOpen = SewerDirector.IsOpen(index);
            Show(isOpen);
            if (isOpen && !pin)
            {
                pin = gameObject.AddComponent<MapPin>();
                pin.SetLabel("SEWER GRATE", new Color(.62f, .8f, .5f));
            }
            else if (!isOpen && pin)
                Destroy(pin);
        }
    }

    /// <summary>Something to use in the pump room.</summary>
    public sealed class SewerFind : MonoBehaviour, IInteractable
    {
        Func<bool> can;
        Func<string> text;
        Action use;

        internal static void Add(Transform owner, string name, Vector3 at, Vector3 size, Func<bool> can, Func<string> text, Action use)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(owner, false);
            go.transform.localPosition = at;
            var reach = go.AddComponent<BoxCollider>();
            reach.isTrigger = true;
            reach.size = size;
            var find = go.AddComponent<SewerFind>();
            find.can = can;
            find.text = text;
            find.use = use;
        }

        public bool CanInteract => can != null && can();
        public string InteractionText => text != null ? text() : string.Empty;
        public void Interact() => use?.Invoke();
    }
}
