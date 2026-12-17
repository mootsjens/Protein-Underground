using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Player
{
    public sealed partial class CharacterModel
    {
        internal FarmBicycle Bicycle;
        bool cycling;

        bool CyclePose()
        {
            if (!Bicycle)
            {
                if (cycling)
                {
                    cycling=false;
                    ShowInMirror(false);
                    m_Rig.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                    for (int i=0;i<2;i++) m_Hands[i].localRotation=m_RestHands[i];
                }
                return false;
            }
            if (!cycling) ShowInMirror(true);
            cycling=true;
            var frame=Bicycle.transform;
            m_Rig.SetPositionAndRotation(frame.TransformPoint(new(0,.126f,-.14f)),frame.rotation);
            var bend=Quaternion.Euler(21,0,Mathf.Sin(Bicycle.Phase)*2);
            var waist=Vector3.up*.89f;
            m_UpperBody.SetLocalPositionAndRotation(waist-bend*waist,bend);
            m_Head.localRotation=Quaternion.Euler(-19,0,0);
            for(int i=0;i<2;i++)
            {
                int side=i*2-1;
                var ankle=Bicycle.Pedal(i)+frame.rotation*new Vector3(0,.105f,-.062f);
                Reach(m_Legs[i],m_Knees[i],m_Ankles[i],ankle,frame.forward);
                m_Ankles[i].rotation=frame.rotation;
                Reach(m_Arms[i],m_Elbows[i],m_Hands[i],Bicycle.Grip(side)+frame.rotation*new Vector3(0,.027f,-.041f),
                    frame.rotation*new Vector3(side*.42f,-1,-.3f));
                m_Hands[i].rotation=frame.rotation*Quaternion.Euler(-77,0,0)*Quaternion.Euler(0,180,0);
                for (int j=0;j<4;j++) m_Fingers[i,j].localRotation=Quaternion.Euler(-86,0,0);
            }
            return true;
        }

        // Project the bend direction onto the plane normal to the hip/ankle or shoulder/wrist line.
        static void Reach(Transform upper,Transform lower,Transform end,Vector3 goal,Vector3 pole)
        {
            float a=lower.localPosition.magnitude,b=end.localPosition.magnitude;
            var delta=goal-upper.position;
            float d=Mathf.Clamp(delta.magnitude,Mathf.Abs(a-b)+.001f,a+b-.001f);
            float along=(a*a-b*b+d*d)/(2*d);
            var axis=delta.normalized;
            var outward=Vector3.ProjectOnPlane(pole,axis).normalized;
            var joint=axis*along+outward*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            var across=Vector3.Cross(axis,outward);
            upper.rotation=Quaternion.LookRotation(Vector3.Cross(-joint,across),-joint)*Quaternion.FromToRotation(lower.localPosition,Vector3.down);
            lower.rotation=Quaternion.LookRotation(Vector3.Cross(joint-axis*d,across),joint-axis*d)*Quaternion.FromToRotation(end.localPosition,Vector3.down);
        }
    }
}
