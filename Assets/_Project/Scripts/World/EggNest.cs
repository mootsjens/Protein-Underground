using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>A nest with free eggs in it. Part of a generated model; the host decides when it's full (<see cref="NestDirector"/>).</summary>
    public sealed class EggNest : MonoBehaviour, IInteractable
    {
        // Saved and sent by number: only add to the end.
        public const int Henhouse = 0, DuckNest = 1;

        static readonly List<EggNest> s_All = new();
        int index;
        GameObject eggs;
        BoxCollider reach;

        internal static EggNest Add(Transform owner, int index, Vector3 at, Vector3 size, GameObject eggs)
        {
            var go = new GameObject("Egg nest") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(owner, false);
            go.transform.localPosition = at;
            var nest = go.AddComponent<EggNest>();
            nest.index = index;
            nest.eggs = eggs;
            nest.reach = go.AddComponent<BoxCollider>();
            nest.reach.isTrigger = true;
            nest.reach.size = size;
            return nest;
        }

        public static EggNest Find(int index)
        {
            foreach (var nest in s_All)
                if (nest && nest.index == index) return nest;
            return null;
        }

        void OnEnable() => s_All.Add(this);
        void OnDisable() => s_All.Remove(this);

        public bool CanInteract => NestDirector.Instance != null && NestDirector.Instance.HasEggs(index);

        public string InteractionText => index == DuckNest ? "Steal the ducks' eggs (a dozen)\nAnyone who sees you will reach for their phone" : "Collect the eggs (a dozen)";

        public void Interact() => NestDirector.Instance.RequestTake(index);

        void Update()
        {
            // The menu has no director yet: leave the eggs in.
            bool full = NestDirector.Instance == null || !NestDirector.Instance.IsSpawned || CanInteract;
            if (eggs && eggs.activeSelf != full) eggs.SetActive(full);
            if (reach.enabled != full) reach.enabled = full;
        }
    }
}
