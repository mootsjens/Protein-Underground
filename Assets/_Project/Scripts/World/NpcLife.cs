using UnityEngine;

namespace ProteinUnderground.World
{
    public static class NpcLife
    {
        public static float LookAngle(Vector3 local) =>
            Mathf.Clamp(Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg,-55,55);

        public static bool Notices(Vector3 forward, Vector3 delta) =>
            delta.sqrMagnitude < 36 && Vector3.Dot(forward,delta.normalized) > .16f;

        public static bool Impressed(float muscle,float maxMuscle) =>
            maxMuscle > 0 && muscle >= maxMuscle*.7f;

        // Prefer a straight run. Try both shoulders and shorter exits in alleys.
        public static Vector3 EscapeOffset(Vector3 away,int attempt)
        {
            away.y = 0;
            if (away.sqrMagnitude < .01f) away = Vector3.forward;
            int i = attempt % 5;
            float yaw = ((i+1)/2)*(i%2==0 ? 40 : -40);
            return Quaternion.Euler(0,yaw,0)*away.normalized*(attempt < 5 ? 10 : 4);
        }
    }
}
