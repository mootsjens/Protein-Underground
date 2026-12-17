using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class BicycleTests
    {
        [Test]
        public void ParkingIsPerPlayerAndOlderSavesStartWithoutABike()
        {
            var old = SaveRules.FromJson("{\"Version\":20,\"Players\":[{\"Name\":\"Jess\"}]}");
            Assert.AreEqual(Vector4.zero, old.Players[0].Bicycle);
            var spot = new Vector4(24.5f, .02f, -135, 390);
            old.Players.Add(new PlayerSave { Name = "Max", Bicycle = spot });
            var loaded = SaveRules.FromJson(SaveRules.ToJson(old));
            Assert.AreEqual(Vector4.zero, loaded.Players[0].Bicycle);
            Assert.AreEqual(spot, loaded.Players[1].Bicycle);
        }

        [Test]
        public void PedalsStayOppositeAndBarsTurnWithoutMovingTheCrank()
        {
            var bike = new GameObject().AddComponent<FarmBicycle>();
            try
            {
                bike.Rebuild();
                var center = (bike.Pedal(0)+bike.Pedal(1))*.5f;
                var grip = bike.Grip(1);
                for (int i=0;i<24;i++)
                {
                    bike.Pose(.23f,.5f,true);
                    Assert.Less(Vector3.Distance(center,(bike.Pedal(0)+bike.Pedal(1))*.5f),.0001f);
                    Assert.Greater(bike.Pedal(0).y,.15f);
                }
                Assert.Greater(Vector3.Distance(grip,bike.Grip(1)),.01f);
                var stopped = bike.Pedal(0);
                bike.Pose(0,0,false);
                Assert.AreEqual(stopped,bike.Pedal(0));
            }
            finally { Object.DestroyImmediate(bike.gameObject); }
        }
    }
}
