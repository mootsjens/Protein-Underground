using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using ProteinUnderground.Base;

namespace ProteinUnderground.Audio
{
    /// <summary>
    /// The samples of every short sound that is made from code, baked once per run in the background while the main menu is up.
    /// On first use they stopped the game for as long as they took: 30 ms for the rooster. A sound that isn't ready yet stays silent.
    /// </summary>
    public static class BakedSounds
    {
        public const int Takes = 3;
        static readonly SoundId[] s_Effects = { SoundId.Doorbell, SoundId.Shutter, SoundId.RadioCrackle, SoundId.BoxSmash };
        // By (MotionSound, take), (DoorStyle, opening) or SoundId.
        static readonly ConcurrentDictionary<object, float[]> s_Samples = new();
        static Task s_Baking;

        public static Task Prepare() => s_Baking ??= Task.Run(BakeAll);

        public static bool TryGet(object sound, out float[] samples)
        {
            if (s_Samples.TryGetValue(sound, out samples))
                return true;
            if (!Prepare().IsCompleted)
                return false;
            // Baking stopped halfway, or somebody forgot to add this one: late is better than never.
            samples = s_Samples.GetOrAdd(sound, Bake);
            return true;
        }

        static void BakeAll()
        {
            // Footsteps come first in the list, and first in the game.
            foreach (MotionSound sound in Enum.GetValues(typeof(MotionSound)))
                for (var take = 0; take < Takes; take++)
                    s_Samples.GetOrAdd((sound, take), Bake);
            foreach (DoorStyle style in Enum.GetValues(typeof(DoorStyle)))
            {
                if (style == DoorStyle.Automatic)
                    continue; // sounds like a sliding door
                s_Samples.GetOrAdd((style, true), Bake);
                s_Samples.GetOrAdd((style, false), Bake);
            }
            foreach (var id in s_Effects)
                s_Samples.GetOrAdd(id, Bake);
        }

        static float[] Bake(object sound) => sound switch
        {
            (MotionSound motion, int take) => MotionSynth.Bake(motion, take),
            (DoorStyle style, bool opening) => DoorSound.Generate(style, opening),
            SoundId id => SoundSynth.Generate(id),
            _ => throw new ArgumentException($"No way to make {sound}"),
        };
    }
}
