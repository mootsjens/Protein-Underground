using System;
using NUnit.Framework;
using ProteinUnderground.Audio;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class MotionTests
    {
        [TestCase(-69,-46,"Countryside","GB_Grass",MotionSound.Asphalt)]
        [TestCase(0,-35,"MainStreet","CT_Asphalt",MotionSound.Asphalt)]
        [TestCase(0,81,"Countryside","GB_Grass",MotionSound.Asphalt)]
        [TestCase(39,125,"Countryside","GB_Grass",MotionSound.Asphalt)]
        [TestCase(-87,3,"Countryside","GB_Grass",MotionSound.Grass)]
        [TestCase(-84,3,"Countryside","GB_Grass",MotionSound.Gravel)]
        [TestCase(88,25,"Countryside","GB_Grass",MotionSound.Gravel)]
        [TestCase(20,-142,"Floor","GB_Wood",MotionSound.Wood)]
        [TestCase(9,12,"TownFloor","GB_Pavement",MotionSound.Concrete)]
        public void PaintedAndPhysicalSurfaces(int x,int z,string floor,string material,MotionSound expected)
        {
            Assert.AreEqual(expected,Footing.Surface(new Vector3(x,0,z),floor,material));
        }

        [Test]
        public void PuddlesHaveDryGapsAndDisappearAsStreetsDry()
        {
            int count=0;
            for(int i=-100;i<=100;i++)
            {
                Vector3 p = new Vector3(1,.03f,i*.25f);
                Assert.Zero(Footing.Puddle(p,0));
                Assert.Zero(Footing.Puddle(p+Vector3.up,1));
                float wet = Footing.Puddle(p,1);
                Assert.LessOrEqual(Footing.Puddle(p,.6f),wet);
                if(wet>.5f) count++;
            }
            Assert.That(count,Is.InRange(5,190));
        }

        [Test]
        public void AllTakesHaveHeadroomAndSilentEndpoints()
        {
            foreach (MotionSound sound in Enum.GetValues(typeof(MotionSound)))
            {
                float[] previous = null;
                for(int variant=0;variant<3;variant++)
                {
                    var samples = MotionSynth.Bake(sound,variant);
                    Assert.Zero(samples[0]);
                    Assert.Zero(samples[samples.Length-1]);
                    if (previous!=null) Assert.IsFalse(previous.AsSpan().SequenceEqual(samples));
                    float peak=0;
                    foreach(float v in samples) peak=Math.Max(peak,Math.Abs(v));
                    Assert.That(peak,Is.InRange(.01f,.85f),sound.ToString());
                    previous=samples;
                }
            }
        }
    }
}
