using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Progress
{
    /// <summary>The lab table in the crew's place: E cooks a batch from whey and syringes in your bag.</summary>
    public class LabStation : MonoBehaviour, IInteractable
    {
        public ProgressSettings Settings;

        void OnEnable() => ProgressDirector.Cooked += OnCooked;
        void OnDisable() => ProgressDirector.Cooked -= OnCooked;

        void OnCooked(CookResult result, int doses) =>
            UI.PhoneController.Toast("The lab", ProgressDirector.CookText(result, doses, Settings), result != CookResult.Ok);

        static bool Placed => Base.FurnitureDirector.Instance != null && Base.FurnitureDirector.Instance.IsPlaced(ProgressDirector.LabFurnitureId);

        public bool CanInteract => ProgressDirector.Instance != null && ProgressDirector.Instance.IsSpawned && ProgressDirector.Instance.OwnsLab && Placed
                                   && !Base.FurnitureMover.Active;

        public string InteractionText => Settings != null
            ? $"Cook a batch ({Settings.WheyPerBatch} whey + {Settings.SyringesPerBatch} syringes = {Settings.DosesPerBatch} doses)"
            : "Cook a batch";

        public void Interact()
        {
            var tooAngry = Gains.PlayerMuscle.LocalDelicateBlock();
            if (tooAngry != null)
            {
                UI.PhoneController.Toast("Too angry", tooAngry, true);
                return;
            }
            ProgressDirector.Instance?.RequestCook();
        }
    }
}
