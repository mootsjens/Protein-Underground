using System;
using System.Collections.Generic;

namespace ProteinUnderground.Regime
{
    /// <summary>
    /// The Ministry's programme, pure: a pause (the screens show their slogans), a film, a pause, the next film, round and round.
    /// It depends only on the shared network clock, so every player sees the same film at the same moment.
    /// </summary>
    public static class BroadcastSchedule
    {
        public readonly struct Slot
        {
            /// <summary>Which film is on, or -1 during a pause.</summary>
            public readonly int Film;
            /// <summary>How far into the film, in seconds.</summary>
            public readonly double At;
            /// <summary>Counts every film ever shown, so a repeat is not mistaken for the same showing. -1 during a pause.</summary>
            public readonly long Showing;

            public Slot(int film, double at, long showing)
            {
                Film = film;
                At = at;
                Showing = showing;
            }
        }

        public static readonly Slot Pause = new Slot(-1, 0, -1);

        public static Slot SlotAt(double now, IReadOnlyList<double> lengths, double pauseSeconds)
        {
            if (lengths == null || lengths.Count == 0 || now < 0 || double.IsNaN(now))
                return Pause;
            pauseSeconds = Math.Max(0, pauseSeconds);
            var round = 0.0;
            foreach (var length in lengths)
                round += pauseSeconds + Math.Max(0, length);
            if (round <= 0)
                return Pause;
            var rounds = Math.Floor(now / round);
            var t = now - rounds * round;
            for (var i = 0; i < lengths.Count; i++)
            {
                if (t < pauseSeconds)
                    return Pause;
                t -= pauseSeconds;
                if (t < lengths[i])
                    return new Slot(i, t, (long)rounds * lengths.Count + i);
                t -= Math.Max(0, lengths[i]);
            }
            return Pause;
        }
    }
}
