using System;

namespace ProteinUnderground.Audio
{
    // A continuous stereo stream. Only the audio thread advances the filters, voices and clock.
    // The main thread supplies target gains. No Unity calls or allocations in the PCM callback.
    public sealed class AmbientSynth
    {
        public const int Rate = 24000;
        const float Step = 1f / Rate;
        const float Tau = 2 * MathF.PI;
        public volatile float Day, Green, Yard, Water, Pan, Shelter;
        public volatile float Rain, Wind, Thunder;
        /// <summary>How thick the fountain is: 0 for water, 1 for milkshake.</summary>
        public volatile float Thick;
        float rain, windLevel, thunder, rumble, bass;
        float day, green, yard, water, pan, shelter;
        readonly Random random;
        uint noise;
        int tick;
        float breeze, gust, gustTime, flutter, flutterTarget;
        float passTime, passLength, direction, engine, motor;
        float birdTime, noteLength, birdPitch, sweep, birdPhase, birdPan, trill;
        int notes;
        float cricketTime, cricketPitch, cricketPhase, cricketPan;
        int pulses;
        float dropTime, dropPhase, dropPitch, dropGain, thick;
        Channel left, right;

        public AmbientSynth(int seed)
        {
            random = new Random(seed);
            noise = (uint)random.Next() | 1u;
            birdTime = -Range(2,6);
            cricketTime = -Range(4,7);
            passTime = -Range(5,16);
        }

        float Range(float a, float b) => a + (b-a)*(float)random.NextDouble();

        float Noise()
        {
            noise ^= noise << 13;
            noise ^= noise >> 17;
            noise ^= noise << 5;
            return unchecked((int)noise) * (1f / 2147483648f);
        }

        static float Tone(ref float phase, float hz)
        {
            phase += Tau*Step*hz;
            if (phase >= Tau) phase -= Tau;
            return MathF.Sin(phase);
        }

        // Control rate is 375 Hz. Slow, irregular swells keep the trees from pulsing in time with the music.
        void UpdateWeather()
        {
            day += (Day-day)*.002f;
            rain += (Rain-rain)*.009f;
            windLevel += (Wind-windLevel)*.004f;
            thunder += (Thunder-thunder)*.028f;
            green += (Green-green)*.003f;
            yard += (Yard-yard)*.003f;
            water += (Water-water)*.004f;
            pan += (Pan-pan)*.024f;
            thick += (Thick-thick)*.004f;
            shelter += (Shelter-shelter)*.006f;
            gustTime -= 64*Step;
            if (gustTime <= 0)
            {
                gust = Range(.08f,1);
                gustTime = Range(1.2f,5.6f);
            }
            if ((tick & 1023) == 1) flutterTarget = Range(.15f,1);
            breeze += (gust-breeze)*.002f;
            flutter += (flutterTarget-flutter)*.032f;
        }

        float Bird()
        {
            birdTime += Step;
            if (birdTime < 0) return 0;
            if (birdTime >= noteLength || notes == 0)
            {
                if (notes == 0)
                {
                    notes = random.Next(2,6);
                    birdPan = Range(-.73f,.73f);
                    birdPitch = Range(1550,2820);
                    trill = Range(18,36);
                }
                else if (--notes == 0)
                {
                    birdTime = -Range(9,24)*(1.25f-.65f*green);
                    return 0;
                }
                noteLength = Range(.083f,.24f);
                sweep = Range(-800,570);
                birdTime = -Range(.04f,.18f);
                return 0;
            }
            float t = birdTime/noteLength;
            float pitch = birdPitch + sweep*t + 420*t*(1-t) + 66*MathF.Sin(Tau*trill*birdTime);
            float envelope = MathF.Sin(MathF.PI*t);
            float voice = Tone(ref birdPhase,pitch) + .08f*MathF.Sin(2*birdPhase);
            return voice*envelope*envelope*day*(.014f+.024f*green);
        }

        float Crickets()
        {
            cricketTime += Step;
            if (cricketTime < 0) return 0;
            if (cricketTime >= .19f || pulses == 0)
            {
                if (pulses == 0)
                {
                    pulses = random.Next(2,6);
                    cricketPitch = Range(3180,4310);
                    cricketPan = Range(-.8f,.8f);
                }
                else if (--pulses == 0)
                {
                    cricketTime = -Range(2.2f,8.6f);
                    return 0;
                }
                cricketTime = -Range(.16f,.4f);
                return 0;
            }
            float pulse = MathF.Sin(MathF.PI*cricketTime*26);
            float envelope = MathF.Sin(MathF.PI*cricketTime/.19f);
            return Tone(ref cricketPhase,cricketPitch + 35*pulse)*pulse*pulse*envelope
                * (1-day)*(.005f+.007f*green);
        }

        // Tiny bubbles ring briefly at different pitches under the continuous splash. In milkshake they are big, slow and low.
        float Fountain()
        {
            if (water < .001f) return 0;
            dropTime += Step*(1-.72f*thick);
            if (dropTime > .042f || dropPitch == 0)
            {
                dropPitch = Range(480,1900);
                dropGain = Range(.004f,.022f);
                dropTime = -Range(.006f,.14f);
                dropPhase = 0;
            }
            if (dropTime < 0) return 0;
            float decay = 1-dropTime/.042f;
            return water*dropGain*decay*decay*(1+.6f*thick)*Tone(ref dropPhase,dropPitch*(1-.8f*thick)*(1+dropTime*(4+14*thick)));
        }

        struct Channel
        {
            float low, air, leaves, spray, road, room, canopy;
            float impact, roof;

            public float Shower(float n, float amount, float inside)
            {
                // A soft wash underneath individual, fast-decaying taps on the roof.
                impact *= .977f;
                if (n > .9993f) impact += (n-.9993f)*125;
                roof += .091f*(n-roof);
                return amount*(roof*(.105f-.035f*inside) + (n-roof)*(.021f-.018f*inside)
                    + impact*n*(.48f+.21f*inside));
            }
            public float Render(float n, float splash, float wind, float rustle, float traffic, float fountain, float indoor)
            {
                low += .012f*(n-low);
                air += .072f*(n-air);
                leaves += .29f*(n-leaves);
                road += .14f*(air-road);
                spray += .53f*(splash-spray);
                room += .026f*(splash-room);
                canopy += .35f*((air-low)*wind + (leaves-air)*rustle - canopy);
                return low*.1f + canopy + (road-low)*traffic + (spray-room)*fountain + room*indoor*.046f;
            }
        }

        public void Render(float[] stereo)
        {
            for (int i=0; i+1<stereo.Length; i+=2)
            {
                if ((tick++ & 63) == 0) UpdateWeather();
                passTime += Step;
                if (passTime >= passLength)
                {
                    passTime = -Range(13,39);
                    passLength = Range(6,12);
                    direction = random.Next(2)==0 ? -1 : 1;
                }
                float t = passTime > 0 ? passTime/passLength : 0;
                float pass = 4*t*(1-t);
                pass = pass*pass*pass*(1-green*.84f)*(.28f+.72f*day);
                float position = direction*(t-.5f)*1.35f;
                float distant = Tone(ref engine,118-32*t)*pass*.009f;
                float machine = Tone(ref motor,76+breeze*2);
                float machinery = yard*(machine+.38f*MathF.Sin(2*motor))*(.004f+.006f*breeze);
                float bird = Bird(), insects = Crickets(), bubbles = Fountain();
                float wind = (.054f+.051f*breeze)*(.73f+.27f*day) + windLevel*breeze*.079f;
                bird *= 1-rain;
                insects *= 1-rain;
                rumble += .032f*(Noise()-rumble);
                bass += .026f*(rumble-bass);
                float roll = bass*thunder*.69f*(1-.45f*shelter);
                float rustle = (.009f+green*.043f)*breeze*(.44f+flutter);
                float outside = 1-.85f*shelter;
                float wash = water*(.023f+.011f*flutter)*(1-.7f*thick);
                float l = left.Render(Noise(),Noise(),wind,rustle,.22f*pass*(1-position),wash*(1-pan),shelter);
                float r = right.Render(Noise(),Noise(),wind,rustle,.22f*pass*(1+position),wash*(1+pan),shelter);
                stereo[i] = left.Shower(Noise(),rain,shelter) + roll + outside*(l + bubbles*(1-pan) + bird*(1-birdPan) + insects*(1-cricketPan)) + (machinery+distant*(1-position))*(1-.65f*shelter);
                stereo[i+1] = right.Shower(Noise(),rain,shelter) + roll + outside*(r + bubbles*(1+pan) + bird*(1+birdPan) + insects*(1+cricketPan)) + (machinery+distant*(1+position))*(1-.65f*shelter);
            }
        }
    }
}
