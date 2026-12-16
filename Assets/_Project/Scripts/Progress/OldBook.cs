using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Progress
{
    /// <summary>"Mighty Men of the Old Days" in the little free library by the Maple Heights fountain. It's only there once the
    /// crew has done THE LOCK-UP and THE GARAGE; reading it starts the steroids story.</summary>
    public class OldBook : MonoBehaviour, IInteractable
    {
        public GameObject Book;
        public ProgressSettings Settings;

        static bool Shown
        {
            get
            {
                var director = ProgressDirector.Instance;
                return director != null && director.IsSpawned && (director.SteroidStep > SteroidStep.None || ProgressDirector.BookAvailable);
            }
        }

        public bool CanInteract => Shown;

        public string InteractionText => ProgressDirector.Instance != null && ProgressDirector.Instance.SteroidStep > SteroidStep.None
            ? "Read the old book again"
            : "Take the old book";

        public void Interact()
        {
            var director = ProgressDirector.Instance;
            if (director == null || Settings == null)
                return;
            var now = GameState.Instance != null ? GameState.Instance.Now : 0.0;
            UI.PhoneController.PushLocalText("Old book", Settings.BookText, now);
            UI.PhoneController.Toast("Mighty Men of the Old Days", "A water-damaged book about strongmen and \"the juice\". It's on your phone. Big Ron would know about this.", false);
            director.RequestReadBook();
        }

        void Update()
        {
            if (Book != null && Book.activeSelf != Shown)
                Book.SetActive(Shown);
        }
    }
}
