using NUnit.Framework;
using ProteinUnderground.Base;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class DecorTests
    {
        static PropertyArea Room() => new PropertyArea
        {
            Name = "Garage", Room = Rect.MinMaxRect(8.4f,-6.6f,21.6f,6.6f),
            Doors = new[] { Rect.MinMaxRect(8.4f,-4.2f,10.2f,4.2f) }
        };
        static readonly Footprint Frame = new Footprint(new Vector2(0,.045f),new Vector2(1.3f,.09f));
        static PlaceCheck Aim(PropertyArea area, Vector3 origin, Vector3 forward, float angle)
        {
            Assert.True(WallMountRules.Aim(area.Walls,new Ray(origin,forward),5,out var p,out var yaw));
            Assert.AreEqual(angle,yaw);
            return WallMountRules.Check(area,new Vector2(p.x,p.z),p.y,yaw,Frame,.9f);
        }

        [Test]
        public void AllFourWallsFaceIntoTheGarage()
        {
            var area = Room();
            Assert.AreEqual(PlaceCheck.Ok,Aim(area,new Vector3(15,2,-5),Vector3.back,0));
            Assert.AreEqual(PlaceCheck.Ok,Aim(area,new Vector3(15,2,5),Vector3.forward,180));
            Assert.AreEqual(PlaceCheck.Ok,Aim(area,new Vector3(20,2,0),Vector3.right,270));
            Assert.AreEqual(PlaceCheck.Ok,Aim(area,new Vector3(10,2,5.4f),Vector3.left,90));
        }

        [Test]
        public void RejectsGarageDoorsAndCorners()
        {
            Assert.AreEqual(PlaceCheck.BlocksDoor,Aim(Room(),new Vector3(10,2,0),Vector3.left,90));
            Assert.AreEqual(PlaceCheck.OutsideRoom,Aim(Room(),new Vector3(21.4f,2,4),Vector3.forward,180));
        }

        [Test]
        public void AimSnapsBothAxesAndKeepsTheBackingFlush()
        {
            var room = Room();
            var ray = new Ray(new Vector3(15.27f,1.67f,5),Vector3.forward);
            Assert.True(WallMountRules.Aim(room.Walls,ray,5,out var p,out _));
            Assert.That(p.x,Is.EqualTo(15.3f).Within(.001f));
            Assert.That(p.y,Is.EqualTo(1.7f).Within(.001f));
            Assert.That(p.z,Is.EqualTo(6.594f).Within(.001f));
        }

        [Test]
        public void RejectsFloatingReversedAndInvalidMounts()
        {
            var area = Room();
            PlaceCheck Check(float z,float y,float yaw) =>
                WallMountRules.Check(area,new Vector2(15,z),y,yaw,Frame,.9f);
            Assert.AreEqual(PlaceCheck.NeedsWall,Check(2,1,180));
            Assert.AreEqual(PlaceCheck.NeedsWall,Check(6.594f,1,0));
            Assert.AreEqual(PlaceCheck.WallHeight,Check(6.594f,.3f,180));
            Assert.AreEqual(PlaceCheck.WallHeight,Check(6.594f,4.5f,180));
            Assert.AreEqual(PlaceCheck.Invalid,Check(6.594f,float.NaN,180));
        }

        [Test]
        public void ShortFurnitureCanStandUnderArt()
        {
            Assert.False(WallMountRules.OverlapVertically(1.35f,.9f,0,1));
            Assert.True(WallMountRules.OverlapVertically(1.35f,.9f,0,1.8f));
            Assert.True(WallMountRules.OverlapVertically(1.35f,.9f,2,.7f));
        }

        [Test]
        public void OutOfReachAndOutsideRaysHaveNoAnchor()
        {
            var area = Room();
            Assert.False(WallMountRules.Aim(area.Walls,new Ray(new Vector3(15,2,0),Vector3.right),5,out _,out _));
            Assert.False(WallMountRules.Aim(area.Walls,new Ray(new Vector3(8,2,0),Vector3.right),5,out _,out _));
            Assert.False(WallMountRules.Aim(area.Walls,new Ray(new Vector3(15,2,0),Vector3.up),5,out _,out _));
        }

        [Test]
        public void ShopWallsRespectEntranceAndReservedGym()
        {
            var area = ModularBuilding.PlanRoom(new Vector3(-46.25f,0,19),"Hall",14,8.5f,15,true);
            Assert.AreEqual(PlaceCheck.BlocksDoor,Aim(area,new Vector3(-46,2,17),Vector3.forward,180));
            Assert.AreEqual(PlaceCheck.BlocksDoor,Aim(area,new Vector3(-52,2,1),Vector3.left,90));
            Assert.AreEqual(PlaceCheck.Ok,Aim(area,new Vector3(-52,2,8),Vector3.left,90));
        }

        [Test]
        public void HeightOnlyMoveChangesTheNetworkPose()
        {
            var low = new FurniturePose { Id = 118, X = 16, Z = 6.594f, Yaw = 180, MountY = 1.5f };
            var high = low;
            high.MountY = 2.1f;
            Assert.False(high.Equals(low));
        }
    }
}
