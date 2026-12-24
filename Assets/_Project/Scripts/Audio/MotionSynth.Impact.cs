using System;

namespace ProteinUnderground.Audio
{
    // Bodies hitting bodies, bodies hitting the road, and food meeting teeth.
    public static partial class MotionSynth
    {
        static float[] BakeImpact(MotionSound sound, int variant)
        {
            var random = new Random(701 + (int)sound*37 + variant);
            float length = sound switch
            {
                MotionSound.Blow => .32f,
                MotionSound.Slam => .62f,
                MotionSound.Gulp => .42f,
                _ => .56f
            };
            var samples = new float[(int)(Rate*length)];
            float tune = .94f+.12f*(float)random.NextDouble();
            if (sound == MotionSound.Crunch) Chew(samples,random,tune);
            else if (sound == MotionSound.Gulp) Swallow(samples,random,tune);
            else
            {
                bool road = sound == MotionSound.Slam;
                Thump(samples,random,0,tune,road ? 1 : .8f,road ? 11 : 19);
                // A heavy body doesn't stay down at once: hips first, then the shoulders.
                if (road) Thump(samples,random,.115f+.02f*(float)random.NextDouble(),tune*1.16f,.42f,17);
            }
            float peak = 0;
            foreach (float v in samples) peak = MathF.Max(peak,MathF.Abs(v));
            for (int i=0;i<samples.Length;i++)
                samples[i] *= .6f/peak*MathF.Min(1,i/70f)*MathF.Min(1,(samples.Length-i-1)/300f);
            return samples;
        }

        // A falling low note, a body around 200 Hz that laptop speakers can still play, and a dull slap of cloth.
        static void Thump(float[] samples, Random random, float at, float tune, float level, float decay)
        {
            float phase = 0, soft = 0, dull = 0;
            for (int i=(int)(at*Rate);i<samples.Length;i++)
            {
                float t = i/(float)Rate-at;
                phase += Tau*tune*(52+78*MathF.Exp(-t*26))/Rate;
                soft += .2f*(2*(float)random.NextDouble()-1-soft);
                dull += .2f*(soft-dull);
                float low = MathF.Sin(phase)*MathF.Exp(-t*decay);
                float body = (.8f*MathF.Sin(Tau*t*tune*204)+.5f*MathF.Sin(Tau*t*tune*331)+.2f*MathF.Sin(Tau*t*tune*487))
                    *MathF.Exp(-t*25);
                float slap = 1.5f*dull*MathF.Exp(-t*38)+.35f*dull*MathF.Exp(-t*9);
                samples[i] += level*MathF.Min(1,t*500)*(low+body+slap);
            }
        }

        // Two or three bites. Each is a burst of little cracks that thins out, over the mush in between.
        static void Chew(float[] samples, Random random, float tune)
        {
            float Rand() => (float)random.NextDouble();
            int bites = 2+random.Next(2);
            float at = 0;
            for (int bite=0;bite<bites;bite++)
            {
                float level = 1-.24f*bite, soft = 0, dull = 0;
                int first = (int)(at*Rate);
                for (int i=first;i<samples.Length;i++)
                {
                    float t = (i-first)/(float)Rate;
                    soft += .34f*(2*Rand()-1-soft);
                    dull += .3f*(soft-dull);
                    samples[i] += level*.5f*dull*MathF.Min(1,t*300)*MathF.Exp(-t*27);
                }
                int cracks = 15-3*bite;
                for (int k=0;k<cracks;k++)
                {
                    float when = at+.085f*MathF.Pow(Rand(),1.6f), loud = level*(.15f+.4f*Rand()*Rand());
                    float note = tune*(620+1500*Rand()), ring = 170+240*Rand();
                    int start = (int)(when*Rate);
                    for (int i=start;i<samples.Length && i<start+Rate/25;i++)
                    {
                        float t = (i-start)/(float)Rate;
                        samples[i] += loud*MathF.Min(1,t*2500)*MathF.Sin(Tau*note*t)*MathF.Exp(-t*ring);
                    }
                }
                at += .165f+.03f*Rand();
            }
        }

        // The throat closes on a mouthful, and opens again.
        static void Swallow(float[] samples, Random random, float tune)
        {
            float phase = 0, soft = 0;
            for (int i=0;i<samples.Length;i++)
            {
                float t = i/(float)Rate, v = 0;
                soft += .12f*(2*(float)random.NextDouble()-1-soft);
                for (int k=0;k<2;k++)
                {
                    float x = (t-k*.19f)/.13f;
                    if (x < 0 || x >= 1) continue;
                    phase += Tau*tune*(330-60*k-190*MathF.Sin(MathF.PI*MathF.Min(1,x*1.25f)))/Rate;
                    float open = MathF.Sin(MathF.PI*x);
                    v = open*open*(1-.25f*k)*(MathF.Sin(phase)+.3f*MathF.Sin(2*phase)+.5f*soft);
                }
                samples[i] = v;
            }
        }
    }
}
