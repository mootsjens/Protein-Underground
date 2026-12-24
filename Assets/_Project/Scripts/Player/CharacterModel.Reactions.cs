using ProteinUnderground.Sales;
using UnityEngine;

namespace ProteinUnderground.Player
{
    public sealed partial class CharacterModel
    {
        internal DealMood Mood;
        internal float MoodTime;
        // Where the goods are: at the nose, or going inside the jacket.
        float m_ItemLift, m_ItemTuck, m_ItemPat;

        /// <summary>0 before, 1 in between and 0 after, with soft edges.</summary>
        static float Between(float t, float from, float full, float until, float gone) =>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,full,t)) * (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(until,gone,t)));

        // Stays inside the jacket: the arm comes down once the hand is empty (DealReactions.HoldsUntil).
        static float Tucked(float t, float from, float full) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,full,t));
        // Palm against the chest, fingers across it.
        static readonly Quaternion s_PalmToChest = Quaternion.LookRotation(new Vector3(.12f,0,-1),new Vector3(1,-.3f,.12f));

        // On top of the finished standing pose. Every curve starts and ends at nothing, so there is nothing to blend.
        void ApplyMood()
        {
            m_ItemLift = m_ItemTuck = m_ItemPat = 0;
            if (Mood == DealMood.None) return;
            float t = MoodTime, pitch = 0, yaw = 0, tilt = 0, lean = 0, shiver = 0;
            switch (Mood)
            {
                case DealMood.Sniff:
                    // Two short sniffs, then heaven.
                    m_ItemLift = Between(t,.15f,.55f,1.55f,2.1f);
                    pitch = 9*Between(t,.3f,.55f,1.2f,1.45f) - 5*Between(t,.6f,.68f,.72f,.82f) - 5*Between(t,.92f,1,1.04f,1.14f);
                    float bliss = Between(t,1.3f,1.6f,2.3f,2.75f);
                    pitch -= 15*bliss;
                    lean = -4*bliss;
                    shiver = 2.4f*bliss*Mathf.Sin(t*38);
                    m_ItemTuck = Tucked(t,2.1f,2.5f);
                    break;
                case DealMood.Flex:
                    // Pocket it first. Then a look at one arm, and at the other.
                    yaw = 34*Between(t,.75f,1,1.35f,1.6f) - 34*Between(t,1.45f,1.7f,2.1f,2.45f);
                    pitch = 5*Between(t,.75f,1,2.1f,2.45f);
                    m_ItemTuck = Tucked(t,.12f,.4f);
                    break;
                case DealMood.Stash:
                    yaw = 42*Between(t,.15f,.35f,.5f,.7f) - 42*Between(t,.55f,.75f,.9f,1.1f);
                    m_ItemTuck = Tucked(t,.85f,1.3f);
                    m_ItemPat = Between(t,1.4f,1.47f,1.5f,1.6f) + Between(t,1.65f,1.72f,1.75f,1.85f);
                    pitch = 10*Between(t,.9f,1.15f,1.75f,2.05f);
                    lean = 5*Between(t,.2f,.5f,1.2f,1.6f);
                    break;
                case DealMood.LookAround:
                    yaw = 50*Between(t,.1f,.3f,.65f,.9f) - 50*Between(t,.7f,.95f,1.3f,1.55f) + 38*Between(t,1.4f,1.55f,1.65f,1.85f);
                    lean = 9*Between(t,.05f,.35f,1.8f,2.3f);
                    pitch = -6*Between(t,.05f,.35f,1.8f,2.3f);
                    m_ItemTuck = Tucked(t,1.95f,2.35f);
                    break;
                case DealMood.Unimpressed:
                    m_ItemLift = Between(t,.1f,.45f,.75f,.95f);
                    pitch = 9*Between(t,.2f,.45f,.7f,.8f) - 9*Between(t,.75f,.87f,1,1.25f);
                    lean = -8*Between(t,.75f,.87f,1.1f,1.6f);
                    float no = Between(t,1.15f,1.3f,2.1f,2.5f);
                    yaw = 21*no*Mathf.Sin((t-1.15f)*11);
                    tilt = 7*no;
                    m_ItemTuck = Tucked(t,2.05f,2.45f);
                    break;
                case DealMood.Refuse:
                    float never = Between(t,.05f,.2f,1.2f,1.6f);
                    yaw = 23*never*Mathf.Sin((t-.05f)*12);
                    lean = -5*never;
                    WaveOff(never,t);
                    break;
                case DealMood.Clap:
                    float cheer = Between(t,.05f,.35f,3,3.5f);
                    pitch = cheer*(-5 + 4*Mathf.Sin(t*9));
                    tilt = 5*cheer*Mathf.Sin(t*4.5f);
                    lean = -3*cheer;
                    Clap(cheer,t);
                    break;
                case DealMood.Gawp:
                    // Look them up and down with both hands on the cheeks.
                    float gasp = Between(t,.1f,.4f,2.8f,3.3f);
                    pitch = 7*Between(t,.7f,1.1f,1.3f,1.8f) - 4*gasp;
                    lean = 6*gasp;
                    HoldFace(gasp);
                    break;
                case DealMood.Appalled:
                    float outrage = Between(t,.1f,.35f,2.3f,2.8f);
                    yaw = 26*outrage*Mathf.Sin((t-.1f)*9);
                    lean = -8*outrage;
                    WaveOff(outrage,t);
                    break;
            }
            // Around the waist, like the walking lean.
            var waist = Vector3.up*.89f;
            var bend = Quaternion.Euler(lean,0,shiver);
            m_UpperBody.localPosition += m_UpperBody.localRotation*(waist - bend*waist);
            m_UpperBody.localRotation *= bend;
            m_Head.localRotation *= Quaternion.Euler(pitch-.6f*lean,yaw,tilt-shiver);
        }

        // One flat palm: keep that away from me.
        void WaveOff(float weight,float t)
        {
            var arm = m_Arms[1];
            var elbow = m_Elbows[1];
            var hand = m_Hands[1];
            var upper = arm.localRotation;
            var lower = elbow.localRotation;
            var frame = m_Rig.rotation;
            var goal = m_UpperBody.TransformPoint(new Vector3(.17f+.05f*Mathf.Sin(t*12),1.2f,.36f+.05f*m_Physique));
            goal = arm.position + (goal-arm.position)/m_Rig.lossyScale.y; // Reach solves in unscaled bone lengths
            Reach(arm,elbow,hand,goal,frame*new Vector3(.7f,-1,-.3f));
            // Fingers up, palm to whoever is asking. The same palm as the wave. Turned with the forearm: hanging and raised are half a turn apart.
            var palm = Quaternion.Inverse(elbow.rotation)*frame*Quaternion.Euler(0,0,180);
            arm.localRotation = Quaternion.Slerp(upper,arm.localRotation,weight);
            elbow.localRotation = Quaternion.Slerp(lower,elbow.localRotation,weight);
            hand.localRotation = Quaternion.Slerp(hand.localRotation,palm,weight);
            for (int j=0;j<4;j++)
            {
                m_Fingers[1,j].localRotation = Quaternion.Slerp(m_Fingers[1,j].localRotation,Quaternion.Euler(0,0,(1.5f-j)*7),weight);
                m_Fingers[1,j].localScale = Vector3.Lerp(m_Fingers[1,j].localScale,Vector3.one,weight);
            }
        }

        /// <summary>Where the wrist goes with the goods, in the upper body's space.</summary>
        Vector3 MoodWrist(Vector3 waist)
        {
            float chest = .05f*m_Physique;
            var nose = new Vector3(.075f,1.31f,.2f+chest);
            var pocket = new Vector3(.1f,1.17f,.19f+chest+.045f*m_ItemPat);
            return Vector3.Lerp(Vector3.Lerp(waist,nose,m_ItemLift),pocket,m_ItemTuck);
        }
    }
}
