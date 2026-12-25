using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>The locks in the Ministry Quarter. The number is the bit in saves: only add to the end.</summary>
    public enum MinistryDoorKind
    {
        /// <summary>The front doors of the headquarters: open to visitors until curfew.</summary>
        Front,
        /// <summary>From the lobby to the corridor: shut all day, and left open for the guard's round after curfew.</summary>
        Staff,
        /// <summary>From the corridor to the yard.</summary>
        Back,
        /// <summary>Minister Thyme's own office.</summary>
        Office,
        /// <summary>The front door of the TV studio.</summary>
        Studio,
        /// <summary>Out of the studio at the side. No handle outside.</summary>
        FireExit,
        /// <summary>The bookcase in the office, and what is behind it.</summary>
        Bookcase,
    }

    public enum MinistryAnswer : byte
    {
        Ok, Invalid, TooFar, Closed, NoHandle, DoorHolds, KeySold, KeyClosed, CantAfford, HandsFull, Live, DeadAir, AirRest,
        DeskEmpty, DeskRest, FileRest,
    }

    /// <summary>What the crew says on television.</summary>
    public enum CrewMessage { None, Truth, Advert }

    /// <summary>
    /// The Ministry Quarter (pure, testable): what opens which door, what a crew message on television does, how often each job can
    /// be done, and how much steak the Minister has.
    /// </summary>
    public static class MinistryRules
    {
        /// <summary>What Clerk Parsnip wants for his key. It works until the locks are changed in the morning.</summary>
        public const int KeyPrice = 400;
        /// <summary>To shoulder a Ministry door open. More than the Detention Wing's: they learned.</summary>
        public const float DoorMuscle = 60f, DoorNoise = 45f, DoorHeat = 8f;

        /// <summary>Real seconds by the microphone, when the guards notice who is on, and how far you may lean away from it.</summary>
        public const float AirSeconds = 15f, AlarmSeconds = 5f, MicReach = 3.5f, AlarmRange = 90f;
        /// <summary>The crew's message stays on every screen for a day (in days).</summary>
        public const double MessageDays = 1;
        public const float AdvertOrders = 1.6f, AirHeat = 15f;

        /// <summary>Days before each job can be done again.</summary>
        public const int AirRest = 3, DeskRest = 4, FileRest = 5, SteakRest = 4;
        /// <summary>Once a crate gets home, word goes round and customers order steak for this long (in days).</summary>
        public const double SteakTalkDays = 3;
        public const float SteakHomeHeat = 8f;
        public const int MostCrates = 6;

        /// <summary>Whether a door stands open by itself at this hour.</summary>
        public static bool OpenByItself(MinistryDoorKind door, bool curfew) =>
            door == MinistryDoorKind.Front ? !curfew : door == MinistryDoorKind.Staff && curfew;

        public static bool IsOpen(int doors, MinistryDoorKind door, bool curfew) => OpenByItself(door, curfew) || (doors & (1 << (int)door)) != 0;

        /// <summary>What happens when somebody tries a closed door. <paramref name="loud"/>: with a shoulder.</summary>
        public static MinistryAnswer Try(MinistryDoorKind door, bool curfew, bool inside, bool key, float muscle, out bool loud)
        {
            loud = false;
            if (inside && door != MinistryDoorKind.Bookcase)
                return MinistryAnswer.Ok; // nobody gets locked in, whatever the hour
            if (!curfew)
                return MinistryAnswer.Closed;
            if (door == MinistryDoorKind.Bookcase)
                return MinistryAnswer.Ok;
            if (door == MinistryDoorKind.FireExit)
                return MinistryAnswer.NoHandle;
            if (door is MinistryDoorKind.Front or MinistryDoorKind.Staff)
                return MinistryAnswer.Closed;
            if (key)
                return MinistryAnswer.Ok;
            if (muscle < DoorMuscle)
                return MinistryAnswer.DoorHolds;
            loud = true;
            return MinistryAnswer.Ok;
        }

        // ---------------------------------------------------------------- on air

        public static int Reputation(CrewMessage message, bool sawTheSteak) => message == CrewMessage.Truth ? sawTheSteak ? 60 : 35 : message == CrewMessage.Advert ? 20 : 0;

        /// <summary>Points of resistance: a town that knows about the steak is hard to govern.</summary>
        public static int Resistance(CrewMessage message, bool sawTheSteak) => message == CrewMessage.Truth ? sawTheSteak ? 8 : 4 : 0;

        /// <summary>How far one broadcast brings a decree's repeal: half of what the street has to do, rounded up.</summary>
        public static int RepealSteps(int goal) => goal <= 0 ? 0 : (goal + 1) / 2;

        static readonly string[] k_Truth =
        {
            "YOUR NEIGHBOUR\nIS HUNGRY TOO", "THE BROCCOLI\nWAS NEVER\nTHE ANSWER", "EAT AN EGG.\nTELL A FRIEND.", "WHO VOTED\nFOR THIS?",
        };

        static readonly string[] k_Steak =
        {
            "MINISTER THYME\nEATS STEAK", "ASK HIM WHAT\nIS BEHIND\nTHE BOOKCASE", "SALAD FOR YOU.\nSIRLOIN FOR HIM.", "HE LIKES IT\nMEDIUM RARE",
        };

        static readonly string[] k_Advert =
        {
            "HUNGRY?\nASK AROUND.", "TWO EGGS.\nNO QUESTIONS.", "BIG ARMS,\nSMALL PRICES", "NOT AVAILABLE\nIN SHOPS",
        };

        public static string Slogan(CrewMessage message, bool sawTheSteak, int slot)
        {
            var lines = message == CrewMessage.Advert ? k_Advert : sawTheSteak ? k_Steak : k_Truth;
            return lines[(slot % lines.Length + lines.Length) % lines.Length];
        }

        // ---------------------------------------------------------------- signs

        // Widths of the bold lettering's characters, in thousandths of its height. Everything else is about as wide as a digit.
        const string k_Narrow = " ,.I", k_Slim = "!-():", k_Wide = "ABCDHKNRU", k_Round = "GOQ";

        /// <summary>How much room lettering takes on a sign (in metres), for TextMesh at font size 80.</summary>
        public static Vector2 TextSize(string text, float characterSize)
        {
            var em = characterSize * 8f;
            var lines = text.Split('\n');
            var widest = 0f;
            foreach (var line in lines)
            {
                var width = 0;
                foreach (var c in line)
                    width += c == '\'' ? 238 : k_Narrow.IndexOf(c) >= 0 ? 278 : k_Slim.IndexOf(c) >= 0 ? 333 : k_Wide.IndexOf(c) >= 0 ? 722
                        : k_Round.IndexOf(c) >= 0 ? 778 : c == 'M' ? 833 : c == 'W' ? 944 : c is 'F' or 'L' or 'T' or 'Z' or '?' ? 611 : c is >= '0' and <= '9' or 'J' ? 556 : 667;
                widest = Mathf.Max(widest, width * .001f * em);
            }
            return new Vector2(widest, em * 1.15f * lines.Length);
        }

        // ---------------------------------------------------------------- the freezer

        /// <summary>One for the way home, and more for a bigger crew.</summary>
        public static int Crates(int crew) => Mathf.Clamp(Mathf.Max(1, crew) + 2, 3, MostCrates);

        /// <summary>Light and heavy ones take turns, as on the quay.</summary>
        public static int Steaks(int crate, float unitKg) =>
            Mathf.Max(1, Mathf.FloorToInt((crate % 2 == 0 ? Heist.HarbourRules.LightKg : Heist.HarbourRules.HeavyKg) / Mathf.Max(.1f, unitKg)));
    }
}
