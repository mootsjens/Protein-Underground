using ProteinUnderground.Gains;
using UnityEngine;

namespace ProteinUnderground.Player
{
    public sealed partial class CharacterModel
    {
        internal PlayerMuscle Workout { get; set; }
        readonly Transform[] m_Hands = new Transform[2];
        readonly Quaternion[] m_RestHands = new Quaternion[2];
        bool m_Lifting;
        // NPCs train without a PlayerMuscle: a clean set at a steady pace.
        internal YardGym GymStation;
        internal float GymProgress;
        internal int GymLoad;

        bool AnimateWorkout()
        {
            var gym = Workout && Workout.IsSpawned ? YardGym.Find(Workout.CurrentExercise, Workout.transform.position) : GymStation;
            if (!gym)
            {
                if (m_Lifting)
                {
                    m_Lifting = false;
                    m_Rig.localRotation = Quaternion.identity;
                    for (int i=0;i<2;i++) m_Hands[i].localRotation = m_RestHands[i];
                    ShowInMirror(false);
                }
                return false;
            }
            if (!m_Lifting)
            {
                m_Lifting = true;
                ShowInMirror(true);
                m_PoseWeights = Vector3.zero;
                m_Swing = m_Speed = 0;
                if (cup) cup.gameObject.SetActive(false);
                if (canopy) canopy.gameObject.SetActive(false);
                if (m_Cane) m_Cane.gameObject.SetActive(false);
            }
            if (!Workout)
            {
                gym.BeginLift(GymLoad);
                Lift(gym, gym.Kind, GymProgress, null);
                return true;
            }
            gym.BeginLift(Workout.LoadIndex);
            Lift(gym, Workout.CurrentExercise, Workout.SetProgress, Workout.IsOwner ? FirstPersonController.Local : null);
            return true;
        }

        // Slow through the sticking point and push through it. Both curves still start
        // and finish at the same instant, so the turnaround stays on the timing cue.
        static float LiftFraction(float time, float fatigue)
        {
            float smooth = Mathf.SmoothStep(0, 1, time);
            float grind = .42f * Mathf.SmoothStep(0, 1, time / .39f)
                + .58f * Mathf.SmoothStep(0, 1, (time - .54f) / .46f);
            return Mathf.Lerp(smooth, grind, fatigue);
        }

        // Each peer samples the same set clock. The rig moves to the equipment without
        // teleporting the network controller or losing the player's original position.
        internal void Lift(YardGym gym, Exercise exercise, float progress, FirstPersonController viewer)
        {
            var station = gym.transform;
            var rotation = station.rotation;
            var origin = station.position - Vector3.up * station.localPosition.y;
            var press = exercise == Exercise.BenchPress;
            float clock = YardGym.RepTime(exercise, progress);
            int rep = Mathf.Min(YardGym.Reps - 1, Mathf.FloorToInt(clock));
            float phase = clock - rep;
            float target = Workout ? Workout.TargetFor(rep) : YardGym.Target(exercise);
            float fatigue = Workout ? Workout.Fatigue : .5f * progress;
            float peak = target - .02f;
            float approach = phase / peak;
            float release = (phase - peak - .04f) / (.96f - peak);
            float effort = press
                ? Mathf.SmoothStep(0, 1, approach) * (1 - LiftFraction(release, fatigue))
                : LiftFraction(approach, fatigue) * Mathf.SmoothStep(1, 0, release);
            // Give the host time to confirm the last legal tap. Recover before the next rep
            // so even a missed final press blends back into the normal rack motion.
            float fail = 0, shake = 0;
            if (Workout && !Workout.CleanRep(rep))
            {
                float start = target + Workout.WindowFor(rep) + .045f;
                float t = Mathf.InverseLerp(start, .985f, phase);
                fail = Mathf.SmoothStep(0, 1, t / .24f) * Mathf.SmoothStep(1, 0, (t - .52f) / .48f);
                shake = fail * Mathf.Sin((phase - start) * 82f);
                // A stalled bar sinks back toward the chest. Failed curls give way early.
                effort = press ? Mathf.Lerp(effort, .91f, fail) + .04f * shake
                    : Mathf.Lerp(effort, .14f, fail) + .045f * shake;
            }
            // Load peaks mid-push or mid-curl. Fade out at the rack and let the
            // separate missed-rep motion take over when a lift fails.
            float push = Mathf.Clamp01(press ? release : approach);
            float strain = fatigue * (1 - fail) * (.35f * effort + .78f * 4 * push * (1 - push));
            float wave = clock * 81f + .65f * Mathf.Sin(clock * 13f);
            float tremor = strain * (.65f * Mathf.Sin(wave) + .35f * Mathf.Sin(clock * 107f));
            float imbalance = strain * Mathf.Sin(clock * 69f + 1.2f);
            var blink = Mathf.Clamp01(Mathf.Abs(Mathf.Repeat(Time.time,3.6f)-1.8f)*14);
            blink *= 1 - .84f * fail - .46f * strain;
            m_UpperBody.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            m_Head.localRotation = Quaternion.Euler((press ? 8 : 6-5*effort) + 14*fail + 8*strain,0,3*shake + imbalance);
            for (int i=0;i<2;i++)
            {
                m_Eyes[i].localScale = new(1, Mathf.Max(.08f,blink),1);
                for (int j=0;j<4;j++)
                {
                    m_Fingers[i,j].localRotation = Quaternion.Euler(-97,0,0);
                    m_Fingers[i,j].localScale = new(1,.66f,1);
                }
            }

            if (press)
            {
                var hip = new Vector3(0,.578f+.039f*m_Physique,.15f);
                var flat = Quaternion.Euler(-90,0,0);
                // Some NPCs are taller or shorter than the player. The equipment isn't.
                float scale = Mathf.Max(.01f, transform.lossyScale.y);
                m_Rig.SetPositionAndRotation(origin+rotation*(hip-flat*Vector3.up*(.847f*scale)),rotation*flat);
                float rack = Mathf.SmoothStep(1,0,Mathf.Min(progress,1-progress)/YardGym.RackFraction);
                float low = .753f+.091f*m_Physique;
                var bar = new Vector3(0,Mathf.Lerp(1.116f+.036f*m_Physique,low,effort),
                    Mathf.Lerp(-.218f,-.12f,effort));
                bar += new Vector3(.012f * imbalance, .019f * tremor, .01f * tremor);
                bar = Vector3.Lerp(bar,new(0,1.115f,-.357f),rack);
                var weight = gym.Weights[0];
                var barRotation = rotation * Quaternion.Euler(0, .8f*tremor, 3*fail + 1.4f*shake + 1.8f*imbalance);
                weight.SetPositionAndRotation(origin+rotation*bar,barRotation);
                for (int i=0;i<2;i++)
                {
                    int s = i*2-1;
                    float grip = .329f+.09f*m_Physique;
                    var wrist = weight.position+barRotation*new Vector3(s*grip,-.063f,-.024f);
                    PressArm(i,s,wrist,barRotation,effort, tremor + s * imbalance);
                    // Plant both soles outside the pad. Bend the knee to meet the mat.
                    float thigh = Mathf.Asin(Mathf.Clamp((hip.y-.062f-(.087f+Segment)*scale)/(Segment*.8f*scale),-1,1))*Mathf.Rad2Deg;
                    var upper = Quaternion.Euler(thigh,0,0)*Quaternion.AngleAxis(s*36,Vector3.forward);
                    m_Legs[i].localRotation = upper;
                    m_Knees[i].localRotation = Quaternion.Euler(90-thigh,0,0);
                    m_Ankles[i].rotation = rotation;
                }
                if (viewer) viewer.WatchSet(origin+rotation*new Vector3(1.54f,1.58f,1.46f),origin+rotation*new Vector3(0,.72f,-.04f));
            }
            else
            {
                var feet = origin+rotation*new Vector3(0,.023f,1.37f);
                m_Rig.SetPositionAndRotation(feet,rotation);
                var sway = Quaternion.Euler(2-effort*4+12*fail-6*strain,0,2*shake + imbalance);
                var waist = Vector3.up*.89f;
                m_UpperBody.SetLocalPositionAndRotation(waist-sway*waist,sway);
                for(int i=0;i<2;i++)
                {
                    int s=i*2-1;
                    m_Legs[i].localRotation = Quaternion.Euler(0,0,s*6);
                    m_Knees[i].localRotation = Quaternion.identity;
                    m_Ankles[i].rotation = rotation;
                    // Slightly different rhythms keep the two free weights independent.
                    float wobble = .65f * tremor + s * .55f * imbalance;
                    m_Arms[i].localRotation = Quaternion.Euler(-9-15*effort-10*fail + 2*wobble,0,s*(17+5*fail+2*strain+2*wobble));
                    m_Elbows[i].localRotation = Quaternion.Euler(-8-104*effort+s*6*shake + 4*wobble,0,0);
                    var hand = m_Hands[i];
                    hand.rotation = rotation*Quaternion.Euler(-24-107*effort + 6*wobble,0,s*4*wobble);
                    gym.Weights[i].SetPositionAndRotation(hand.TransformPoint(new Vector3(0,-.062f,.024f)),hand.rotation);
                    m_Biceps[i].SetBlendShapeWeight(0,effort*Mathf.Lerp(24,100,m_Physique));
                }
                if (viewer) viewer.WatchSet(feet+rotation*new Vector3(1.2f,1.38f,2.07f),feet+Vector3.up*.96f);
            }
        }

        void PressArm(int i,int side,Vector3 wrist,Quaternion frame,float effort,float tremor)
        {
            // Solve the two bone lengths for a fixed grip. Keep elbows out and below the bar.
            var shoulder = m_Arms[i];
            var elbow = m_Elbows[i];
            var hand = m_Hands[i];
            float a = elbow.localPosition.magnitude, b = hand.localPosition.magnitude;
            var offset = (wrist-shoulder.position)/Mathf.Max(.01f,transform.lossyScale.y);
            float length = Mathf.Min(offset.magnitude,a+b-.001f);
            var direction = offset.normalized;
            float along = (a*a-b*b+length*length)/(2*length);
            var pole = Vector3.ProjectOnPlane(frame*new Vector3(.88f*side,0,.48f + .07f*tremor),direction).normalized;
            var upper = direction*along+pole*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            var lower = direction*length-upper;
            shoulder.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(lower,upper),-upper)
                * Quaternion.FromToRotation(elbow.localPosition,Vector3.down);
            elbow.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(-upper,lower),-lower)
                * Quaternion.FromToRotation(hand.localPosition,Vector3.down);
            hand.rotation = frame*Quaternion.Euler(0,0,180);
            m_Biceps[i].SetBlendShapeWeight(0,effort*Mathf.Lerp(10,46,m_Physique));
        }
    }
}
