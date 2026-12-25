using System;
using System.Collections.Generic;
using ProteinUnderground.Base;
using UnityEngine;

namespace ProteinUnderground.Audio
{
    public partial class GameAudio
    {
        readonly Dictionary<(DoorStyle,bool),SoundBank.Entry> m_DoorSounds = new();

        internal void DoorMotion(DoorStyle style, Vector3 point, bool opening)
        {
            if (!m_Bank || !Camera.main || (Camera.main.transform.position-point).sqrMagnitude > 400) return;
            if (style == DoorStyle.Automatic) style = DoorStyle.Sliding;
            if (!m_DoorSounds.TryGetValue((style,opening),out var entry))
            {
                if (!BakedSounds.TryGet((style,opening),out var samples)) return;
                var clip = AudioClip.Create(style+" door",samples.Length,1,SoundSynth.SampleRate,false);
                clip.SetData(samples,0);
                entry = new SoundBank.Entry { Clip = clip, Volume = .48f, PitchJitter = .025f };
                m_DoorSounds[(style,opening)] = entry;
            }
            PlayClip(entry,point,1f);
        }

        void ReleaseDoorSounds()
        {
            foreach (var sound in m_DoorSounds.Values) if (sound.Clip) Destroy(sound.Clip);
            m_DoorSounds.Clear();
        }
    }

    public static class DoorSound
    {
        public static float[] Generate(DoorStyle style,bool opening)
        {
            bool roller = style == DoorStyle.Shutter;
            bool hinge = style == DoorStyle.Hinged;
            double length = roller ? 1.1 : hinge ? .53 : .42;
            const int rate = SoundSynth.SampleRate;
            var data = new float[(int)((length+.15)*rate)];
            var random = new System.Random(972);
            double phase=0, low=0, grain=0;
            for (int i=0;i<data.Length;i++)
            {
                double t=(double)i/rate;
                double speed=Math.Sin(Math.PI*Math.Min(t/length,1));
                double noise=random.NextDouble()*2-1;
                low += .041*(noise-low);
                grain += .27*(noise-grain);
                phase += 2*Math.PI*(hinge ? 290+90*speed+7*Math.Sin(37*t) : 76+31*speed)/rate;
                double slide = hinge ? .06*Math.Sin(phase)*(1+.55*Math.Sin(66*t))+.11*low :
                    roller ? .12*Math.Sin(phase)+(.46*low+.22*grain)*(.8+.6*Math.Cos(113*t)) :
                    .28*low+.10*(grain-low)+.024*Math.Sin(phase);
                double impact = t-(opening ? .006 : length-.035);
                double latch = impact < 0 ? 0 : Math.Exp(-impact*32) *
                    (.38*Math.Sin(impact*(roller ? 474 : 716))+.26*grain+.16*Math.Sin(impact*2340));
                data[i] = (float)((slide*speed+latch)*Math.Min(1,(data.Length-i)/220.0));
            }
            SoundSynth.Normalize(data,.64f);
            return data;
        }
    }
}
