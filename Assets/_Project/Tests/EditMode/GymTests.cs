using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Gains;
using ProteinUnderground.Progress;
using ProteinUnderground.Sales;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class GymTests
    {
        static readonly BuyerGrowthRates Rates = new BuyerGrowthRates(2f);

        [Test]
        public void MembersTrainOnceADayWithinOpeningHours()
        {
            for (int day = 1; day < 30; day++)
            for (int customer = 0; customer < 20; customer++)
            {
                float hour = GymRules.VisitHour(customer, day);
                Assert.That(hour, Is.InRange(GymRules.FirstHour, GymRules.LastHour - 1.5f));
                Assert.IsFalse(GymRules.TimeToTrain(customer, day, day - 1, hour - .1));
                Assert.IsTrue(GymRules.TimeToTrain(customer, day, day - 1, hour + .1));
                Assert.IsFalse(GymRules.TimeToTrain(customer, day, day, hour + .1));
                Assert.IsFalse(GymRules.TimeToTrain(customer, day, day - 1, GymRules.LastHour));
            }
        }

        [Test]
        public void ASetBringsGrowthForwardWithoutAddingMuscle()
        {
            var trained = new BuyerGrowth { Buyer = 1 };
            trained.Purchase(1, new BuyerDose(20, 24, .5f), Rates);
            var resting = trained;
            Assert.IsTrue(trained.Train(1, 3, Rates));
            Assert.AreEqual(6, trained.At(1, Rates), .001f);
            Assert.Greater(trained.At(1.1, Rates), resting.At(1.1, Rates));
            // The same peak, kept exactly as long.
            Assert.AreEqual(20, trained.At(1.5, Rates), .001f);
            Assert.AreEqual(resting.ShrinkStartsAt(Rates), trained.ShrinkStartsAt(Rates), .0001);
            Assert.AreEqual(resting.At(4, Rates), trained.At(4, Rates), .01f);
        }

        [Test]
        public void TrainingWithoutProteinDoesNothing()
        {
            var growth = new BuyerGrowth { Buyer = 1 };
            Assert.IsFalse(growth.Train(1, 3, Rates));
            growth.Purchase(1, new BuyerDose(4, 24, .5f), Rates);
            var before = growth;
            Assert.IsFalse(growth.Train(2, 3, Rates)); // fully grown already
            Assert.AreEqual(before, growth);
        }

        [Test]
        public void StrongerMembersLiftMore()
        {
            Assert.AreEqual(0, GymRules.LoadFor(0));
            Assert.AreEqual(1, GymRules.LoadFor(.2f));
            Assert.AreEqual(2, GymRules.LoadFor(.5f));
            Assert.AreEqual(3, GymRules.LoadFor(1.4f));
        }

        [Test]
        public void MembersWalkAroundReceptionAndTheEquipment()
        {
            // Wing-local rectangles: the counter, the bench with its rack, and the dumbbells.
            var solids = new[]
            {
                Rect.MinMaxRect(-1.52f,-.94f,1.52f,.05f), Rect.MinMaxRect(4.27f,-1.63f,7.07f,.43f), Rect.MinMaxRect(-7.67f,-1.38f,-4.95f,-.44f)
            };
            var stops = new System.Collections.Generic.List<Vector3>
                { GymRules.Corner, GymRules.Stand(Exercise.BenchPress), GymRules.Stand(Exercise.DumbbellCurl) };
            for (int i = 0; i < 5; i++) stops.Add(GymRules.WaitingSpot(i));
            foreach (var from in stops)
            foreach (var to in stops)
            {
                var at = from;
                foreach (var point in GymRules.Route(from, to))
                {
                    for (int i = 0; i <= 40; i++)
                    {
                        var p = Vector3.Lerp(at, point, i / 40f);
                        foreach (var solid in solids)
                            Assert.IsFalse(solid.Contains(new Vector2(p.x, p.z)), $"{from} to {to} crosses {solid} at {p}");
                    }
                    at = point;
                }
                Assert.AreEqual(to, at);
            }
        }

        [Test]
        public void InspectorWalksInLooksAroundAndLeaves()
        {
            foreach (float depth in new[] { 15f, 20f })
            {
                var outside = GymRules.InspectorAt(-20, depth);
                Assert.AreEqual(GymRules.Street(depth), GymRules.InspectorAt(0, depth));
                Assert.Greater(GymRules.InspectorAt(12, depth).x, 3);
                Assert.Less(GymRules.InspectorAt(20, depth).x, -3);
                Assert.AreEqual(outside, GymRules.InspectorAt(100, depth));
                for (float t = -GymRules.ApproachSeconds; t < GymRules.RoundSeconds + GymRules.LeaveSeconds; t += .1f)
                    Assert.Less(Vector3.Distance(GymRules.InspectorAt(t, depth), GymRules.InspectorAt(t + .1f, depth)), .35f);
            }
        }

        [Test]
        public void InspectionsComeEveryFewDaysAndFinesNeverExceedTheCash()
        {
            Assert.IsFalse(GymRules.InspectionDue(5, 0, 17.9));
            Assert.IsFalse(GymRules.InspectionDue(5, 6, 17.9));
            Assert.IsTrue(GymRules.InspectionDue(6, 6, 17.9));
            Assert.IsFalse(GymRules.InspectionDue(6, 6, 9));
            Assert.AreEqual(8, GymRules.NextInspectionDay(5, 0));
            Assert.AreEqual(10, GymRules.NextInspectionDay(5, 1));
            Assert.AreEqual(0, GymRules.Fine(0, false, 1.5f, 900));
            Assert.AreEqual(220, GymRules.Fine(2, true, 1, 900));
            Assert.AreEqual(50, GymRules.Fine(2, true, 1, 50));
            Assert.AreEqual(0, GymRules.Fine(2, true, 1, -20));
        }

        [Test]
        public void AFullGymPaysForItselfInAboutFourDays()
        {
            var upgrades = UnityEditor.AssetDatabase.LoadAssetAtPath<ProgressSettings>("Assets/_Project/Data/Progress/ProgressSettings.asset").Upgrades;
            float Cost(string id) => upgrades.Find(u => u.Id == id).Cost;
            int Daily(int club) => MembershipRules.Capacity(club) * MembershipRules.Rate(club);
            Assert.That((Cost("west_hall") + Cost("west_gym")) / Daily(MembershipRules.West), Is.InRange(3.5f, 5f));
            Assert.That((Cost("east_depot") + Cost("east_gym")) / Daily(MembershipRules.East), Is.InRange(3.5f, 5f));
        }

        [Test]
        public void TheLastWorkoutIsSaved()
        {
            var c = new CustomerState { Known = true, Loyalty = 40, GymMembership = MembershipRules.West, LastWorkout = 7 };
            Assert.AreEqual(c, SaveRules.ToCustomer(SaveRules.FromCustomer(c)));
            var other = c;
            other.LastWorkout = 8;
            Assert.IsFalse(c.Equals(other));
        }
    }
}
