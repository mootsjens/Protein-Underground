using UnityEngine;

namespace ProteinUnderground.Base
{
    /// <summary>Tuning for moving furniture around your place (0.1.16).</summary>
    [CreateAssetMenu(menuName = "Protein Underground/Furniture Settings", fileName = "FurnitureSettings")]
    public class FurnitureSettings : ScriptableObject
    {
        [Tooltip("Seconds to hold E on a piece of furniture before it lifts into move mode (a tap still uses it).")]
        [Min(0.1f)] public float HoldToMoveSeconds = 0.45f;
        [Tooltip("Placement grid, metres.")]
        [Min(0f)] public float Grid = 0.25f;
        [Tooltip("Degrees per turn (R, mouse wheel, bumpers).")]
        [Min(1f)] public float RotateStep = 45f;
        [Tooltip("Closest and furthest the ghost sits from you, metres.")]
        [Min(0.3f)] public float MinHoldDistance = 1.2f;
        [Min(0.5f)] public float MaxHoldDistance = 3.5f;
        [Tooltip("The host refuses a move when the player is further than this from where the piece goes.")]
        [Min(1f)] public float MoveReach = 5f;
        [Tooltip("Shrinks the physics overlap test a little so furniture can stand flush against walls and each other.")]
        [Min(0f)] public float OverlapSlack = 0.04f;
        [Header("Ghost")]
        public Material GhostOk;
        public Material GhostBad;
    }
}
