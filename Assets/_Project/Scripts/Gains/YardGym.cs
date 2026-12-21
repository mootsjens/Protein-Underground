using ProteinUnderground.Interaction;
using ProteinUnderground.Law;
using UnityEngine;

namespace ProteinUnderground.Gains
{
    public enum Exercise : byte { Rest, Garage, BenchPress, DumbbellCurl }

    // One fixed station per yard exercise. The host owns occupancy through PlayerMuscle.
    public sealed class YardGym : MonoBehaviour, IInteractable
    {
        public const int Reps = 10;
        public const int LoadCount = 4;
        public const int Standard = 1;
        public const float RecoverySeconds = 30f;
        public static float FatigueAfter(float initial, int load, int reps) =>
            Mathf.Clamp01(initial + Mathf.Clamp(reps, 0, Reps) * (.04f + .01f * load));
        public static float RecoveredFatigue(float initial, float seconds) =>
            Mathf.Max(0, initial - Mathf.Max(0, seconds) / RecoverySeconds);
        public static float TiredWindow(float freshWindow, float fatigue) =>
            freshWindow * Mathf.Lerp(1f, .45f, fatigue);
        public static float MarkerSpeed(float fatigue) => Mathf.Lerp(1f, 1.8f, fatigue);

        // Keep the marker centred at the lift's turnaround. Spend less time in the
        // middle of the track and use the approach and follow-through for the balance.
        public static float MarkerPhase(float phase, float target, float fatigue)
        {
            const float fastRange = .15f; // wider than every possible half-window
            float offset = phase - target;
            float edge = offset < 0 ? target : 1 - target;
            float distance = Mathf.Abs(offset);
            float extra = (MarkerSpeed(fatigue) - 1) * Mathf.Min(distance, fastRange);
            extra *= 1 - Mathf.InverseLerp(fastRange, edge, distance);
            return phase + Mathf.Sign(offset) * extra;
        }

        // The cursor moves at constant speed throughout the green zone.
        public static float TimingWindow(float freshWindow, float fatigue) =>
            TiredWindow(freshWindow, fatigue) / MarkerSpeed(fatigue);
        public static bool ValidLoad(int load) => load >= 0 && load < LoadCount;
        // Thresholds are fractions of the configured muscle cap.
        public static float RequiredStrength(int load) => load switch
        {
            0 => 0, Standard => .15f, 2 => .40f, 3 => .65f,
            _ => throw new System.ArgumentOutOfRangeException(nameof(load))
        };
        public static bool CanLift(int load, float strength) =>
            ValidLoad(load) && strength >= RequiredStrength(load);

        public static float HalfWindow(int load, float strength)
        {
            float mastery = Mathf.InverseLerp(RequiredStrength(load), 1f, strength);
            return load switch
            {
                0 => Mathf.Lerp(.065f, .085f, mastery),
                Standard => Mathf.Lerp(.042f, .064f, mastery),
                2 => Mathf.Lerp(.027f, .046f, mastery),
                _ => Mathf.Lerp(.014f, .028f, mastery)
            };
        }
        public static float GainPerRep(float baseGain, int load) =>
            ValidLoad(load) ? baseGain * (.75f + .25f * load) / Reps : 0;
        internal static string Weight(Exercise kind, int load) => kind == Exercise.BenchPress
            ? $"{20 * (load + 1)} kg" : $"{5 * (load + 1)} kg each";
        // Centre the timing zone on the brief hold at the turnaround of the lift.
        public static float Target(Exercise exercise) => exercise == Exercise.BenchPress ? .57f : .43f;
        // Derive the cadence from the shared set clock without consuming Unity's random stream.
        public static float RepTarget(Exercise kind, int rep, double setEnd)
        {
            uint seed = unchecked((uint)System.BitConverter.DoubleToInt64Bits(setEnd));
            uint hash = unchecked((seed + (uint)rep * 0x9e3779b9u) * 0x85ebca6bu);
            hash ^= hash >> 16;
            return Target(kind) + Mathf.Lerp(-.105f, .105f, (hash & 65535) / 65535f);
        }

        public static bool OnTarget(float repTime, float target, float halfWindow) =>
            Mathf.Abs(Mathf.Repeat(repTime, 1f) - target) <= halfWindow + .000001f;

        // Allow a quarter second of network delay at normal speed. Never accept a future rep.
        public static bool CanAttempt(float clock, float press, float lastPress) =>
            press >= 0 && press < Reps && press <= clock && clock - press <= .1f &&
            Mathf.Floor(press) > Mathf.Floor(lastPress);
        // Reserve the first and last half second of the standard set for handling the bar.
        internal const float RackFraction = .02f;
        internal static float RepTime(Exercise exercise, float progress) => Reps *
            (exercise == Exercise.BenchPress ? Mathf.InverseLerp(RackFraction,1-RackFraction,progress) : progress);
        static readonly System.Collections.Generic.List<YardGym> Stations = new();
        readonly Vector3[] rests = new Vector3[2];
        Transform[] weights;
        Exercise exercise;
        bool lifted;
        int visibleLoad = Standard;

        internal Transform[] Weights => weights;
        internal Exercise Kind => exercise;
        internal static event System.Action<YardGym> ChoosingWeight;
        internal string Title => exercise == Exercise.BenchPress ? "Bench press" : "Dumbbell curls";

        internal void Install(Exercise kind, params Transform[] equipment)
        {
            exercise = kind;
            weights = equipment;
            for (int i = 0; i < weights.Length; i++) rests[i] = weights[i].localPosition;
            Stations.Add(this);
        }

        void OnDestroy() => Stations.Remove(this);

        internal static YardGym Find(Exercise kind, Vector3 position)
        {
            if (kind != Exercise.BenchPress && kind != Exercise.DumbbellCurl) return null;
            float best = float.PositiveInfinity;
            YardGym closest = null;
            foreach (var station in Stations)
            {
                if (!station || station.exercise != kind || !station.isActiveAndEnabled) continue;
                float distance = (position - station.transform.position).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                closest = station;
            }
            return closest;
        }

        internal bool Occupied
        {
            get
            {
                var players = PlayerMuscle.All;
                for (int i = 0; i < players.Count; i++)
                    if (players[i] && players[i].CurrentExercise == exercise &&
                        Find(exercise, players[i].transform.position) == this) return true;
                foreach (var member in Sales.CustomerNpc.All)
                    if (member && member.LiftStation == this) return true;
                return false;
            }
        }

        public bool CanInteract => PlayerMuscle.Local && PlayerMuscle.Local.IsSpawned &&
            PlayerHeat.Local && !PlayerHeat.Local.IsBusy && MuscleConfig.Settings;

        public string InteractionText => Occupied ? Title + " · In use" :
            Title;

        public void Interact()
        {
            if (CanInteract && !Occupied) ChoosingWeight?.Invoke(this);
        }

        internal void ShowLoad(int load)
        {
            if (load == visibleLoad) return;
            foreach (var weight in weights)
            {
                weight.GetChild(visibleLoad).gameObject.SetActive(false);
                weight.GetChild(load).gameObject.SetActive(true);
            }
            visibleLoad = load;
        }

        internal void BeginLift(int load)
        {
            ShowLoad(load);
            lifted = true;
        }

        void LateUpdate()
        {
            if (!lifted || Occupied) return;
            for (int i = 0; i < weights.Length; i++)
                weights[i].SetLocalPositionAndRotation(rests[i], Quaternion.identity);
            ShowLoad(Standard);
            lifted = false;
        }
    }
}
