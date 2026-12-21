using NUnit.Framework;
using ProteinUnderground.Base;
using ProteinUnderground.Days;
using ProteinUnderground.Sales;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class PropertyProgressionTests
    {
        const int West = MembershipRules.West, East = MembershipRules.East;
        static CustomerState Buyer(int loyalty) => new CustomerState { Known = true, Deals = 1, Loyalty = loyalty };

        [Test]
        public void BuyersMustEarnTrustBeforeJoining()
        {
            var c = Buyer(10);
            Assert.IsTrue(MembershipRules.CanJoin(c, West, 0));
            Assert.IsFalse(MembershipRules.CanJoin(c, East, 0));
            Assert.IsTrue(MembershipRules.CanJoin(Buyer(30), East, 0));
            c.Deals = 0;
            Assert.IsFalse(MembershipRules.CanJoin(c, West, 0));
            c = Buyer(70);
            c.Known = false;
            Assert.IsFalse(MembershipRules.CanJoin(c, East, 0));
        }

        [Test]
        public void MembersCannotBeBilledTwiceOrExceedCapacity()
        {
            var c = Buyer(40);
            Assert.IsFalse(MembershipRules.CanJoin(c, West, 3));
            Assert.IsFalse(MembershipRules.CanJoin(c, East, 5));
            Assert.IsFalse(MembershipRules.CanJoin(c, 99, 0));
            c.GymMembership = West;
            Assert.IsFalse(MembershipRules.CanJoin(c, East, 0));
            Assert.IsFalse(MembershipRules.CanJoin(c, West, 1));
        }

        [Test]
        public void MembershipSurvivesSavingAndOlderBuyersStartWithoutDues()
        {
            var c = Buyer(45);
            var previous = c;
            c.GymMembership = East;
            Assert.IsFalse(c.Equals(previous));
            Assert.AreEqual(c, SaveRules.ToCustomer(SaveRules.FromCustomer(c)));
            Assert.AreEqual(0, MembershipRules.Renewal(SaveRules.ToCustomer(new CustomerSave { Known=true, Loyalty=45 }), true));
        }

        [Test]
        public void RenewalsStopAtZeroLoyaltyOrClosedGym()
        {
            var c = Buyer(1);
            c.GymMembership = West;
            Assert.AreEqual(105, MembershipRules.Renewal(c, true));
            c.GymMembership = East;
            Assert.AreEqual(135, MembershipRules.Renewal(c, true));
            Assert.AreEqual(0, MembershipRules.Renewal(c, false));
            c.Loyalty = 0;
            Assert.AreEqual(0, MembershipRules.Renewal(c, true));
        }

        [Test]
        public void HallKeepsTheEntranceAisleAndGymClear()
        {
            var room = ModularBuilding.PlanRoom(new Vector3(-46.25f,0,19), "Hall", 14, 8.5f, 15, true);
            var bench = new Footprint(Vector2.zero,new Vector2(1,2));
            PlaceCheck Check(float x,float z) => FurnitureRules.CheckRoom(new Vector2(x,z),0,bench,room.Room,room.Doors);
            Assert.AreEqual(PlaceCheck.Ok, Check(-50,11));
            Assert.AreEqual(PlaceCheck.BlocksDoor, Check(-46,17));
            Assert.AreEqual(PlaceCheck.BlocksDoor, Check(-46,10));
            Assert.AreEqual(PlaceCheck.BlocksDoor, Check(-50,1));
            Assert.AreEqual(PlaceCheck.OutsideRoom, Check(-50,22));
        }

        [Test]
        public void WorkshopHasNoReservedTrainingWing()
        {
            var room = ModularBuilding.PlanRoom(new Vector3(-18.75f,0,-31), "Workshop", 13, 3.5f, 11, false);
            Assert.AreEqual(1, room.Doors.Length);
            Assert.AreEqual(PlaceCheck.Ok,FurnitureRules.CheckRoom(new Vector2(-19,-40),0,
                new Footprint(Vector2.zero,Vector2.one),room.Room,room.Doors));
        }
    }
}
