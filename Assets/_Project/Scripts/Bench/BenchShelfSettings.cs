using UnityEngine;

namespace ProteinUnderground.Bench
{
    /// <summary>Tuning for the garage bench shelf (0.1.10): its size and how full it looks.</summary>
    [CreateAssetMenu(menuName = "Protein Underground/Bench Shelf Settings", fileName = "BenchShelfSettings")]
    public class BenchShelfSettings : ScriptableObject
    {
        [Tooltip("Slots in the shelf (like the fridge, but packed goods only and normal spoiling).")]
        [Min(1)] public int Slots = 12;

        [Tooltip("Units of goods per prop on the shelves: 1 shows one carton per carton. When there are more props " +
                 "than places on the shelves, the shelves just look full.")]
        [Min(1)] public int UnitsPerProp = 1;

        [Tooltip("How far a prop may turn from straight, for a lived-in look (degrees, either way).")]
        [Range(0f, 45f)] public float PropJitterDegrees = 10f;

        [Tooltip("How far a prop may slide from its place along the shelf (metres, either way).")]
        [Range(0f, 0.1f)] public float PropJitterMetres = 0.02f;

        [Tooltip("Players this close to the shelf can use it, and packing here can send finished packs to it (metres).")]
        [Min(1f)] public float PackingRange = 6f;
    }
}
