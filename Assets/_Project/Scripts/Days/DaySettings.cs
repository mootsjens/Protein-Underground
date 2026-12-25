using UnityEngine;

namespace ProteinUnderground.Days
{
    /// <summary>Tuning for the day: wake-up, curfew, end of day, sleeping and the safe places.</summary>
    [CreateAssetMenu(menuName = "Protein Underground/Day Settings", fileName = "DaySettings")]
    public class DaySettings : ScriptableObject
    {
        [Header("Clock (hours, 0-24)")]
        [Tooltip("Everyone wakes up in the garage at this hour.")]
        [Range(0f, 23.99f)] public float WakeHour = 7f;
        [Tooltip("Curfew starts at this hour and lasts until wake-up. Decrees may change it later.")]
        [Range(0f, 23.99f)] public float CurfewHour = 21f;
        [Tooltip("The day ends at this hour after midnight, even if nobody went to bed.")]
        [Range(0f, 12f)] public float DayEndHour = 2f;
        [Tooltip("While a player is chased the day doesn't end, for at most this many hours longer.")]
        [Range(0f, 4f)] public float ChaseOvertimeHours = 3f;
        [Tooltip("Players can go to bed from this hour on.")]
        [Range(0f, 23.99f)] public float SleepFromHour = 18f;

        [Header("Curfew")]
        [Tooltip("Real seconds before the same player can be reported for curfew again.")]
        public float CurfewReportCooldownSeconds = 30f;

        [Header("Safe places (world space boxes)")]
        public Bounds Garage = new Bounds(new Vector3(15f, 2f, 0f), new Vector3(14f, 6f, 14f));
        public Bounds Jail = new Bounds(new Vector3(-47f, 2f, 41f), new Vector3(18f, 6f, 16f));

        [Header("Saving")]
        [Tooltip("In-game hours between autosaves on the host (0 = only at the end of the day). The game also saves when the host leaves.")]
        [Min(0f)] public float AutosaveHours = 3f;

        [Header("Summary")]
        [Tooltip("Real seconds the end-of-day summary stays up unless closed.")]
        public float SummarySeconds = 25f;
    }
}
