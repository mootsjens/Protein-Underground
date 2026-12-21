using NUnit.Framework;
using ProteinUnderground.Base;
using ProteinUnderground.Days;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>0.1.16: where furniture may stand.</summary>
    public class FurnitureTests
    {
        static readonly Rect k_Room = Rect.MinMaxRect(8.4f, -6.6f, 21.6f, 6.6f);
        static readonly Rect[] k_Doors = { Rect.MinMaxRect(8.4f, -4.2f, 10.2f, 4.2f) };
        static readonly Footprint k_Bench = new Footprint(Vector2.zero, new Vector2(1f, 2f));

        [Test]
        public void Snapping_UsesTheGrid_AndKeepsTheYawInOneTurn()
        {
            Assert.That(FurnitureRules.SnapPosition(new Vector2(1.13f, -2.38f), 0.25f), Is.EqualTo(new Vector2(1.25f, -2.5f)));
            Assert.That(FurnitureRules.SnapYaw(50f, 45f), Is.EqualTo(45f));
            Assert.That(FurnitureRules.SnapYaw(-45f, 45f), Is.EqualTo(315f));
            Assert.That(FurnitureRules.SnapYaw(400f, 90f), Is.EqualTo(0f));
        }

        [Test]
        public void Turning_MatchesUnity()
        {
            foreach (var yaw in new[] { 0f, 45f, 90f, 270f })
            {
                var local = new Vector2(0.3f, 1.2f);
                var unity = Quaternion.Euler(0f, yaw, 0f) * new Vector3(local.x, 0f, local.y);
                var ours = FurnitureRules.ToWorld(local, Vector2.zero, yaw);
                Assert.That(ours.x, Is.EqualTo(unity.x).Within(1e-4f), $"yaw {yaw}");
                Assert.That(ours.y, Is.EqualTo(unity.z).Within(1e-4f), $"yaw {yaw}");
            }
        }

        [Test]
        public void AFootprint_MustBeInsideTheRoom()
        {
            Assert.That(FurnitureRules.CheckRoom(new Vector2(15f, 0f), 0f, k_Bench, k_Room, k_Doors), Is.EqualTo(PlaceCheck.Ok));
            Assert.That(FurnitureRules.CheckRoom(new Vector2(21.1f, 0f), 0f, k_Bench, k_Room, k_Doors), Is.EqualTo(PlaceCheck.Ok), "flush against the back wall");
            Assert.That(FurnitureRules.CheckRoom(new Vector2(21.4f, 0f), 0f, k_Bench, k_Room, k_Doors), Is.EqualTo(PlaceCheck.OutsideRoom), "through the back wall");
            Assert.That(FurnitureRules.CheckRoom(new Vector2(15f, 6f), 0f, k_Bench, k_Room, k_Doors), Is.EqualTo(PlaceCheck.OutsideRoom), "long side through the north wall");
            Assert.That(FurnitureRules.CheckRoom(new Vector2(15f, 6f), 90f, k_Bench, k_Room, k_Doors), Is.EqualTo(PlaceCheck.Ok), "turned, it fits along the wall");
            Assert.That(FurnitureRules.CheckRoom(new Vector2(30f, 0f), 0f, k_Bench, k_Room, k_Doors), Is.EqualTo(PlaceCheck.OutsideRoom));
        }

        [Test]
        public void TheDoorway_StaysClear_EvenAtAnAngle()
        {
            Assert.That(FurnitureRules.CheckRoom(new Vector2(9.5f, 0f), 0f, k_Bench, k_Room, k_Doors), Is.EqualTo(PlaceCheck.BlocksDoor));
            Assert.That(FurnitureRules.CheckRoom(new Vector2(10.7f, 0f), 0f, k_Bench, k_Room, k_Doors), Is.EqualTo(PlaceCheck.Ok), "just inside, touching the strip");
            Assert.That(FurnitureRules.CheckRoom(new Vector2(11f, 0f), 45f, k_Bench, k_Room, k_Doors), Is.EqualTo(PlaceCheck.BlocksDoor), "a corner swings into the doorway");
            Assert.That(FurnitureRules.CheckRoom(new Vector2(9.2f, 5.5f), 0f, k_Bench, k_Room, k_Doors), Is.EqualTo(PlaceCheck.Ok), "beside the doorway");
        }

        [Test]
        public void AnOffCentreFootprint_TurnsAroundThePivot()
        {
            var shelf = new Footprint(new Vector2(0f, 1f), new Vector2(1f, 1f));
            var corners = FurnitureRules.Corners(new Vector2(15f, 0f), 90f, shelf);
            var centre = (corners[0] + corners[2]) * 0.5f;
            Assert.That(centre.x, Is.EqualTo(16f).Within(1e-4f));
            Assert.That(centre.y, Is.EqualTo(0f).Within(1e-4f));
        }

        [Test]
        public void FootprintsCanTouchButCannotShareFloorSpace()
        {
            var table = new Footprint(Vector2.zero, new Vector2(2,1));
            Assert.False(FurnitureRules.Intersects(table,Vector2.zero,0,table,new Vector2(2,0),0,0));
            Assert.False(FurnitureRules.Intersects(table,Vector2.zero,0,table,new Vector2(1.98f,0),0,.04f));
            Assert.True(FurnitureRules.Intersects(table,Vector2.zero,0,table,new Vector2(1.9f,0),0,.04f));
            Assert.True(FurnitureRules.Intersects(table,Vector2.zero,0,table,new Vector2(0,1.4f),90,.04f));
        }

        [Test]
        public void RotatedFootprintUsesBothAxesAndLocalCentre()
        {
            var square = new Footprint(Vector2.zero,Vector2.one);
            var shelf = new Footprint(Vector2.up,Vector2.one);
            Assert.True(FurnitureRules.Intersects(square,Vector2.zero,0,shelf,Vector2.left,90,0));
            var corner = new Vector2(1,1);
            Assert.False(FurnitureRules.Intersects(square,Vector2.zero,0,square,corner,45,0));
            Assert.False(FurnitureRules.Intersects(square,corner,45,square,Vector2.zero,0,0));
            Assert.True(FurnitureRules.Intersects(square,Vector2.zero,0,square,corner*.8f,45,0));
        }

        [Test]
        public void InvalidPosesAreRejectedBeforeSnapping()
        {
            Assert.False(FurnitureRules.ValidPose(Vector2.zero,float.PositiveInfinity));
            Assert.False(FurnitureRules.ValidPose(new Vector2(float.NaN,0),45));
            Assert.False(FurnitureRules.ValidPose(new Vector2(0,float.NegativeInfinity),0));
            Assert.True(FurnitureRules.ValidPose(Vector2.zero,-90));
        }

        [Test]
        public void Saves_KeepTheFurniture_AndOlderSavesHaveNone()
        {
            var data = new SaveData();
            data.Furniture.Add(new FurnitureSave { Id = 1, X = 15.25f, Z = -2f, Yaw = 90f });
            data.Furniture.Add(new FurnitureSave { Id = 118, X = 14f, Z = 6.594f, Yaw = 180, MountY = 2.1f });
            var loaded = SaveRules.FromJson(SaveRules.ToJson(data));
            Assert.That(loaded.Version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(loaded.Furniture.Count, Is.EqualTo(2));
            Assert.That(loaded.Furniture[1].MountY, Is.EqualTo(2.1f));
            Assert.That(loaded.Furniture[0].MountY, Is.Zero);
            Assert.That(loaded.Furniture[0].X, Is.EqualTo(15.25f));
            Assert.That(loaded.Furniture[0].Yaw, Is.EqualTo(90f));

            var old = SaveRules.FromJson("{\"Version\":7,\"Cash\":50}");
            Assert.That(old.Furniture, Is.Empty, "a version 7 save: everything stands where the scene puts it");
        }
    }
}
