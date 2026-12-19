using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Law;
using ProteinUnderground.Regime;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>The Walk, Don't Run Act, the Assembly Limit and decrees that run out.</summary>
    public class PublicOrderTests
    {
        readonly List<DecreeDefinition> m_Made = new List<DecreeDefinition>();

        DecreeDefinition Make(bool noRunning = false, int limit = 0, int days = 0)
        {
            var d = ScriptableObject.CreateInstance<DecreeDefinition>();
            d.NoRunning = noRunning;
            d.AssemblyLimit = limit;
            d.DurationDays = days;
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
        public void Running_IsOnlyACrimeInPublicWhileTheActIsInForce()
        {
            Assert.IsTrue(PublicOrderRules.BreaksRunningBan(true, true, true));
            Assert.IsFalse(PublicOrderRules.BreaksRunningBan(false, true, true), "no act");
            Assert.IsFalse(PublicOrderRules.BreaksRunningBan(true, false, true), "walking");
            Assert.IsFalse(PublicOrderRules.BreaksRunningBan(true, true, false), "at home");
        }

        [Test]
        public void TheRoadOutAndTheFarm_AreNotTown()
        {
            var checkpoint = new Bounds(new Vector3(0f, 1f, -64f), new Vector3(14f, 4f, 3f));
            Assert.IsTrue(PublicOrderRules.InTown(new Vector3(0f, 0f, 10f), checkpoint));
            Assert.IsFalse(PublicOrderRules.InTown(new Vector3(30f, 0f, -150f), checkpoint), "Edda's farm");
        }

        [Test]
        public void GroupSize_CountsPublicPlayersWithinTheRadius()
        {
            var positions = new List<Vector3> { Vector3.zero, new Vector3(2f, 0f, 0f), new Vector3(0f, 5f, 3f), new Vector3(20f, 0f, 0f) };
            var inPublic = new List<bool> { true, true, true, true };
            Assert.AreEqual(3, PublicOrderRules.GroupSize(positions, inPublic, 0, 4f), "height doesn't matter");
            Assert.AreEqual(1, PublicOrderRules.GroupSize(positions, inPublic, 3, 4f));
            inPublic[1] = false;
            Assert.AreEqual(2, PublicOrderRules.GroupSize(positions, inPublic, 0, 4f), "one is indoors");
            Assert.AreEqual(0, PublicOrderRules.GroupSize(positions, inPublic, 1, 4f), "indoors is never a gathering");
        }

        [Test]
        public void Assembly_BreaksTheLimitOnlyAboveIt()
        {
            Assert.IsFalse(PublicOrderRules.BreaksAssembly(2, 2));
            Assert.IsTrue(PublicOrderRules.BreaksAssembly(3, 2));
            Assert.IsFalse(PublicOrderRules.BreaksAssembly(10, 0), "no limit");
        }

        [Test]
        public void Cooldown_StopsRepeatCatches()
        {
            Assert.IsFalse(PublicOrderRules.CooledDown(110f, 100f, 20f));
            Assert.IsTrue(PublicOrderRules.CooledDown(120f, 100f, 20f));
        }

        [Test]
        public void Modifiers_TakeTheStrictestRules()
        {
            var none = new RegimeModifiers(new[] { Make() });
            Assert.IsFalse(none.NoRunning);
            Assert.AreEqual(0, none.AssemblyLimit);
            var strict = new RegimeModifiers(new[] { Make(limit: 4), Make(noRunning: true), Make(limit: 2) });
            Assert.IsTrue(strict.NoRunning);
            Assert.AreEqual(2, strict.AssemblyLimit);
        }

        [Test]
        public void DecreesWithALength_RunOut()
        {
            Assert.AreEqual(0, RegimeRules.EndsAfterDay(7, 0), "no length: no end");
            var ends = RegimeRules.EndsAfterDay(7, 2); // in force on days 7 and 8
            Assert.AreEqual(8, ends);
            Assert.IsFalse(RegimeRules.RunsOut(ends, 7));
            Assert.IsTrue(RegimeRules.RunsOut(ends, 8));
            Assert.IsFalse(RegimeRules.RunsOut(0, 99));
        }

        [Test]
        public void Describe_ListsThePublicOrderRules()
        {
            var lines = string.Join("\n", RegimeModifiers.Describe(Make(true, 2, 3), 21f));
            StringAssert.Contains("No running", lines);
            StringAssert.Contains("No more than 2 people", lines);
            StringAssert.Contains("Lasts 3 days", lines);
        }
    }
}
