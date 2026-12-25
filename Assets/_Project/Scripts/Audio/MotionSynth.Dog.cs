using System;

namespace ProteinUnderground.Audio
{
    // One bark, and a nose working its way along a pavement.
    public static partial class MotionSynth
    {
        static float[] BakeDog(MotionSound sound, int variant)
        {
            var random = new Random(911 + (int)sound*37 + variant);
            float tune = .93f+.14f*(float)random.NextDouble();
            var samples = new float[(int)(Rate*(sound == MotionSound.Bark ? .3f : .62f))];
            if (sound == MotionSound.Bark) Woof(samples,random,tune);
            else Snuffle(samples,random,tune);
            float peak = 0;
            foreach (float v in samples) peak = MathF.Max(peak,MathF.Abs(v));
            for (int i=0;i<samples.Length;i++)
                samples[i] *= .6f/peak*MathF.Min(1,i/70f)*MathF.Min(1,(samples.Length-i-1)/300f);
            return samples;
        }

        // The pitch jumps up and falls while the mouth opens and shuts: two moving resonances over a rough buzz.
        static void Woof(float[] samples, Random random, float tune)
        {
            float phase = 0, rough = 0;
            for (int i=0;i<samples.Length;i++)
            {
                float t = i/(float)Rate, x = t/.19f;
                float open = x < 1 ? MathF.Sin(MathF.PI*MathF.Pow(x,.6f)) : 0;
                float loud = MathF.Min(1,t*140)*(x < 1 ? open : 0)+.12f*MathF.Exp(-t*22);
                rough += .3f*(2*(float)random.NextDouble()-1-rough);
                float note = tune*(215+190*open)*(1+.05f*rough);
                phase += Tau*note/Rate;
                float low = 420+430*open, high = 1150+520*open, v = 0;
                for (int k=1;k<=12 && k*note < Rate*.45f;k++)
                {
                    float a = (k*note-low)/230, b = (k*note-high)/340;
                    v += (.12f/k+MathF.Exp(-a*a)+.55f*MathF.Exp(-b*b))*MathF.Sin(k*phase);
                }
                samples[i] = loud*(v*(1+.5f*rough)+.55f*rough);
            }
        }

        // Three or four quick breaths in through the nose, and one out.
        static void Snuffle(float[] samples, Random random, float tune)
        {
            int count = 3+random.Next(2);
            float band = 0, low = 0;
            for (int i=0;i<samples.Length;i++)
            {
                float t = i/(float)Rate, v = 0;
                for (int k=0;k<=count;k++)
                {
                    bool last = k == count;
                    float x = (t-k*.115f)/(last ? .13f : .075f);
                    if (x is < 0 or >= 1) continue;
                    v = MathF.Sin(MathF.PI*x)*(last ? .6f : .75f+.25f*(k%2));
                }
                float n = 2*(float)random.NextDouble()-1;
                band += .42f*tune*(n-band);
                low += .16f*(band-low);
                samples[i] = v*(band-low);
            }
        }
    }
}
