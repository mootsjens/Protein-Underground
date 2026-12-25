using ProteinUnderground.Audio;
using UnityEngine;

namespace ProteinUnderground.World
{
    public static class Footing
    {
        // Generated streets and paths sit on shared ground colliders. Use the painted
        // footprints from WillowGreen, MapleHeights and CrownPark for those strips.
        public static MotionSound Surface(Vector3 point, string floor, string material)
        {
            if (SewerRules.Below(point)) return MotionSound.Concrete;
            float x = point.x, z = point.z;
            if (material.Contains("Wood") || floor.Contains("Plank") || floor.Contains("Floorboard")
                || (x > 15 && x < 25 && z > -146 && z < -138)) return MotionSound.Wood;
            if (floor == "DirtRoad" || material.Contains("Gravel") || floor == "Gravel") return MotionSound.Gravel;
            if (floor == "MainStreet" || floor.StartsWith("CrossStreet_") || material.Contains("GB_Road"))
                return MotionSound.Asphalt;
            if (floor == "Floor" || material.Contains("Pavement")) return MotionSound.Concrete;
            if (x < -64 && Mathf.Abs(z) < 64)
            {
                if (Mathf.Abs(x+69)<4 && Mathf.Abs(z)<58) return MotionSound.Asphalt;
                if (Mathf.Abs(x+84)<1.5f || Mathf.Abs(Mathf.Abs(z)-6)<1 || Mathf.Abs(z)<1.3f)
                    return MotionSound.Gravel;
                if (x < -75.5f) return MotionSound.Grass;
                return MotionSound.Concrete;
            }
            if (z >= 64 && z < 128 && Mathf.Abs(x)<8)
                return Mathf.Abs(x)<5 && z<116 ? MotionSound.Asphalt : MotionSound.Concrete;
            if (Ministry.Covers(point)) return Ministry.OnGrass(point) ? MotionSound.Grass : MotionSound.Concrete;
            if (x>=26 && x<77 && Mathf.Abs(z-125)<4) return MotionSound.Asphalt;
            if (x>65 && x<96 && z>5 && z<75) return MotionSound.Gravel;
            if (x > 84 && z >= 75 && z < 151 && (x > 97 || z < 99)) return MotionSound.Gravel; // the rail tunnel
            if (floor == "Countryside" || material.Contains("Grass")) return MotionSound.Grass;
            return MotionSound.Concrete;
        }

        // Match BurrowsRain.shader's world-space puddle mask at the point of contact.
        static float Frac(float value) => value-Mathf.Floor(value);
        static float Hash(float x,float z)
        {
            float a=Frac(x*.1031f), b=Frac(z*.103f), c=Frac(x*.0973f);
            float d=a*(b+33.33f)+b*(c+33.33f)+c*(a+33.33f);
            return Frac(((a+d)+(b+d))*(c+d));
        }

        static float Noise(float x,float z)
        {
            float u=Mathf.Floor(x),v=Mathf.Floor(z);
            float t=Mathf.SmoothStep(0,1,x-u);
            return Mathf.Lerp(Mathf.Lerp(Hash(u,v),Hash(u+1,v),t),
                Mathf.Lerp(Hash(u,v+1),Hash(u+1,v+1),t),Mathf.SmoothStep(0,1,z-v));
        }

        public static float Puddle(Vector3 p, float wet)
        {
            if (wet<=0 || Mathf.Abs(p.y)>=.13f) return 0;
            float mask = Noise(p.x*.69f,p.z*.69f)*.76f + Noise(p.x*2.4f,p.z*2.4f)*.24f;
            return wet*Mathf.InverseLerp(.71f,.76f,mask+wet*.17f);
        }
    }
}
