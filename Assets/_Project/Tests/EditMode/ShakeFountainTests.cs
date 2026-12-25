using NUnit.Framework;
using ProteinUnderground.Audio;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class ShakeFountainTests
    {
        [TestCase(false, 170000)]
        [TestCase(true, 30000)]
        public void TheShapeIsSoundAndNotTooHeavy(bool rough, int most)
        {
            var mesh = ShakeFountain.Build(rough);
            var points = mesh.vertices;
            var normals = mesh.normals;
            var triangles = mesh.triangles;
            Assert.LessOrEqual(triangles.Length / 3, most);
            Assert.AreEqual(points.Length, normals.Length);
            for (int i = 0; i < points.Length; i++)
            {
                Assert.IsTrue(float.IsFinite(points[i].sqrMagnitude), $"point {i}");
                Assert.AreEqual(1, normals[i].magnitude, .001f, $"normal {i}");
            }
            foreach (int i in triangles) Assert.Less(i, points.Length);
            // It stays inside its stone basin, apart from the straws and what runs over the edge.
            Assert.LessOrEqual(mesh.bounds.max.x, 3);
            Assert.Greater(mesh.bounds.min.y, .1f);
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void TheShaderIsThereForBuilds()
        {
            var paint = ShakeFountain.Paint();
            Assert.IsNotNull(paint, "BurrowsShake has to stay in Resources");
            Assert.IsTrue(paint.shader.isSupported);
            Object.DestroyImmediate(paint);
        }

        [Test]
        public void MilkshakeSoundsSofterThanWater()
        {
            float Loudness(float thick)
            {
                var synth = new AmbientSynth(42) { Water = 1, Thick = thick };
                var sound = new float[AmbientSynth.Rate * 2 * 6];
                synth.Render(sound);
                double sum = 0;
                for (int i = sound.Length / 2; i < sound.Length; i++)
                {
                    Assert.IsTrue(float.IsFinite(sound[i]));
                    Assert.LessOrEqual(Mathf.Abs(sound[i]), 1);
                    sum += sound[i] * sound[i];
                }
                return (float)sum;
            }
            float shake = Loudness(1);
            Assert.Greater(shake, 0);
            Assert.Less(shake, Loudness(0));
        }
    }
}
