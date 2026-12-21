using System;

namespace ProteinUnderground.Audio
{
    public enum MotionSound { Asphalt, Grass, Gravel, Wood, Concrete, Splash, Cloth, Breath, Landing }

    // Short original mono samples. Bake once per variation, never synthesize on the mixer thread.
    public static class MotionSynth
    {
        public const int Rate = 24000;
        const float Tau = MathF.PI*2;

        public static float[] Bake(MotionSound sound, int variant)
        {
            var random = new Random(701 + (int)sound*37 + variant);
            float Rand() => (float)random.NextDouble();
            float length = sound == MotionSound.Breath ? 1.18f : sound == MotionSound.Landing ? .46f : .34f;
            var samples = new float[(int)(Rate*length)];
            float body = 0, mid = 0, air = 0, slow = 0;
            float tune = .93f+.14f*Rand(), delay = .068f+.04f*Rand();
            float grit = 0, bubble = 0, pitch = 0, phase = 0;
            for (int i=0;i<samples.Length;i++)
            {
                float t = i/(float)Rate;
                float n = 2*Rand()-1;
                air += .61f*(n-air);
                mid += .21f*(n-mid);
                body += .063f*(mid-body);
                slow += .021f*(body-slow);
                float low = body-slow, high = air-mid;
                float heel = MathF.Exp(-t*36);
                float toe = MathF.Exp(-MathF.Abs(t-delay)*59);
                float weight = heel+.6f*toe;
                float sole = (.42f*slow+.21f*low)*weight
                    + .084f*MathF.Sin(Tau*t*tune*(106-188*t))*heel
                    + .037f*MathF.Sin(Tau*t*tune*83)*toe;
                float v;
                switch (sound)
                {
                    case MotionSound.Breath:
                        // Two different resonances, with a pause between inhaling and exhaling.
                        float inhale = MathF.Sin(MathF.PI*MathF.Min(1,t/.42f));
                        float exhale = MathF.Sin(MathF.PI*MathF.Max(0,(t-.49f)/.69f));
                        v = (mid-body)*inhale*inhale*.2f + (body+.18f*low)*exhale*exhale*.56f;
                        break;
                    case MotionSound.Cloth:
                        v = (mid-body+.17f*high)*(.5f-.5f*MathF.Cos(Tau*t/length))*(.14f+.065f*MathF.Sin(t*53));
                        break;
                    case MotionSound.Splash:
                        if (Rand()<.004f)
                        {
                            pitch = 385+Rand()*1350;
                            bubble = Rand()*.14f;
                            phase = 0;
                        }
                        phase += pitch*Tau/Rate;
                        pitch *= 1.0006f;
                        bubble *= .997f;
                        v = (mid*.18f+high*.056f+MathF.Sin(phase)*bubble)*(1-heel)*MathF.Exp(-9*t)*1.8f;
                        break;
                    case MotionSound.Wood:
                        v = sole + (.061f*MathF.Sin(Tau*t*tune*163)+.029f*MathF.Sin(Tau*t*tune*346))
                            *MathF.Exp(-t*21) + mid*.085f*weight;
                        break;
                    case MotionSound.Grass:
                    case MotionSound.Gravel:
                        bool stones = sound == MotionSound.Gravel;
                        if (Rand() < (stones ? .004f : .012f)) grit = Rand();
                        grit *= stones ? .955f : .987f;
                        v = sole*.67f + (stones ? high*.31f+.30f*mid : mid*.24f+.08f*high)*(.12f+grit)
                            *MathF.Exp(-7*t)*(.46f+toe);
                        break;
                    case MotionSound.Landing:
                        v = (slow*1.1f+low*.31f+.073f*MathF.Sin(Tau*t*tune*(91-74*t)))*MathF.Exp(-14*t);
                        break;
                    case MotionSound.Asphalt:
                        v = sole + (high*.039f+mid*.086f)*(weight+.15f*MathF.Exp(-11*t));
                        break;
                    default:
                        v = sole + mid*.118f*weight+.032f*MathF.Sin(Tau*t*tune*229)*MathF.Exp(-43*t);
                        break;
                }
                samples[i] = v*MathF.Min(1,t*165)*MathF.Min(1,(samples.Length-i-1)/220f);
            }
            return samples;
        }
    }
}
