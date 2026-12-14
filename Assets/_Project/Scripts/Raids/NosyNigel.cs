using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Raids
{
    /// <summary>
    /// Nosy Nigel from number 9 (0.1.30): he sits by the lock-up and writes down what he sees and hears. His notebook shows how close
    /// the next raid is, and a little cash makes pages disappear. The host decides (<see cref="RaidDirector"/>).
    /// </summary>
    public class NosyNigel : MonoBehaviour, IInteractable
    {
        public static NosyNigel Instance { get; private set; }

        void OnEnable() => Instance = this;

        void OnDisable()
        {
            if (Instance == this)
                Instance = null;
        }

        static RaidDirector Director => RaidDirector.Instance;

        public bool CanInteract => Director != null && Director.IsSpawned;

        public string InteractionText
        {
            get
            {
                if (RaidDirector.IsActive)
                    return "Talk to Nosy Nigel\n\"Too late for that, dear. They're coming. I've put the kettle on.\"";
                var share = Director.CaseShare;
                if (share < 0.03f)
                    return "Talk to Nosy Nigel\nHis notebook is empty. For now.";
                var notes = share < 0.5f ? "He's filled a page about you."
                    : share < 0.85f ? "He's on his third page, and underlining things."
                    : "He's looking up the Ministry's phone number!";
                return $"Slip Nosy Nigel ${Director.HushPrice} to forget things\n{notes}";
            }
        }

        public void Interact() => Director.RequestHush();
    }
}
