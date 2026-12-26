using System;
using UnityEngine;

namespace ProteinUnderground.World
{
    public enum WeatherKind { Clear, Cloudy, Fog, Drizzle, Rain, Thunderstorm }

    // Pure function of the shared clock. Loading, sleeping and joining midway through
    // a shower give the same cloud cover and drying time without saving a random stream.
    public readonly struct Weather
    {
        public readonly float Cloud, Mist, Rain, Wind, Storm, Wet;
        public const int PeriodsPerDay = 6;
        public static int Period(double days) => (int)Math.Floor(days * PeriodsPerDay);

        static uint Mix(int seed)
        {
            unchecked
            {
                uint x = (uint)seed * 2654435761u + 374761393u;
                x = (x ^ (x >> 16)) * 2246822519u;
                return x ^ (x >> 13);
            }
        }

        public static WeatherKind Forecast(int period)
        {
            // A bright first morning and a first shower in the afternoon.
            if (period == 1 || period == 2) return WeatherKind.Clear;
            if (period == 3) return WeatherKind.Cloudy;
            if (period == 4) return WeatherKind.Rain;
            uint roll = Mix(period) % 100;
            if (period % PeriodsPerDay == 1 && roll < 36) return WeatherKind.Fog;
            if (roll < 40) return WeatherKind.Clear;
            if (roll < 67) return WeatherKind.Cloudy;
            if (roll < 80) return WeatherKind.Drizzle;
            if (roll < 95) return WeatherKind.Rain;
            return WeatherKind.Thunderstorm;
        }

        Weather(float cloud,float mist,float rain,float wind,float storm = 0, float wet = 0)
        {
            Cloud=cloud; Mist=mist; Rain=rain; Wind=wind; Storm=storm; Wet=wet;
        }

        public static Weather For(WeatherKind kind) => kind switch
        {
            WeatherKind.Cloudy => new(.68f,.08f,0,.43f),
            WeatherKind.Fog => new(.56f,1,0,.04f),
            WeatherKind.Drizzle => new(.79f,.22f,.29f,.32f,0,.52f),
            WeatherKind.Rain => new(.93f,.33f,.71f,.64f,0,.88f),
            WeatherKind.Thunderstorm => new(1,.46f,1,1,1,1),
            _ => new(0,0,0,.13f)
        };

        public static Weather At(double days)
        {
            int slot = Period(days);
            var a = For(Forecast(slot-1));
            var b = For(Forecast(slot));
            float elapsed = (float)(days*PeriodsPerDay-slot);
            float t = Mathf.SmoothStep(0,1,elapsed*7);
            float surface = Mathf.SmoothStep(0,1,elapsed*(a.Wet>b.Wet ? 2.3f : 4.5f));
            return new Weather(Mathf.Lerp(a.Cloud,b.Cloud,t),Mathf.Lerp(a.Mist,b.Mist,t),
                Mathf.Lerp(a.Rain,b.Rain,t),Mathf.Lerp(a.Wind,b.Wind,t),
                Mathf.Lerp(a.Storm,b.Storm,t),Mathf.Lerp(a.Wet,b.Wet,surface));
        }

        public static Weather Blend(in Weather a, in Weather b, float t) => new(Mathf.Lerp(a.Cloud,b.Cloud,t),Mathf.Lerp(a.Mist,b.Mist,t),
            Mathf.Lerp(a.Rain,b.Rain,t),Mathf.Lerp(a.Wind,b.Wind,t),Mathf.Lerp(a.Storm,b.Storm,t),Mathf.Lerp(a.Wet,b.Wet,t));

        // One soft sheet of lightning per interval, followed by a distant rumble.
        public static float Lightning(double seconds, out float thunder)
        {
            int interval = (int)Math.Floor(seconds/47);
            float age = (float)(seconds-interval*47.0) - (4 + Mix(interval)%30);
            float delay = 1.4f + (Mix(interval+91)%24)*.1f;
            thunder = Mathf.SmoothStep(0,1,(age-delay)*3) * Mathf.SmoothStep(1,0,(age-delay)/5);
            return Mathf.SmoothStep(0,1,age*9)*Mathf.SmoothStep(1,0,age/.78f);
        }

        public static string Outlook(int period)
        {
            var now = Forecast(period);
            for (int i=1; i<=PeriodsPerDay; i++)
            {
                var next = Forecast(period+i);
                if (next == now) continue;
                int hour = ((period+i)%PeriodsPerDay)*4;
                return $"{now} now   ·   {next} at {hour:00}:00";
            }
            return $"{now} for the next 24 hours";
        }
    }
}
