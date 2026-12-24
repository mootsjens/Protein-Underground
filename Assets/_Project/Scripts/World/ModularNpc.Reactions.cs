using ProteinUnderground.Audio;
using ProteinUnderground.Player;
using ProteinUnderground.Sales;
using UnityEngine;

namespace ProteinUnderground.World
{
    public sealed partial class ModularNpc
    {
        DealMood mood;
        string moodItem, moodLine;
        Transform moodSeller;
        Vector3 moodSpot;
        float moodStart;
        bool moodSpoken;

        internal bool Reacting => mood != DealMood.None;

        /// <summary>How big they look right now: 1 is as far as protein goes, steroids go further.</summary>
        internal float Size => (muscle + bonus) / 100f;

        /// <summary>Their mumbling voice. It drops as they grow.</summary>
        internal MumbleVoice Timbre => MumbleVoice.For(appearance.Shape, Size,
            appearance.facialHair != NpcAppearance.Beard.CleanShaven,
            appearance.facialHair == NpcAppearance.Beard.CleanShaven && (appearance.hair is NpcAppearance.Hair.Bob or NpcAppearance.Hair.Updo
                or NpcAppearance.Hair.SpaceBuns or NpcAppearance.Hair.Waves
                || appearance.clothes is NpcAppearance.Outfit.SunDress or NpcAppearance.Outfit.BallGown or NpcAppearance.Outfit.MaxiDress),
            appearance.scrawny);

        /// <summary>Act out how a deal went, on this PC. <paramref name="seller"/>: who to turn to, or null.
        /// <paramref name="hold"/>: on the host, also stop walking for it.</summary>
        internal void React(DealMood how, string item, string line, Transform seller, float delay = DealReactions.Delay, bool hold = false)
        {
            FinishReply();
            FinishReaction();
            if (!rig || how == DealMood.None) return;
            mood = how;
            moodItem = item;
            moodLine = line;
            moodSeller = seller;
            moodSpot = transform.position;
            moodStart = Time.time + delay;
            moodSpoken = false;
            if (hold) StandStill();
        }

        // After UpdateLife, which would otherwise empty their hand again.
        void UpdateReaction()
        {
            if (!Reacting) return;
            float t = Time.time - moodStart;
            bool stop = t >= DealReactions.Seconds(mood) || BusyCustomer || UnavailableCitizen
                || walker && (walker.Filming || walker.Snitching) || shopper && (shopper.Filming || shopper.Snitching);
            if (stop)
            {
                FinishReaction();
                return;
            }
            // Pushed or already walking off: don't slide along sideways.
            bool still = (transform.position - moodSpot).sqrMagnitude < .09f;
            rig.ReplyTo = still && moodSeller && t > -DealReactions.Delay ? moodSeller : null;
            if (t < 0) return;
            rig.Mood = mood;
            rig.MoodTime = t;
            rig.NpcItem = t < DealReactions.HoldsUntil(mood) ? moodItem : null;
            rig.Pose = mood == DealMood.Flex && t > .55f && t < 2.45f ? FlexPose.DoubleBiceps : FlexPose.Relaxed;
            rig.GestureScowl = mood == DealMood.Appalled && t < 4.5f;
            if (moodSpoken || t < DealReactions.SpeaksAt(mood)) return;
            moodSpoken = true;
            if (mood == DealMood.Refuse) GameAudio.Mumble(this, moodLine);
            else UI.SpeechBubbles.Say(this, moodLine, 2.4f);
        }

        void FinishReaction()
        {
            if (!Reacting) return;
            WalkOn();
            mood = DealMood.None;
            moodSeller = null;
            if (!rig) return;
            rig.Mood = DealMood.None;
            rig.ReplyTo = null;
            rig.NpcItem = null;
            rig.Pose = FlexPose.Relaxed;
            rig.GestureScowl = false;
        }
    }
}
