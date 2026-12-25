using System.Collections.Generic;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Player
{
    public sealed partial class CharacterModel
    {
        internal Transform Bench, Chat, Glance;
        internal Vector3 SeatPoint, SeatFacing;
        /// <summary>1 while their own speech bubble is up, -1 while the other one is talking, 0 for a silent chat.</summary>
        internal int Turn;
        internal bool SecondSpeaker, Coffee, Stretching, Umbrella, Impressed;
        List<Object> lifeAssets;
        Transform cup, canopy;
        float gazeYaw, admiration, chatWeight, stretchWeight, sit;
        Vector3 lastSeat;

        void AnimateLife(float dt)
        {
            float time = Time.time + m_IdleOffset;
            if (Bench) lastSeat = SeatPoint;
            sit = Mathf.MoveTowards(sit,Bench ? 1 : 0,dt*2.6f);
            if (sit > 0)
            {
                var start = m_Rig.position;
                float weight = Mathf.SmoothStep(0,1,sit);
                for (int i=0;i<2;i++)
                {
                    float side = i*2-1;
                    void Bend(Transform joint,float pitch,float yaw=0) =>
                        joint.localRotation = Quaternion.Slerp(joint.localRotation,Quaternion.Euler(pitch,yaw,0),weight);
                    Bend(m_Legs[i],-80,side*8);
                    Bend(m_Knees[i],80);
                    Bend(m_Ankles[i],0);
                    Bend(m_Arms[i],-12,side*12);
                    Bend(m_Elbows[i],-63);
                }
                m_Rig.position = Vector3.Lerp(start,lastSeat - Vector3.up*(.31f*transform.lossyScale.y),weight);
            }
            float sip = Coffee ? Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.87f,Mathf.Sin(time*1.67f))) : 0;
            float target = Glance ? NpcLife.LookAngle(m_Rig.InverseTransformDirection(Glance.position-m_Rig.position)) : 0;
            if (Chat && Bench) target = NpcLife.LookAngle(m_Rig.InverseTransformDirection(Chat.position-m_Rig.position));
            gazeYaw = Mathf.MoveTowards(gazeYaw,target*(1-sip),dt*180);
            admiration = Mathf.MoveTowards(admiration,Glance && Impressed ? 1 : 0,dt*4);
            float talk = Turn > 0 ? .7f+.3f*Mathf.Sin(Time.time*5) : Turn < 0 ? -.5f : Mathf.Sin(Time.time*2.4f)*(SecondSpeaker ? -1 : 1);
            chatWeight = Mathf.MoveTowards(chatWeight,Chat ? 1 : 0,dt*4);
            float nod = Mathf.Sin(time*7);
            m_Head.localRotation *= Quaternion.Euler(admiration*(8*nod-4)+chatWeight*5*nod,
                gazeYaw,-admiration*10+chatWeight*talk*5);
            stretchWeight = Mathf.MoveTowards(stretchWeight,Stretching && m_Swing < .1f ? 1 : 0,dt*3);
            bool drinking = Coffee && !m_Reacting && m_PushUntil <= Time.time && gestureWeight <= 0;
            if (cup) cup.gameObject.SetActive(drinking);
            if (canopy) canopy.gameObject.SetActive(Umbrella);
            for (int i=0;i<2;i++)
            {
                m_Hands[i].localRotation = m_RestHands[i];
                if (ReplyTo || gestureWeight > 0) continue;
                float side = i*2-1;
                var arm = m_Arms[i];
                var elbow = m_Elbows[i];
                if (stretchWeight > 0)
                {
                    float raise = .5f+.5f*Mathf.Sin(time*3.14f);
                    arm.localRotation = Quaternion.Slerp(arm.localRotation,Quaternion.Euler(-12,0,side*(30+131*raise)),stretchWeight);
                    elbow.localRotation = Quaternion.Slerp(elbow.localRotation,Quaternion.Euler(-18,0,0),stretchWeight);
                }
                else if (chatWeight > 0)
                {
                    float speak = Mathf.Clamp01(talk*2);
                    arm.localRotation = Quaternion.Slerp(arm.localRotation,Quaternion.Euler(-12*speak,0,side*(9+15*speak)),chatWeight);
                    elbow.localRotation = Quaternion.Slerp(elbow.localRotation,Quaternion.Euler(-15-speak*(60+side*17*nod),0,0),chatWeight);
                }
            }
            if (Umbrella)
            {
                if (!canopy) canopy = BuildProp(true);
                Grip(0,new(-.27f,1.17f,.18f),canopy,0);
            }
            CarryCane();
            HoldLead();
            if (drinking)
            {
                if (!cup) cup = BuildProp(false);
                m_Head.localRotation *= Quaternion.Euler(-6*sip,0,0);
                Grip(1,Vector3.Lerp(new(.22f,1.1f,.23f),new(.032f,1.43f,.145f),sip),cup,-32*sip);
            }
        }

        void Grip(int i,Vector3 local,Transform prop,float pitch)
        {
            var arm = m_Arms[i];
            var hand = m_Hands[i];
            var frame = m_Rig.rotation;
            // Reach solves in unscaled bone lengths.
            var goal = arm.position + frame*(local-m_Rig.InverseTransformPoint(arm.position));
            Reach(arm,m_Elbows[i],hand,goal,frame*new Vector3(i==0 ? -.6f : .6f,-1,-.4f));
            hand.rotation = frame*Quaternion.Euler(-90+pitch,0,0);
            for (int j=0;j<4;j++) m_Fingers[i,j].localRotation = Quaternion.Euler(-80,0,0);
            prop.SetPositionAndRotation(hand.TransformPoint(i==0 ? .02f : -.032f,-.064f,0),frame*Quaternion.Euler(pitch,0,0));
        }

        Transform BuildProp(bool rain)
        {
            lifeAssets ??= new();
            var mesh = new FarmMesh(m_Rig,lifeAssets);
            const int dark = 0x302C3C, cream = 0xFFF1CD;
            if (rain)
            {
                int colour = ((int)m_IdleOffset%3) switch { 0 => 0xDE5555, 1 => 0x2A999D, _ => 0xE6A435 };
                var hub = new Vector3(.15f,1.04f,-.15f);
                mesh.Tube(dark,.014f,new(0,-.11f,0),Vector3.zero,hub,hub+Vector3.up*.055f);
                Vector3 Rim(int i,float radius) => hub + Quaternion.Euler(0,i*30,0)*Vector3.forward*radius
                    - Vector3.up*(.54f*radius*radius);
                for (int i=0;i<12;i++)
                {
                    for (int j=0;j<4;j++)
                    {
                        float r = .01f+j*.16f;
                        var a = Rim(i,r);
                        var b = Rim(i+1,r);
                        var c = Rim(i+1,r+.16f);
                        var d = Rim(i,r+.16f);
                        int paint = i%2==0 ? cream : colour;
                        mesh.Panel(a,b,c,d,paint);
                        mesh.Panel(d,c,b,a,paint);
                    }
                    mesh.Oval(Rim(i,.65f),Vector3.one*.017f,dark);
                }
            }
            else
            {
                mesh.Profile(cream,180,(-.064f,.032f,.032f,0),(.063f,.046f,.046f,0));
                mesh.Profile(0xAF5136,180,(-.04f,.037f,.037f,0),(.028f,.044f,.044f,0));
                mesh.Profile(dark,180,(.058f,.05f,.05f,0),(.073f,.05f,.05f,0),(.081f,.043f,.043f,0),(.081f,0,0,0));
            }
            var prop = mesh.Batch(rain ? "Striped umbrella" : "Takeaway coffee");
            mesh.Finish();
            return prop;
        }
    }
}
