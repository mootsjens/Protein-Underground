using NUnit.Framework;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class NpcLifeTests
    {
        [Test]
        public void GlancesStayInFrontAndWithinNeckRange()
        {
            Assert.IsTrue(NpcLife.Notices(Vector3.forward,new Vector3(2,0,1)));
            Assert.IsFalse(NpcLife.Notices(Vector3.forward,Vector3.back));
            Assert.IsFalse(NpcLife.Notices(Vector3.forward,Vector3.forward*7));
            Assert.IsFalse(NpcLife.Notices(Vector3.forward,Vector3.zero));
            Assert.AreEqual(55,NpcLife.LookAngle(Vector3.right));
            Assert.AreEqual(-55,NpcLife.LookAngle(Vector3.left));
            Assert.AreEqual(45,NpcLife.LookAngle(Vector3.forward+Vector3.right),.01f);
        }

        [TestCase(0,100,false)]
        [TestCase(69,100,false)]
        [TestCase(70,100,true)]
        [TestCase(130,100,true)]
        [TestCase(80,200,false)]
        public void AdmirationTracksConfiguredStrength(float muscle,float cap,bool expected)
        {
            Assert.AreEqual(expected,NpcLife.Impressed(muscle,cap));
        }

        [Test]
        public void EscapeTriesBothSidesAndShorterRoutesWithoutRunningTowardThreat()
        {
            var away = new Vector3(3,1,-2);
            for (int i=0;i<10;i++)
            {
                var offset = NpcLife.EscapeOffset(away,i);
                Assert.Greater(Vector3.Dot(offset,away),0);
                Assert.AreEqual(i<5 ? 10 : 4,offset.magnitude,.001f);
                Assert.AreEqual(0,offset.y,.001f);
            }
            Assert.Less(NpcLife.EscapeOffset(Vector3.forward,1).x,0);
            Assert.Greater(NpcLife.EscapeOffset(Vector3.forward,2).x,0);
            Assert.Greater(NpcLife.EscapeOffset(Vector3.zero,0).magnitude,0);
        }
    }
}
