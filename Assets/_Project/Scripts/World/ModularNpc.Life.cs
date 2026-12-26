using ProteinUnderground.Gains;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using ProteinUnderground.Sales;
using UnityEngine;

namespace ProteinUnderground.World
{
    public sealed partial class ModularNpc
    {
        static DayNightLighting sky;
        static int lastSkySearch = -1;
        internal static bool Raining
        {
            get
            {
                if (!sky && lastSkySearch != Time.frameCount)
                {
                    lastSkySearch = Time.frameCount;
                    sky = FindAnyObjectByType<DayNightLighting>();
                }
                return sky && sky.Conditions.Rain > .18f;
            }
        }

        /// <summary>Just over their head, for a speech bubble.</summary>
        internal Vector3 SpeechPoint => (rig && rig.Bench ? rig.SeatPoint - Vector3.up*(.31f*height) : transform.position)
            + Vector3.up*((appearance.CoversHair ? 2.02f : 1.88f)*height);

        float nextLook, lookUntil, lookAgain;
        bool sheltered;
        CitizenNpc walker;
        CustomerNpc shopper;
        OfficerNpc officer;
        bool rolesCached;

        void UpdateLife()
        {
            if (!rolesCached)
            {
                TryGetComponent(out walker);
                TryGetComponent(out shopper);
                TryGetComponent(out officer);
                rolesCached = true;
            }
            if (!walker && !shopper && !officer) return;
            var subject = walker ? walker.FilmSubject : shopper ? shopper.FilmSubject : null;
            bool filming = walker && walker.Filming || shopper && shopper.Filming;
            bool delivering = walker && walker.Snitching || shopper && shopper.Snitching;
            rig.NpcItem = filming ? HandProp.Phone : delivering ? HandProp.Photo : walker && walker.HasGroceries ? "kale_bag" : officer && officer.InLine ? HandProp.Notebook : null;
            if (!replying) rig.ReplyTo = filming ? subject : null;
            bool free = !replying && !Reacting && !filming && !(walker && (walker.AtDoor || walker.Snitching || walker.Fleeing))
                && !(shopper && (BusyCustomer || shopper.Snitching || shopper.MeetingOrderId != 0))
                && !(officer && (officer.Alert > 0 || officer.Mode is not (OfficerMode.Patrol or OfficerMode.Post)));
            bool bench = walker && walker.OnBench;
            rig.Bench = bench ? walker.transform : null;
            if (bench)
            {
                var seat = walker.Seat;
                rig.SeatPoint = seat.Point;
                rig.SeatFacing = seat.Facing;
            }
            if (walker) walker.AlignSeat(rig.Bench,rig.SeatPoint);
            var partner = walker && free ? walker.Partner : null;
            if (bench && free)
            {
                partner = walker.BenchNeighbour;
            }
            rig.Chat = partner ? partner.transform : null;
            rig.SecondSpeaker = partner && partner.CitizenIndex < walker.CitizenIndex;
            rig.Turn = !partner ? 0 : UI.SpeechBubbles.IsSpeaking(this) ? 1 : partner.Voice && UI.SpeechBubbles.IsSpeaking(partner.Voice) ? -1 : 0;
            rig.Coffee = free && ((walker && walker.HasCup && !walker.HasGroceries) || (officer && officer.CoffeeBreak));
            bool member = shopper && shopper.GymClub != 0;
            rig.Stretching = free && shopper && shopper.Stretching && (member || !Raining);
            // Members lift with the player's animations, on the same equipment.
            rig.GymStation = member ? shopper.LiftStation : null;
            if (rig.GymStation)
            {
                rig.GymProgress = shopper.SetProgress;
                rig.GymLoad = GymRules.LoadFor((muscle + bonus) / 100f);
            }
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + .24f;
                sheltered = Raining && Physics.Raycast(transform.position + Vector3.up*1.92f,Vector3.up,10,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                var player = FirstPersonController.Local;
                if (free && player && !partner && (Time.time >= lookAgain || Time.time < lookUntil))
                {
                    var from = transform.position + Vector3.up*1.55f;
                    var to = player.transform.position + Vector3.up*1.55f;
                    var delta = to-from;
                    if (NpcLife.Notices(rig.NpcFacing,delta)
                        && (!Physics.Linecast(from,to,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                            || hit.transform.IsChildOf(player.transform)))
                    {
                        if (Time.time >= lookAgain)
                        {
                            var settings = MuscleConfig.Settings;
                            rig.Impressed = !officer && settings && player.TryGetComponent<PlayerMuscle>(out var body)
                                && NpcLife.Impressed(body.Muscle,settings.MaxMuscle);
                            lookUntil = Time.time + (rig.Impressed ? 2.25f : 1.1f);
                            lookAgain = lookUntil + 4;
                        }
                        rig.Glance = player.transform;
                    }
                    else rig.Glance = null;
                }
            }
            if (!free || partner || Time.time >= lookUntil) rig.Glance = null;
            rig.Umbrella = (free || Reacting && mood is not (DealMood.Flex or DealMood.Clap or DealMood.Gawp)) && !officer && !bench && !sheltered && !member && Raining;
        }
    }
}
