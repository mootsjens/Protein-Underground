using ProteinUnderground.Economy;
using ProteinUnderground.Gains;
using ProteinUnderground.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// Bottom-left muscle box (the stage, today's training and protein, what the night will bring, what F would eat), the "doing reps" label and
    /// short notices from the host's answers. Display only.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class MuscleHudController : MonoBehaviour
    {
        const string k_Hidden = "hidden";
        const float k_NoticeSeconds = 3.5f;

        /// <summary>How far the muscle box reaches up from the bottom of the screen (its lines come and go); 0 until it has been drawn.</summary>
        public static float BoxTop { get; private set; }

        VisualElement m_Hud, m_Box, m_Fill;
        VisualElement m_RepPanel, m_Zone, m_Cursor;
        Label m_Score, m_Cue;
        VisualElement m_Picker, m_PreviewZone;
        Label m_Reward, m_Timing;
        VisualElement m_FatiguePanel, m_FatigueFill;
        Label m_FatigueText, m_Rest;
        YardGym m_Station;
        readonly Button[] m_Options = new Button[YardGym.LoadCount];
        int m_Load = YardGym.Standard;
        VisualElement m_TrainedFill, m_ProteinFill;
        Label m_Tonight;
        Label m_Stage, m_Value, m_Hint, m_Training, m_Notice;
        float m_NoticeUntil;
        bool m_NoticeImportant;
        float m_NextRefresh;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            m_Hud = root.Q("muscleHud");
            m_Box = m_Hud.Q(className: "muscle-box");
            BoxTop = 0f;
            m_Fill = root.Q("muscleFill");
            m_Stage = root.Q<Label>("muscleStage");
            m_Value = root.Q<Label>("muscleValue");
            m_Hint = root.Q<Label>("muscleHint");
            m_TrainedFill = root.Q("trainedFill");
            m_ProteinFill = root.Q("proteinFill");
            m_Tonight = root.Q<Label>("muscleTonight");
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
            m_Reward.text = $"{YardGym.Reps} reps";
            PreviewFatigue();
        }

        static string RestText(float fatigue) =>
            $"Fatigue {Mathf.CeilToInt(100 * fatigue)}%";

        void PreviewFatigue()
        {
            float fatigue = PlayerMuscle.Local.Fatigue;
            float fresh = YardGym.HalfWindow(m_Load, MuscleRules.Physique(m_PickerMuscle, MuscleConfig.Settings));
            float half = YardGym.TiredWindow(fresh, fatigue);
            ShowZone(m_PreviewZone, YardGym.Target(m_Station.Kind), half);
            m_Timing.style.display = DisplayStyle.None;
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
            {
                // The night's news arrives behind the day summary: keep it for when that closes.
                if (m_NoticeImportant && m_NoticeUntil > 0f)
                    m_NoticeUntil = Time.unscaledTime + k_NoticeSeconds * 1.6f;
                return;
            }

            if (m_NoticeUntil > 0f && Time.unscaledTime > m_NoticeUntil)
            {
                m_NoticeUntil = 0f;
                SetVisible(m_Notice, false);
            }

            if (m_Box.layout.height > 0f && m_Hud.layout.height > 0f)
                BoxTop = m_Hud.layout.height - m_Box.layout.yMin;

            var toned = muscle.Stage >= MuscleStage.Toned;
            var juiced = MuscleRules.IsJuiced(muscle.Muscle, s);
            m_Stage.text = juiced ? "JUICED" : MuscleRules.StageName(muscle.Stage);
            m_Stage.EnableInClassList("muscle-stage--toned", toned);
            m_Stage.EnableInClassList("muscle-stage--juiced", juiced);
            m_Value.text = juiced
                ? $"{muscle.Muscle:0}/{s.MaxMuscle:0}  (+{muscle.Muscle - s.MaxMuscle:0} juice, wearing off)"
                : muscle.Stage < MuscleStage.Unit
                ? $"{Mathf.FloorToInt(muscle.Muscle)}/{s.MaxMuscle:0}  ({MuscleRules.StageName(muscle.Stage + 1)} at {MuscleRules.StartOf(muscle.Stage + 1, s):0})"
                : $"{Mathf.FloorToInt(muscle.Muscle)}/{s.MaxMuscle:0}";
            m_Fill.style.width = Length.Percent(MuscleRules.Physique(muscle.Muscle, s) * 100f);
            var limit = Mathf.Max(0.01f, MuscleRules.NightLimit(muscle.Muscle, s));
            m_TrainedFill.style.width = Length.Percent(Mathf.Clamp01(muscle.Trained / limit) * 100f);
            m_ProteinFill.style.width = Length.Percent(Mathf.Clamp01(muscle.Protein / limit) * 100f);

            SetVisible(m_RepPanel, muscle.InYardSet);
            float fatigue = muscle.Fatigue;
            SetVisible(m_FatiguePanel, muscle.InYardSet || fatigue > 0);
            if (muscle.InYardSet || fatigue > 0)
            {
                m_FatigueText.text = RestText(fatigue);
                m_FatigueFill.style.width = Length.Percent(100 * fatigue);
            }
            SetVisible(m_Training, muscle.CurrentExercise == Exercise.Garage);
            if (muscle.InYardSet)
                UpdateRep(muscle);
            else if (muscle.IsTraining)
            {
                var minutes = Mathf.Max(0, Mathf.CeilToInt((float)((muscle.TrainingUntil - state.Now) * 1440.0)));
                m_Training.text = $"DOING REPS…  {minutes} min left";
            }

            if (Time.unscaledTime >= m_NextRefresh)
            {
                m_NextRefresh = Time.unscaledTime + 0.25f;
                m_Hint.text = HintText(state, s);
                m_Tonight.text = TonightText(muscle, s);
            }
        }

        void UpdateRep(PlayerMuscle muscle)
        {
            var exercise = muscle.CurrentExercise;
            float clock = muscle.RepClock;
            int rep = Mathf.Min(YardGym.Reps - 1, Mathf.FloorToInt(clock));
            float target = muscle.TargetFor(rep);
            float phase = clock - rep;
            var gym = YardGym.Find(exercise, muscle.transform.position);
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
                m_Cue.text = $"<color=#82ED98>NOW!   [{KeyBinds.Label(GameKey.Jump)}] / [A]</color>";
            else
                m_Cue.text = string.Empty;
        }

        static string TonightText(PlayerMuscle muscle, MuscleSettings s)
        {
            var todo = MuscleRules.Verdict(muscle.Muscle, muscle.Trained, muscle.Protein, s) switch
            {
                NightVerdict.Perfect => "Now sleep.",
                NightVerdict.TrainMore => "Train more.",
                NightVerdict.EatMore => "Eat more protein.",
                _ => "Train, eat, sleep."
            };
            return $"Tonight: +{MuscleRules.NightGrowth(muscle.Muscle, muscle.Trained, muscle.Protein, s):0.#}  ·  {todo}";
        }

        static string HintText(GameState state, MuscleSettings s)
        {
            var backpack = InventoryContainer.LocalBackpack;
            if (backpack == null || !backpack.IsSpawned)
                return string.Empty;
            var slots = backpack.Snapshot();
            var muscle = PlayerMuscle.Local;
            var atMax = muscle != null && muscle.WantsDose;
            var index = MuscleRules.PickConsumable(slots, state.Now, state.Catalog != null ? state.Catalog.ContrabandMask() : null,
                state.Catalog != null ? state.Catalog.BreaksCapMask() : null, atMax);
            var overloaded = backpack.IsOverloaded ? "\nBackpack overloaded." : string.Empty;
            if (index < 0)
                return overloaded.TrimStart('\n');
            var product = state.Catalog != null ? state.Catalog.Get(slots[index].ProductIndex) : null;
            if (product == null)
                return overloaded.TrimStart('\n');
            var gain = s.GainFor(product);
            var verb = gain != null && !string.IsNullOrEmpty(gain.Verb) ? gain.Verb : $"eat 1 {product.UnitName}";
            if (product.BreaksMuscleCap)
                return $"{KeyBinds.Label(GameKey.Eat)}: {verb} (+{MuscleRules.DoseGain(product, s):0.#} now)" + overloaded;
            if (muscle != null && MuscleRules.IsComplete(muscle.Protein, muscle.Muscle, s))
                return "Full: no more protein needed today." + overloaded;
            return $"{KeyBinds.Label(GameKey.Eat)}: {verb} (+{MuscleRules.Protein(product, s):0.#} protein)" + overloaded;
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
                    text = $"Set over · {product}/{YardGym.Reps} clean reps · {(product > 0 ? Trained(gain) : "no training. Wait for the green")}";
                    break;
                case MuscleAnswer.TrainingDone: text = $"Set done · {Trained(gain)}"; break;
                case MuscleAnswer.TooFar: text = "Get closer to the equipment."; break;
                case MuscleAnswer.StationOccupied: text = "Someone’s using this station."; break;
                case MuscleAnswer.TooHeavy: text = "Build more strength before lifting that weight."; break;
                case MuscleAnswer.Busy: text = "Finish your set first."; break;
                case MuscleAnswer.Ate: text = item != null ? $"Mmm. One {item.UnitName} down. Contraband never tasted so good." : "Gains."; break;
                case MuscleAnswer.BecameJuiced:
                    text = "JUICED! Past the max. Your veins have veins. It wears off fast, and officers will notice.";
                    break;
                case MuscleAnswer.NothingToEat: text = "Nothing fresh in your backpack to eat."; break;
                case MuscleAnswer.StageUp:
                    text = $"{MuscleRules.StageName((MuscleStage)product)}! {(s != null ? MuscleRules.Perk((MuscleStage)product, s) : string.Empty)}";
                    break;
                case MuscleAnswer.StageDown: text = $"Shrinking. Back to {MuscleRules.StageName((MuscleStage)product)}."; break;
                case MuscleAnswer.Full: text = "You're full. Any more is a waste of good contraband. Sleep on it."; break;
                case MuscleAnswer.Grew: text = NightText((NightVerdict)product, gain); break;
                default: return;
            }
            // A stage change arrives together with the night's growth: keep the bigger news on screen.
            var stage = answer is MuscleAnswer.StageUp or MuscleAnswer.StageDown;
            var important = stage || answer == MuscleAnswer.Grew;
            if (m_NoticeImportant && !stage && m_NoticeUntil > Time.unscaledTime)
                return;
            m_NoticeImportant = important;
            m_Notice.text = text;
            SetVisible(m_Notice, true);
            m_NoticeUntil = Time.unscaledTime + (important ? k_NoticeSeconds * 1.6f : k_NoticeSeconds);
        }

        static string Trained(float gain) => gain > 0.005f ? $"+{gain:0.##} training" : "you've trained enough today";

        static string NightText(NightVerdict verdict, float gain) => gain < 0.05f
            ? verdict == NightVerdict.TrainMore ? "No growth. You ate, but you never trained." : "No growth. You trained, but muscles need protein."
            : $"You grew overnight: +{gain:0.#} muscle. " + verdict switch
            {
                NightVerdict.TrainMore => "Train more to use all that protein.",
                NightVerdict.EatMore => "Eat more protein to get everything out of your training.",
                _ => "The perfect day."
            };

        static void SetVisible(VisualElement element, bool visible)
        {
            if (element != null)
                element.EnableInClassList(k_Hidden, !visible);
        }
    }
}
