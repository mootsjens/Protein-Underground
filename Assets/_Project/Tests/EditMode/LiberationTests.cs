using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Progress;
using ProteinUnderground.Sales;
using ProteinUnderground.World;
using UnityEditor;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>The last chapter, and the march on Protein Liberation Day.</summary>
    public class LiberationTests
    {
        [Test]
        public void LastChapter_HasFourGoals_InAnyOrder()
        {
            var guide = AssetDatabase.LoadAssetAtPath<GuideSettings>("Assets/_Project/Data/Progress/GuideSettings.asset");
            var last = guide.Chapters[^1];
            Assert.That(last.Goals.Length, Is.EqualTo(4));
            Assert.That(last.Goals[2].Text, Does.Contain($"{LiberationRules.Portions} portions"));
            var none = new ChapterProgress();
            Assert.That(ChapterRules.DoneCount(last, none), Is.EqualTo(0));
            Assert.That(ChapterRules.DoneCount(last, new ChapterProgress { Fed = true }), Is.EqualTo(1));
            Assert.That(ChapterRules.DoneCount(last, new ChapterProgress { SteakHome = true, Fed = true }), Is.EqualTo(2));
            var all = new ChapterProgress { Told = true, SteakHome = true, Fed = true, Jacked = 19, Regulars = 20 };
            Assert.That(ChapterRules.IsDone(last, all), Is.False, "one of them is still thin");
            all.Jacked = 20;
            Assert.That(ChapterRules.IsDone(last, all), Is.True);
            // The same goals in the defaults of the class, for a new asset.
            var fresh = ScriptableObject.CreateInstance<GuideSettings>();
            Assert.That(fresh.Chapters.Length, Is.EqualTo(guide.Chapters.Length));
            Assert.That(fresh.Chapters[^1].Outro, Is.EqualTo(last.Outro));
            Object.DestroyImmediate(fresh);
        }

        [TestCase(5.4, 6.5)]   // in the morning
        [TestCase(5.875, 6.5)] // at curfew
        [TestCase(6.05, 6.5)]  // after midnight it's still the same evening
        [TestCase(6.0 + 7.0 / 24.0, 7.5)] // the next morning at 7
        public void Notice_IsForTomorrowNoon(double now, double noon) => Assert.That(LiberationRules.NoonTomorrow(now), Is.EqualTo(noon).Within(1e-6));

        [TestCase("eggs", true, true)]
        [TestCase("steak", true, true)]
        [TestCase("steroids", true, false)]
        [TestCase("peptides", true, false)]
        [TestCase("tofu", false, false)]
        [TestCase(null, true, false)]
        public void Table_TakesFoodYouSell(string product, bool contraband, bool taken) =>
            Assert.That(LiberationRules.IsFood(product, contraband), Is.EqualTo(taken));

        [Test]
        public void Notice_NeedsAllFourGoals()
        {
            Assert.That(LiberationRules.Ready(true, true, 20, 20, 20), Is.True);
            Assert.That(LiberationRules.Ready(false, true, 20, 20, 20), Is.False);
            Assert.That(LiberationRules.Ready(true, false, 20, 20, 20), Is.False);
            Assert.That(LiberationRules.Ready(true, true, 19, 20, 20), Is.False);
            Assert.That(LiberationRules.Ready(true, true, 20, 19, 20), Is.False);
            Assert.That(LiberationRules.Ready(true, true, 20, 0, 0), Is.False, "no town yet");
        }

        [Test]
        public void EveryRegular_CanGetJacked_AndStaysCounted()
        {
            var settings = AssetDatabase.LoadAssetAtPath<SalesSettings>("Assets/_Project/Data/SalesSettings.asset");
            Assert.That(settings.SizeThresholds[ArcRules.JackedSize - 1], Is.EqualTo(ArcRules.JackedMuscle));
            Assert.That(ArcRules.JackedMuscle, Is.LessThan(BuyerGrowth.Max), "without steroids");
            var roster = AssetDatabase.LoadAssetAtPath<CustomerRoster>("Assets/_Project/Data/CustomerRoster.asset");
            var met = new HashSet<CustomerDefinition>();
            var next = new Queue<CustomerDefinition>();
            for (var i = 0; i < roster.Count; i++)
            {
                Assert.That(roster.Get(i).SizeLines.Length, Is.GreaterThanOrEqualTo(ArcRules.JackedSize), roster.Get(i).DisplayName);
                if (roster.Get(i).KnownAtStart && met.Add(roster.Get(i)))
                    next.Enqueue(roster.Get(i));
            }
            while (next.Count > 0)
                foreach (var referral in next.Dequeue().Referrals)
                    if (met.Add(referral.Customer))
                        next.Enqueue(referral.Customer);
            Assert.That(met.Count, Is.EqualTo(roster.Count), "you can meet all of them");
            // The size text is what counts, not the muscle they have now.
            Assert.That(ArcRules.IsJacked(new CustomerState { Known = true, Size = ArcRules.JackedSize }), Is.True);
            Assert.That(ArcRules.IsJacked(new CustomerState { Known = true, Size = ArcRules.JackedSize - 1 }), Is.False);
        }

        [Test]
        public void Flexing_AlwaysBringsSomebody_AndMusclesBringMore()
        {
            Assert.That(LiberationRules.Called(0f, 44), Is.EqualTo(3));
            Assert.That(LiberationRules.Called(100f, 44), Is.EqualTo(5));
            Assert.That(LiberationRules.Called(150f, 2), Is.EqualTo(2));
            Assert.That(LiberationRules.Called(150f, 0), Is.EqualTo(0));
        }

        [Test]
        public void NobodyCanLose_EvenTheScrawniest()
        {
            // Alone, without any muscle or food: enough flexes always get through the line.
            const int town = 44;
            int crowd = 0, flexes = 0;
            while (LiberationRules.FlexPower(crowd, town) == 0 && flexes < 100)
            {
                crowd += LiberationRules.Called(0f, town - crowd);
                flexes++;
            }
            Assert.That(flexes, Is.LessThanOrEqualTo(6));
            var perOfficer = Mathf.CeilToInt(LiberationRules.Resolve / (float)LiberationRules.FlexPower(crowd, town));
            Assert.That(flexes + 1 + LiberationRules.Line * perOfficer, Is.LessThan(25), "flexes in all");
            Assert.That(LiberationRules.FlexPower(town, town), Is.EqualTo(LiberationRules.Resolve), "the whole town: one flex each");
        }

        [Test]
        public void Crowd_HasRoomToStand()
        {
            var march = new List<Vector3>();
            var square = new List<Vector3>();
            for (var i = 0; i < 50; i++)
            {
                march.Add(LiberationRules.Spot(i));
                square.Add(LiberationRules.SquareSpot(i));
            }
            foreach (var spots in new[] { march, square })
                for (var i = 0; i < spots.Count; i++)
                    for (var j = 0; j < i; j++)
                        Assert.That(Vector3.Distance(spots[i], spots[j]), Is.GreaterThan(.85f), $"{i} and {j}");
            foreach (var spot in square)
            {
                Assert.That(spot.x, Is.InRange(Ministry.StatuePoint.x + 4f, -30f), "between the statue and the gate");
                Assert.That(spot.z, Is.InRange(113f, 137f), "on the paving");
            }
        }

        [Test]
        public void Crowd_StaysBehindTheLeader_AndInFrontOfTheLine()
        {
            var leader = new Vector3(-10f, 0f, 122f);
            Assert.That(LiberationRules.Middle(leader, 30).x, Is.GreaterThan(leader.x + 2f));
            Assert.That(LiberationRules.Hold(new Vector3(-27f, 0f, 125f)).x, Is.EqualTo(LiberationRules.CrowdStop));
            Assert.That(LiberationRules.Hold(new Vector3(-10f, 0f, 125f)).x, Is.EqualTo(-10f));
            Assert.That(LiberationRules.Hold(new Vector3(-60f, 0f, 20f)).x, Is.EqualTo(-60f), "somewhere in the Burrows");
        }

        [Test]
        public void Line_ClosesTheGate()
        {
            var first = LiberationRules.LineSpot(0, LiberationRules.Line);
            var last = LiberationRules.LineSpot(LiberationRules.Line - 1, LiberationRules.Line);
            Assert.That((first.z + last.z) / 2f, Is.EqualTo(Ministry.Axis).Within(.01f));
            Assert.That(last.z - first.z, Is.InRange(4f, 5.7f), "between the posts");
            Assert.That(last.z - LiberationRules.LineSpot(LiberationRules.Line - 2, LiberationRules.Line).z, Is.LessThan(1.2f), "nobody squeezes through");
        }

        [Test]
        public void Banner_SaysWhatToDoNext()
        {
            Assert.That(LiberationRules.Banner(LiberationStage.None, false, 0, 0, 0, false), Is.Null);
            Assert.That(LiberationRules.Banner(LiberationStage.Posted, false, 0, 0, 0, false), Is.Null);
            Assert.That(LiberationRules.Banner(LiberationStage.Posted, true, 0, 0, 0, false), Does.Contain("noon"));
            Assert.That(LiberationRules.Banner(LiberationStage.March, true, 3, 44, 6, true), Does.Contain("houses"));
            Assert.That(LiberationRules.Banner(LiberationStage.March, true, 20, 44, 6, true), Does.Contain("dog"));
            Assert.That(LiberationRules.Banner(LiberationStage.March, true, 20, 44, 1, false), Does.Contain("1 officer left"));
        }

        [Test]
        public void Day_IsSaved_AndOlderSavesHaveAnEmptyTable()
        {
            var data = new SaveData { Liberation = new LiberationSave { Posted = true, Noon = 12.5, Marched = true } };
            data.Liberation.Table.AddRange(new[] { 0, 0, 3 });
            data.Ministry = new MinistrySave { Told = true };
            var loaded = SaveRules.FromJson(SaveRules.ToJson(data));
            Assert.That(loaded.Liberation.Table, Is.EqualTo(new[] { 0, 0, 3 }));
            Assert.That((loaded.Liberation.Posted, loaded.Liberation.Noon, loaded.Liberation.Marched, loaded.Ministry.Told), Is.EqualTo((true, 12.5, true, true)));
            var older = SaveRules.FromJson("{\"Version\":42,\"Cash\":420}");
            Assert.That(older.Liberation?.Posted ?? false, Is.False);
        }
    }
}
