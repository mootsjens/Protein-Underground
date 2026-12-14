using ProteinUnderground.Economy;
using ProteinUnderground.Gains;
using ProteinUnderground.Player;
using UnityEngine;
using UnityEngine.InputSystem;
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
        VisualElement m_RepPanel, m_Zone, m_Cursor;
        Label m_Score, m_Cue;
        VisualElement m_Picker, m_PreviewZone;
        Label m_Reward, m_Timing;
        VisualElement m_FatiguePanel, m_FatigueFill;
        Label m_FatigueText, m_Rest;
        YardGym m_Station;
        readonly Button[] m_Options = new Button[YardGym.LoadCount];
        int m_Load = YardGym.Standard;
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
            m_RepPanel = root.Q("repPanel");
            m_Zone = root.Q("repZone");
            m_Cursor = root.Q("repCursor");
            m_Score = root.Q<Label>("repScore");
            m_Cue = root.Q<Label>("repCue");
            m_Notice = root.Q<Label>("muscleNotice");
            PlayerMuscle.Answered += OnAnswered;
            m_Picker = root.Q("weightPicker");
            m_PreviewZone = root.Q("weightZone");
            m_Reward = root.Q<Label>("weightReward");
            m_Timing = root.Q<Label>("weightTiming");
            m_Rest = root.Q<Label>("weightRest");
            m_FatiguePanel = root.Q("fatiguePanel");
            m_FatigueFill = root.Q("fatigueFill");
            m_FatigueText = root.Q<Label>("fatigueText");
            var options = root.Q("weightOptions");
            options.Clear();
            for (int i = 0; i < m_Options.Length; i++)
            {
                int load = i;
                var option = new Button(() => SelectLoad(load)) { focusable = false };
                option.AddToClassList("weight-option");
                options.Add(option);
                m_Options[i] = option;
            }
            root.Q<Button>("weightStart").clicked += StartSet;
            root.Q<Button>("weightCancel").clicked += ClosePicker;
            YardGym.ChoosingWeight += OpenPicker;
        }

        void OnDisable()
        {
            PlayerMuscle.Answered -= OnAnswered;
            YardGym.ChoosingWeight -= OpenPicker;
            if (m_Picker == null) return;
            m_Picker.Q<Button>("weightStart").clicked -= StartSet;
            m_Picker.Q<Button>("weightCancel").clicked -= ClosePicker;
            ClosePicker();
        }

        void OpenPicker(YardGym gym)
        {
            if (!PanelState.TryOpen(this)) return;
            m_Station = gym;
            m_Picker.Q<Label>("weightTitle").text = gym.Title;
            RefreshLoads();
            SetVisible(m_Picker, true);
        }

        float m_PickerMuscle;
        void RefreshLoads()
        {
            var settings = MuscleConfig.Settings;
            m_PickerMuscle = PlayerMuscle.Local.Muscle;
            float strength = MuscleRules.Physique(m_PickerMuscle, settings);
            string unit = m_Station.Kind == Exercise.BenchPress ? "Total including bar" : "Per dumbbell";
            m_Picker.Q<Label>("weightHint").text = $"{unit}   ·   Strength {Mathf.FloorToInt(m_PickerMuscle)}/{settings.MaxMuscle:0}";
            for (int i = 0; i < m_Options.Length; i++)
            {
                bool unlocked = YardGym.CanLift(i, strength);
                float gain = YardGym.GainPerRep(settings.GainPerSet, i);
                string hint = unlocked ? $"+{gain * YardGym.Reps:0.#} max"
                    : $"Needs {YardGym.RequiredStrength(i) * settings.MaxMuscle:0.#} STR";
                m_Options[i].text = $"{YardGym.Weight(m_Station.Kind, i)}\n<size=15>{hint}</size>";
                m_Options[i].SetEnabled(unlocked);
            }
            while (m_Load > 0 && !m_Options[m_Load].enabledSelf) m_Load--;
            SelectLoad(m_Load);
        }

        void SelectLoad(int load)
        {
            if (!m_Station || !m_Options[load].enabledSelf) return;
            m_Load = load;
            if (!m_Station.Occupied) m_Station.ShowLoad(load);
            for (int i = 0; i < m_Options.Length; i++)
                m_Options[i].EnableInClassList("weight-picked", i == load);
            float gain = YardGym.GainPerRep(MuscleConfig.Settings.GainPerSet, load);
            m_Reward.text = $"+{gain:0.##} muscle per clean rep   ·   {YardGym.Reps} reps";
            PreviewFatigue();
        }

        static string RestText(float fatigue) =>
            $"Fatigue {Mathf.CeilToInt(100 * fatigue)}%   ·   Full recovery in {Mathf.CeilToInt(YardGym.RecoverySeconds * fatigue)}s";

        void PreviewFatigue()
        {
            float fatigue = PlayerMuscle.Local.Fatigue;
            float fresh = YardGym.HalfWindow(m_Load, MuscleRules.Physique(m_PickerMuscle, MuscleConfig.Settings));
            float half = YardGym.TiredWindow(fresh, fatigue);
            float lastFatigue = YardGym.FatigueAfter(fatigue, m_Load, YardGym.Reps - 1);
            float last = YardGym.TiredWindow(fresh, lastFatigue);
            ShowZone(m_PreviewZone, YardGym.Target(m_Station.Kind), half);
            m_Timing.text = $"First to last rep   ·   Zone {200 * half:0.#}% to {200 * last:0.#}%   ·   Speed {YardGym.MarkerSpeed(fatigue):0.00}x to {YardGym.MarkerSpeed(lastFatigue):0.00}x";
            m_Rest.text = fatigue > 0 ? RestText(fatigue) : "Fully rested";
        }

        void ClosePicker()
        {
            if (m_Station && !m_Station.Occupied) m_Station.ShowLoad(YardGym.Standard);
            m_Station = null;
            SetVisible(m_Picker, false);
            PanelState.Close(this);
        }

        void StartSet()
        {
            var station = m_Station;
            ClosePicker();
            if (station && station.CanInteract && !PlayerMuscle.Local.IsTraining)
                PlayerMuscle.Local.RequestTrain(station.Kind, m_Load);
        }

        // Consume confirmation after movement and interaction have read the blocked input.
        void LateUpdate()
        {
            if (!PanelState.IsOpenBy(this)) return;
            var key = Keyboard.current;
            var pad = Gamepad.current;
            if (!m_Station || !m_Station.isActiveAndEnabled || !m_Station.CanInteract ||
                PlayerMuscle.Local.IsTraining || key?.escapeKey.wasPressedThisFrame == true ||
                pad?.buttonEast.wasPressedThisFrame == true)
                ClosePicker();
            if (!m_Station) return;
            if (m_PickerMuscle != PlayerMuscle.Local.Muscle) RefreshLoads();
            else PreviewFatigue();
            if (key?.leftArrowKey.wasPressedThisFrame == true || pad?.dpad.left.wasPressedThisFrame == true)
                SelectLoad(Mathf.Max(0, m_Load - 1));
            else if (key?.rightArrowKey.wasPressedThisFrame == true || pad?.dpad.right.wasPressedThisFrame == true)
                SelectLoad(Mathf.Min(m_Options.Length - 1, m_Load + 1));
            else if (key?.enterKey.wasPressedThisFrame == true || pad?.buttonSouth.wasPressedThisFrame == true)
                StartSet();
        }

        static void ShowZone(VisualElement zone, float target, float half)
        {
            zone.style.left = Length.Percent(100 * (target - half));
            zone.style.width = Length.Percent(200 * half);
        }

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

            SetVisible(m_RepPanel, muscle.InYardSet);
            float fatigue = muscle.Fatigue;
            SetVisible(m_FatiguePanel, muscle.InYardSet || fatigue > 0);
            if (muscle.InYardSet || fatigue > 0)
            {
                m_FatigueText.text = muscle.InYardSet ? $"Fatigue {fatigue:0%}   ·   Speed {YardGym.MarkerSpeed(fatigue):0.00}x" : RestText(fatigue);
                m_FatigueFill.style.width = Length.Percent(100 * fatigue);
            }
            SetVisible(m_Training, muscle.CurrentExercise == Exercise.Garage);
            if (muscle.InYardSet)
                UpdateRep(muscle);
            else if (muscle.IsTraining)
            {
                var minutes = Mathf.Max(0, Mathf.CeilToInt((float)((muscle.TrainingUntil - state.Now) * 1440.0)));
                m_Training.text = $"DOING REPS…  {minutes} min left\n<size=17>Use the bench again to stop</size>";
            }

            if (Time.unscaledTime >= m_NextRefresh)
            {
                m_NextRefresh = Time.unscaledTime + 0.25f;
                m_Hint.text = HintText(state, s);
            }
        }

        void UpdateRep(PlayerMuscle muscle)
        {
            var exercise = muscle.CurrentExercise;
            float clock = muscle.RepClock;
            int rep = Mathf.Min(YardGym.Reps - 1, Mathf.FloorToInt(clock));
            float target = muscle.TargetFor(rep);
            float phase = clock - rep;
            var gym = YardGym.Find(exercise);
            int load = muscle.LoadIndex;
            m_Score.text = $"{(gym ? gym.Title : "Workout")} · {YardGym.Weight(exercise, load)} · Rep {rep + 1}/{YardGym.Reps} · {muscle.Hits} clean";
            float half = muscle.WindowFor(rep);
            ShowZone(m_Zone, target, muscle.ZoneFor(rep));
            m_Cursor.style.left = Length.Percent(100 * YardGym.MarkerPhase(phase, target, muscle.RepFatigue(rep)));

            if (Mathf.FloorToInt(muscle.LastPress) == rep)
                m_Cue.text = muscle.CleanRep(rep) ? "<color=#82ED98>Clean rep!</color>"
                    : muscle.LastPress - rep < target ? "<color=#FF9977>Too early</color>" : "<color=#FF9977>Too late</color>";
            else if (phase > target + half)
                m_Cue.text = "<color=#FF9977>Missed</color>";
            else if (YardGym.OnTarget(clock, target, half))
                m_Cue.text = "<color=#82ED98>NOW!   [Space] / [A]</color>";
            else
                m_Cue.text = "Tap [Space] / [A] once in the green";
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
                return "Train at the crate gym at home." + overloaded;
            var product = state.Catalog != null ? state.Catalog.Get(slots[index].ProductIndex) : null;
            if (product == null)
                return overloaded.TrimStart('\n');
            var gain = s.GainFor(product);
            var verb = gain != null && !string.IsNullOrEmpty(gain.Verb) ? gain.Verb : $"eat 1 {product.UnitName}";
            return $"F: {verb} (+{MuscleRules.ConsumeGain(product, s):0.#} muscle)" + overloaded;
        }

        void OnAnswered(MuscleAnswer answer, int product, float gain)
        {
            var catalog = GameState.Instance != null ? GameState.Instance.Catalog : null;
            var item = answer == MuscleAnswer.Ate && catalog != null ? catalog.Get(product) : null;
            var s = MuscleConfig.Settings;
            string text;
            switch (answer)
            {
                case MuscleAnswer.TrainingStarted: text = "Set started. Lift with your legs, not your morals."; break;
                case MuscleAnswer.TrainingStopped: text = "Set stopped early. Gains banked."; break;
                case MuscleAnswer.YardFinished:
                    text = $"Set over · {product}/{YardGym.Reps} clean reps · +{gain:0.##} muscle";
                    break;
                case MuscleAnswer.TrainingDone: text = $"Set done! +{(s != null ? s.GainPerSet : 0f):0} muscle."; break;
                case MuscleAnswer.TooFar: text = "Get closer to the equipment."; break;
                case MuscleAnswer.StationOccupied: text = "Someone’s using this station."; break;
                case MuscleAnswer.TooHeavy: text = "Build more strength before lifting that weight."; break;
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
