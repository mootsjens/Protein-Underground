using System;

namespace ProteinUnderground.Audio
{
    public enum MotionSound { Asphalt, Grass, Gravel, Wood, Concrete, Splash, Cloth, Breath, Landing, Quack, Cluck, Crow, Blow, Slam, Crunch, Gulp, Bark, Sniff }

    // Short original mono samples. Bake once per variation, never synthesize on the mixer thread.
    public static partial class MotionSynth
    {
        public const int Rate = 24000;
        const float Tau = MathF.PI*2;

        public static float[] Bake(MotionSound sound, int variant)
        {
            if (sound >= MotionSound.Bark) return BakeDog(sound, variant);
            if (sound >= MotionSound.Blow) return BakeImpact(sound, variant);
            var random = new Random(701 + (int)sound*37 + variant);
            float Rand() => (float)random.NextDouble();
            float length = sound == MotionSound.Breath ? 1.18f : sound == MotionSound.Landing ? .46f :
                sound == MotionSound.Crow ? 1.75f : sound == MotionSound.Quack ? .5f : .34f;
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
                    case MotionSound.Quack:
                    case MotionSound.Cluck:
                    case MotionSound.Crow:
                        v = Bird(sound,t,variant,tune,ref phase)*(1+.35f*mid);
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

        // Every syllable is a buzzy tone sliding in pitch, coloured by a fixed "beak" resonance.
        static float Bird(MotionSound sound, float t, int variant, float tune, ref float phase)
        {
            float note = 0, loud = 0, beak = 1250;
            void Say(float start, float length, float from, float to, float level)
            {
                float x = (t-start)/length;
                if (x < 0 || x >= 1) return;
                note = from+(to-from)*x;
                loud = level*MathF.Min(1,x*7)*MathF.Min(1,(1-x)*3.2f);
            }
            if (sound == MotionSound.Quack)
            {
                Say(0,.2f,330,225,1);
                if (variant > 0) Say(.24f,.17f,300,205,.75f);
            }
            else if (sound == MotionSound.Cluck)
            {
                beak = 950;
                Say(0,.07f,390,290,.8f);
                Say(.12f,variant == 2 ? .17f : .08f,variant == 2 ? 430 : 400,variant == 2 ? 610 : 300,1);
                if (variant == 1) Say(.24f,.08f,380,280,.7f);
            }
            else
            {
                beak = 1900;
                Say(0,.17f,520,690,.8f);
                Say(.2f,.13f,700,640,.75f);
                Say(.36f,.24f,700,900,.95f);
                Say(.63f,.42f,940,900,1);
                Say(1.05f,.6f,900,430,.85f);
            }
            if (loud <= 0) return 0;
            note *= tune;
            phase += Tau*note/Rate;
            float v = 0, total = 0;
            for (int k=1; k<=9 && k*note < Rate*.45f; k++)
            {
                float near = (k*note-beak)/(beak*.42f);
                float weight = .16f/k+MathF.Exp(-near*near);
                v += weight*MathF.Sin(k*phase);
                total += weight;
            }
            return .62f*loud*v/total;
        }
    }
}
