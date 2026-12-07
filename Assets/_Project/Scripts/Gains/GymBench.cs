using ProteinUnderground.Interaction;
using ProteinUnderground.Law;
using UnityEngine;

namespace ProteinUnderground.Gains
{
    /// <summary>The improvised gym in the garage: a bench made of crates. Interact to do a set of reps.</summary>
    public class GymBench : MonoBehaviour, IInteractable
    {
        public static GymBench Instance { get; private set; }

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public bool CanInteract => PlayerMuscle.Local != null && PlayerMuscle.Local.IsSpawned && PlayerHeat.Local != null && !PlayerHeat.Local.IsBusy;

        public string InteractionText
        {
            get
            {
                var muscle = PlayerMuscle.Local;
                var s = MuscleConfig.Settings;
                if (muscle == null || s == null)
                    return string.Empty;
                if (muscle.IsTraining)
                    return "Stop training";
                var goal = muscle.Stage == MuscleStage.Noodle ? $" · {Mathf.FloorToInt(muscle.Muscle)}/{s.TonedAt:0} to Toned" : " · Toned, keep it up";
                return $"Do a set of reps ({s.SetGameMinutes:0} min){goal}";
            }
        }

        public void Interact() => PlayerMuscle.Local?.RequestTrain();
    }
}
