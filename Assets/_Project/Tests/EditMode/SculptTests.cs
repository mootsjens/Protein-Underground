using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Player;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class SculptTests
    {
        static Sculpt TwoMuscles() => new Sculpt().Limb(new(0,-.05f,0),new(0,.05f,0),.03f,.02f,0)
            .Belly(new(.03f,0,0),new(.02f,.04f,.02f),.006f);

        [Test]
        public void WrappedSkinIsClosedLiesOnTheSurfaceAndFacesOutward()
        {
            var body=TwoMuscles();
            var points=new List<Vector3>();
            var triangles=new List<int>();
            body.Wrap(new(-.06f,-.1f,-.06f),new(.08f,.1f,.06f),.004f,points,triangles);
            Assert.Greater(points.Count,200);
            foreach (var p in points) Assert.AreEqual(0,body.Distance(p),.0008f);
            var edges=new Dictionary<(int,int),int>();
            int outward=0;
            for (int i=0;i<triangles.Count;i+=3)
            {
                Vector3 a=points[triangles[i]],b=points[triangles[i+1]],c=points[triangles[i+2]];
                if (Vector3.Dot(Vector3.Cross(b-a,c-a),body.Normal((a+b+c)/3))>=0) outward++;
                for (int j=0;j<3;j++)
                {
                    int from=triangles[i+j],to=triangles[i+(j+1)%3];
                    edges[(from,to)]=edges.TryGetValue((from,to),out var n) ? n+1 : 1;
                }
            }
            Assert.Greater(outward,triangles.Count/3*.97f);
            foreach (var (edge,count) in edges)
            {
                Assert.IsTrue(edges.TryGetValue((edge.Item2,edge.Item1),out var back));
                Assert.AreEqual(count,back);
            }
        }

        [Test]
        public void RaysStopAtTheSkin()
        {
            var body=TwoMuscles();
            for (int i=0;i<12;i++)
            {
                var way=Quaternion.Euler(0,i*30,0)*Vector3.forward;
                Assert.AreEqual(0,body.Distance(body.Surface(Vector3.zero,way,.1f)),.002f);
            }
        }

        [Test]
        public void ACreaseIsDarkerThanAnOpenMuscle()
        {
            var body=TwoMuscles();
            var open=body.Surface(Vector3.zero,Vector3.left,.1f);
            var crease=body.Surface(Vector3.zero,new Vector3(.45f,0,1).normalized,.1f);
            Assert.Less(body.Openness(crease,body.Normal(crease),.02f),body.Openness(open,body.Normal(open),.02f));
        }
    }
}
