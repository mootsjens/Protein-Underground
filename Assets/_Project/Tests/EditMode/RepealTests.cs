using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Regime;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>Fighting back: repeal tasks for every decree, and the regime's grip.</summary>
    public class RepealTests
    {
        static readonly string[] k_ShippedIds =
        {
            "hen_registration", "dairy_danger", "early_curfew", "kale_watch", "blender_licensing", "smile_mondays",
            "egg_shape_ordinance", "lentil_levy", "informant_bounty", "sleeve_mandate", "powder_registry",
            "walk_dont_run", "assembly_limit", "sniffer_dogs",
        };

        readonly List<DecreeDefinition> m_Made = new List<DecreeDefinition>();

        DecreeDefinition Make(string id)
        {
            var d = ScriptableObject.CreateInstance<DecreeDefinition>();
            d.Id = id;
            d.DisplayName = "Test Decree";
            m_Made.Add(d);
            return d;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var d in m_Made)
                Object.DestroyImmediate(d);
            m_Made.Clear();
        }

        [Test]
        public void EveryShippedDecree_CanBeFought()
        {
            foreach (var id in k_ShippedIds)
            {
                Assert.IsTrue(RepealRules.HasBuiltIn(id), id);
                var plan = RepealRules.PlanFor(Make(id));
                Assert.IsTrue(plan.Fightable, id);
                StringAssert.DoesNotContain("{", plan.Broadcast, id);
            }
        }

        [Test]
        public void ADecreesOwnFields_WinOverTheBuiltInTask()
        {
            var d = Make("hen_registration");
            d.RepealTask = RepealTask.SnitchBoxes;
            d.RepealGoal = 5;
            d.RepealBroadcast = "The {decree} is gone.";
            var plan = RepealRules.PlanFor(d);
            Assert.AreEqual(RepealTask.SnitchBoxes, plan.Task);
            Assert.AreEqual(5, plan.Goal);
            Assert.AreEqual("The Test Decree is gone.", plan.Broadcast);
        }

        [Test]
        public void AnUnknownDecree_CantBeFoughtUnlessItSaysHow()
        {
            var d = Make("something_new");
            Assert.IsFalse(RepealRules.PlanFor(d).Fightable);
            d.RepealTask = RepealTask.Posters;
            var plan = RepealRules.PlanFor(d);
            Assert.IsTrue(plan.Fightable);
            Assert.AreEqual(2, plan.Goal, "default goal");
            StringAssert.Contains("Test Decree", plan.Broadcast);
        }

        [Test]
        public void OnlyTheRightActs_MoveTheTaskOn_UpToTheGoal()
        {
            var plan = RepealRules.PlanFor(Make("early_curfew")); // two posters
            Assert.AreEqual(0, RepealRules.Advance(0, plan, RepealTask.WinOver));
            var p = RepealRules.Advance(0, plan, RepealTask.Posters);
            Assert.AreEqual(1, p);
            Assert.IsFalse(RepealRules.Done(p, plan));
            p = RepealRules.Advance(p, plan, RepealTask.Posters);
            Assert.IsTrue(RepealRules.Done(p, plan));
            Assert.AreEqual(2, RepealRules.Advance(p, plan, RepealTask.Posters), "capped");
        }

        [Test]
        public void ABribe_IsOneEnvelope()
        {
            var plan = RepealRules.PlanFor(Make("dairy_danger"));
            Assert.AreEqual(RepealTask.Bribe, plan.Task);
            Assert.AreEqual(1, plan.Goal);
            Assert.Greater(plan.Cost, 0);
            StringAssert.Contains("$" + plan.Cost, RepealRules.Describe(plan, 0));
        }

        [Test]
        public void Describe_ShowsProgress()
        {
            StringAssert.Contains("(1/3)", RepealRules.Describe(RepealRules.PlanFor(Make("informant_bounty")), 1));
            StringAssert.Contains("snitch boxes", RepealRules.Describe(RepealRules.PlanFor(Make("informant_bounty")), 1));
        }

        [Test]
        public void Resistance_LoosensTheGrip()
        {
            Assert.AreEqual(1f, RepealRules.Grip(0));
            Assert.Less(RepealRules.Grip(30), RepealRules.Grip(10));
            Assert.AreEqual(0.5f, RepealRules.Grip(30), 1e-5f);
            Assert.IsFalse(RepealRules.Stalls(0, 0.999f), "a full grip never stalls");
            Assert.IsTrue(RepealRules.Stalls(30, 0.6f));
            Assert.IsFalse(RepealRules.Stalls(30, 0.4f));
        }

        [Test]
        public void FightingBack_SurvivesASave()
        {
            var data = new SaveData { Resistance = 7 };
            data.DecreeRepealProgress.Add(2);
            var back = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
            Assert.AreEqual(7, back.Resistance);
            Assert.AreEqual(2, back.DecreeRepealProgress[0]);
            var old = JsonUtility.FromJson<SaveData>("{\"Version\":25}");
            Assert.AreEqual(0, old.Resistance);
            Assert.IsNotNull(old.DecreeRepealProgress);
        }
    }
}
