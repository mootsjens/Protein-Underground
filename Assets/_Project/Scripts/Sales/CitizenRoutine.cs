using System;

namespace ProteinUnderground.Sales
{
    /// <summary>What a citizen is up to at some hour. Not synced: only the host acts on it.</summary>
    public enum Duty : byte { Home, Stroll, Work, Shop, Lunch }

    /// <summary>
    /// Everyone's day (pure). A citizen keeps the same timetable every day, give or take a quarter of an hour, so players can learn
    /// who is where and when. Curfew and rain are the caller's business.
    /// </summary>
    public static class CitizenRoutine
    {
        public enum Shift { Early, Late, Retired, Afternoon, Believer }

        /// <summary>The most a day can start early or late, in hours.</summary>
        public const float Drift = .25f;

        readonly struct Block
        {
            public readonly float From;
            public readonly Duty Duty;
            public Block(float from, Duty duty) { From = from; Duty = duty; }
        }

        // From these hours on. Before the first line and after the last one they're at home.
        static readonly Block[][] s_Days =
        {
            /* Early */ new[]
            {
                new Block(7.3f, Duty.Stroll), new Block(8.1f, Duty.Work), new Block(11.9f, Duty.Lunch), new Block(13.4f, Duty.Work),
                new Block(16f, Duty.Shop), new Block(17.4f, Duty.Stroll), new Block(19.6f, Duty.Home),
            },
            /* Late */ new[]
            {
                new Block(7.6f, Duty.Stroll), new Block(8.9f, Duty.Shop), new Block(10.3f, Duty.Work), new Block(13.3f, Duty.Lunch),
                new Block(14.8f, Duty.Work), new Block(17.7f, Duty.Stroll), new Block(20.2f, Duty.Home),
            },
            /* Retired */ new[]
            {
                new Block(7.3f, Duty.Stroll), new Block(9.6f, Duty.Shop), new Block(11f, Duty.Lunch), new Block(12.6f, Duty.Home),
                new Block(14f, Duty.Stroll), new Block(17f, Duty.Shop), new Block(18.2f, Duty.Stroll), new Block(19.2f, Duty.Home),
            },
            /* Afternoon */ new[]
            {
                new Block(8.6f, Duty.Stroll), new Block(11.2f, Duty.Shop), new Block(12.6f, Duty.Lunch), new Block(14.1f, Duty.Work),
                new Block(17.9f, Duty.Stroll), new Block(20.4f, Duty.Home),
            },
            /* Believer: out watching everybody else. */ new[]
            {
                new Block(7.3f, Duty.Stroll), new Block(10.2f, Duty.Shop), new Block(11.4f, Duty.Stroll), new Block(12.8f, Duty.Lunch),
                new Block(14f, Duty.Stroll), new Block(20.3f, Duty.Home),
            },
        };

        // In roster order: Herbert, Kyle, Mrs Pumpernickel, Juniper, Chad, Doris, Dev, Pastor Quinn, Tiny Tim, Saffron,
        // Percival, Dahlia, Lord Fennel, Daisy.
        static readonly Shift[] s_Shifts =
        {
            Shift.Retired, Shift.Afternoon, Shift.Retired, Shift.Early, Shift.Early, Shift.Early, Shift.Afternoon, Shift.Late,
            Shift.Late, Shift.Afternoon, Shift.Retired, Shift.Late, Shift.Retired, Shift.Afternoon,
        };

        public static Shift ShiftOf(int citizen, bool believer) =>
            believer ? Shift.Believer : citizen >= 0 && citizen < s_Shifts.Length ? s_Shifts[citizen] : (Shift)(Math.Abs(citizen) % 4);

        /// <summary>How late this citizen runs, in hours. Fixed per person, so that people on the same shift don't move as one.</summary>
        public static float Lateness(int citizen) => ((citizen * 37 + 5) % 11 / 10f * 2f - 1f) * Drift;

        /// <summary>What they do at <paramref name="hour"/> (0 to 24).</summary>
        public static Duty At(int citizen, bool believer, double hour)
        {
            var duty = Duty.Home;
            foreach (var block in s_Days[(int)ShiftOf(citizen, believer)])
            {
                if (hour < block.From + Lateness(citizen))
                    break;
                duty = block.Duty;
            }
            return duty;
        }

        /// <summary>The part of the evening in which a citizen's windows show whether anybody is in.</summary>
        public static bool ComingHome(float hour) => hour >= 17.5f && hour < 21f;

        /// <summary>The light in a citizen's house while they're <see cref="ComingHome"/>: 0 or 1, or -1 to follow the town's clock.</summary>
        public static float WindowLevel(float hour, bool livedIn, bool someoneIn) =>
            !livedIn || !ComingHome(hour) ? -1f : someoneIn ? 1f : 0f;

        /// <summary>The hour at which the first block of a duty starts, or -1. For gossip about who is where.</summary>
        public static float StartOf(int citizen, bool believer, Duty duty)
        {
            foreach (var block in s_Days[(int)ShiftOf(citizen, believer)])
                if (block.Duty == duty)
                    return block.From + Lateness(citizen);
            return -1f;
        }
    }
}
