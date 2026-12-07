using ProteinUnderground.Economy;
using ProteinUnderground.Gains;
using ProteinUnderground.Player;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// Bottom-left muscle box (Noodle or Toned, progress to Toned, what F would eat), the "doing reps" label and
    /// short notices from the host's answers. Display only.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class MuscleHudController : MonoBehaviour
    {
        const string k_Hidden = "hidden";
        const float k_NoticeSeconds = 3.5f;

        VisualElement m_Hud, m_Fill;
        Label m_Stage, m_Value, m_Hint, m_Training, m_Notice;
        float m_NoticeUntil;
        bool m_NoticeImportant;
        float m_NextRefresh;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            m_Hud = root.Q("muscleHud");
            m_Fill = root.Q("muscleFill");
            m_Stage = root.Q<Label>("muscleStage");
            m_Value = root.Q<Label>("muscleValue");
            m_Hint = root.Q<Label>("muscleHint");
            m_Training = root.Q<Label>("trainingLabel");
            m_Notice = root.Q<Label>("muscleNotice");
            PlayerMuscle.Answered += OnAnswered;
        }

        void OnDisable() => PlayerMuscle.Answered -= OnAnswered;

        void Update()
        {
            var muscle = PlayerMuscle.Local;
            var s = MuscleConfig.Settings;
            var state = GameState.Instance;
            var show = muscle != null && muscle.IsSpawned && s != null && state != null && state.IsSpawned && !PanelState.IsOpen;
            SetVisible(m_Hud, show);
            if (!show)
                return;

            if (m_NoticeUntil > 0f && Time.unscaledTime > m_NoticeUntil)
            {
                m_NoticeUntil = 0f;
                SetVisible(m_Notice, false);
            }

            var toned = muscle.Stage == MuscleStage.Toned;
            m_Stage.text = toned ? "TONED" : "NOODLE";
            m_Stage.EnableInClassList("muscle-stage--toned", toned);
            m_Value.text = toned
                ? $"{muscle.Muscle:0}/{s.MaxMuscle:0}  (below {s.NoodleBelow:0}: Noodle)"
                : $"{muscle.Muscle:0}/{s.TonedAt:0} to Toned";
            var fraction = toned ? muscle.Muscle / s.MaxMuscle : muscle.Muscle / Mathf.Max(1f, s.TonedAt);
            m_Fill.style.width = Length.Percent(Mathf.Clamp01(fraction) * 100f);

            if (muscle.IsTraining)
            {
                var minutes = Mathf.Max(0, Mathf.CeilToInt((float)((muscle.TrainingUntil - state.Now) * 1440.0)));
                m_Training.text = $"DOING REPS…  {minutes} min left\n<size=17>Use the bench again to stop</size>";
                SetVisible(m_Training, true);
            }
            else
            {
                SetVisible(m_Training, false);
            }

            if (Time.unscaledTime >= m_NextRefresh)
            {
                m_NextRefresh = Time.unscaledTime + 0.25f;
                m_Hint.text = HintText(state, s);
            }
        }

        static string HintText(GameState state, MuscleSettings s)
        {
            var backpack = InventoryContainer.LocalBackpack;
            if (backpack == null || !backpack.IsSpawned)
                return string.Empty;
            var slots = backpack.Snapshot();
            var index = MuscleRules.PickConsumable(slots, state.Now, state.Catalog != null ? state.Catalog.ContrabandMask() : null);
            var overloaded = backpack.IsOverloaded ? "\nToo much stuff for a Noodle: no new pickups." : string.Empty;
            if (index < 0)
                return "Train at the crate bench in the garage." + overloaded;
            var product = state.Catalog != null ? state.Catalog.Get(slots[index].ProductIndex) : null;
            if (product == null)
                return overloaded.TrimStart('\n');
            var gain = s.GainFor(product);
            var verb = gain != null && !string.IsNullOrEmpty(gain.Verb) ? gain.Verb : $"eat 1 {product.UnitName}";
            return $"F: {verb} (+{MuscleRules.ConsumeGain(product, s):0.#} muscle)" + overloaded;
        }

        void OnAnswered(MuscleAnswer answer, int product)
        {
            var catalog = GameState.Instance != null ? GameState.Instance.Catalog : null;
            var item = catalog != null ? catalog.Get(product) : null;
            var s = MuscleConfig.Settings;
            string text;
            switch (answer)
            {
                case MuscleAnswer.TrainingStarted: text = "Set started. Lift with your legs, not your morals."; break;
                case MuscleAnswer.TrainingStopped: text = "Set stopped early. Gains banked."; break;
                case MuscleAnswer.TrainingDone: text = $"Set done! +{(s != null ? s.GainPerSet : 0f):0} muscle."; break;
                case MuscleAnswer.TooFar: text = "Get closer to the bench."; break;
                case MuscleAnswer.Busy: text = "Finish your set first."; break;
                case MuscleAnswer.Ate: text = item != null ? $"Mmm. One {item.UnitName} down. Contraband never tasted so good." : "Gains."; break;
                case MuscleAnswer.NothingToEat: text = "Nothing fresh in your backpack to eat."; break;
                case MuscleAnswer.BecameToned:
                    text = $"YOU ARE TONED! +{(s != null ? s.ExtraBackpackSlots : 2)} backpack slots and a faster sprint. Officers will notice those shoulders.";
                    break;
                case MuscleAnswer.LostGains: text = "Back to Noodle. Whatever is in your extra slots stays, but nothing new fits until you clear them."; break;
                default: return;
            }
            // A stage change arrives together with "set done": keep the bigger news on screen.
            var important = answer == MuscleAnswer.BecameToned || answer == MuscleAnswer.LostGains;
            if (m_NoticeImportant && !important && m_NoticeUntil > Time.unscaledTime)
                return;
            m_NoticeImportant = important;
            m_Notice.text = text;
            SetVisible(m_Notice, true);
            m_NoticeUntil = Time.unscaledTime + (important ? k_NoticeSeconds * 1.6f : k_NoticeSeconds);
        }

        static void SetVisible(VisualElement element, bool visible)
        {
            if (element != null)
                element.EnableInClassList(k_Hidden, !visible);
        }
    }
}
