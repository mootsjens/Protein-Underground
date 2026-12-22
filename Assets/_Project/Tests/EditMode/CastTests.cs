using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProteinUnderground.Progress;
using ProteinUnderground.Sales;
using ProteinUnderground.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>Everybody in town: the twenty customers, and that no two people look alike.</summary>
    public class CastTests
    {
        static CustomerRoster Roster => AssetDatabase.LoadAssetAtPath<CustomerRoster>("Assets/_Project/Data/CustomerRoster.asset");

        /// <summary>Everyone placed in the scene, and the two people built in code.</summary>
        static void WithCast(System.Action<Dictionary<string, NpcAppearance>, List<CustomerNpc>> check)
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/_Project/Scenes/Burrows.unity");
            try
            {
                var cast = new Dictionary<string, NpcAppearance>
                {
                    ["Wellness inspector"] = WellnessInspector.Look,
                    ["The Professor"] = SteroidWorld.ProfessorLook,
                };
                var customers = new List<CustomerNpc>();
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var npc in root.GetComponentsInChildren<ModularNpc>(true)) cast.Add(npc.name, npc.appearance);
                    customers.AddRange(root.GetComponentsInChildren<CustomerNpc>(true));
                }
                check(cast, customers);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        /// <summary>How many parts differ. Colours don't count.</summary>
        static int Differences(NpcAppearance a, NpcAppearance b) =>
            (a.skin != b.skin ? 1 : 0) + (a.hair != b.hair ? 1 : 0) + (a.facialHair != b.facialHair ? 1 : 0)
            + (a.clothes != b.clothes ? 1 : 0) + (a.hat != b.hat ? 1 : 0) + (a.glasses != b.glasses ? 1 : 0);

        [Test]
        public void EveryPartHasItsOwnPlaceInTheShape()
        {
            var shapes = new HashSet<int>();
            void Add(NpcAppearance look) => Assert.IsTrue(shapes.Add(look.Shape));
            Add(new NpcAppearance());
            foreach (NpcAppearance.Skin v in System.Enum.GetValues(typeof(NpcAppearance.Skin))) if (v != 0) Add(new NpcAppearance { skin = v });
            foreach (NpcAppearance.Hair v in System.Enum.GetValues(typeof(NpcAppearance.Hair))) if (v != 0) Add(new NpcAppearance { hair = v });
            foreach (NpcAppearance.Beard v in System.Enum.GetValues(typeof(NpcAppearance.Beard))) if (v != 0) Add(new NpcAppearance { facialHair = v });
            foreach (NpcAppearance.Outfit v in System.Enum.GetValues(typeof(NpcAppearance.Outfit))) if (v != 0) Add(new NpcAppearance { clothes = v });
            foreach (NpcAppearance.Hat v in System.Enum.GetValues(typeof(NpcAppearance.Hat))) if (v != 0) Add(new NpcAppearance { hat = v });
            foreach (NpcAppearance.Eyewear v in System.Enum.GetValues(typeof(NpcAppearance.Eyewear))) if (v != 0) Add(new NpcAppearance { glasses = v });
        }

        [Test]
        public void NobodyInTownLooksExactlyAlike() => WithCast((cast, _) =>
        {
            Assert.That(cast.Count, Is.GreaterThanOrEqualTo(46));
            foreach (var twins in cast.GroupBy(p => p.Value.Shape).Where(g => g.Count() > 1))
                Assert.Fail("Same parts: " + string.Join(", ", twins.Select(p => p.Key)));
        });

        [Test]
        public void TheNewCustomersDifferFromEverybodyInAtLeastTwoParts() => WithCast((cast, _) =>
        {
            var added = Roster.Customers.Skip(8).Select(c => "Customer_" + c.Id).ToHashSet();
            added.UnionWith(Enumerable.Range(10, 4).Select(i => "Citizen_" + i));
            Assert.AreEqual(16, added.Count(cast.ContainsKey));
            var close = new List<string>();
            foreach (var customer in cast.Where(p => added.Contains(p.Key)))
            foreach (var other in cast)
                if (other.Key != customer.Key && Differences(customer.Value, other.Value) < 2)
                    close.Add($"{customer.Key} and {other.Key}");
            Assert.IsEmpty(close);
        });

        [Test]
        public void EveryCustomerStandsInTheSceneOnce() => WithCast((_, customers) =>
        {
            var roster = Roster;
            Assert.AreEqual(20, roster.Count);
            Assert.AreEqual(roster.Count, customers.Count);
            foreach (var npc in customers)
                Assert.AreEqual("Customer_" + roster.Get(npc.CustomerIndex).Id, npc.name);
            Assert.AreEqual(roster.Count, customers.Select(c => c.CustomerIndex).Distinct().Count());
        });

        [Test]
        public void EverybodyKeepsTheirPlaceInTheRoster() => CollectionAssert.AreEqual(
            new[] { "brock", "kevin", "mildred", "dolores", "priya", "gary", "terry", "serenity", "bernard", "ingrid", "otis", "bibi",
                "viktor", "mo", "beatrix", "norman", "reginald", "odette", "barnaby", "contessa" },
            Roster.Customers.Select(c => c.Id));

        [Test]
        public void EveryCustomerIsCompleteAndCanBeMet()
        {
            var roster = Roster;
            var met = new HashSet<CustomerDefinition>(roster.Customers.Where(c => c.KnownAtStart));
            Assert.AreEqual(3, met.Count);
            var queue = new Queue<CustomerDefinition>(met);
            while (queue.Count > 0)
                foreach (var referral in queue.Dequeue().Referrals)
                    if (met.Add(referral.Customer)) queue.Enqueue(referral.Customer);
            var names = new HashSet<string>();
            foreach (var c in roster.Customers)
            {
                Assert.IsTrue(met.Contains(c), $"nobody introduces {c.name}");
                Assert.IsTrue(names.Add(c.DisplayName), c.name);
                Assert.That(c.WantedProducts, Is.Not.Empty.And.None.Null, c.name);
                Assert.That(c.OrderLines.Length, Is.GreaterThanOrEqualTo(2), c.name);
                Assert.That(c.SpecialLines.Length, Is.GreaterThanOrEqualTo(2), c.name);
                Assert.AreEqual(3, c.ArcLines.Length, c.name);
                Assert.That(c.SizeLines.Length, Is.GreaterThanOrEqualTo(3), c.name);
                Assert.AreNotEqual(ArcGift.None, c.ArcGift, c.name);
                Assert.Greater(c.ArcGiftAmount, 0, c.name);
                Assert.IsNotEmpty(c.RunnerQuirk, c.name);
                Assert.LessOrEqual(c.MinQuantity, c.MaxQuantity, c.name);
                foreach (var line in c.OrderLines)
                    Assert.That(line, Does.Contain("{amount}").And.Contain("{price}").And.Contain("{spot}").And.Contain("{time}"), c.name);
                if (!c.KnownAtStart) Assert.That(c.IntroLine, Does.Contain("{referrer}"), c.name);
            }
        }

        [Test]
        public void AnOlderSaveLeavesTheNewCustomersAsStrangers()
        {
            var saved = Enumerable.Range(0, 8).Select(i => new CustomerState { Known = true, Loyalty = 10 + i }).ToList();
            var loaded = SalesRules.LoadedStates(saved, 16, i => i < 3);
            Assert.AreEqual(16, loaded.Length);
            for (int i = 0; i < 8; i++) Assert.AreEqual(saved[i], loaded[i]);
            for (int i = 8; i < 16; i++) Assert.AreEqual(new CustomerState(), loaded[i]);
            Assert.AreEqual(4, SalesRules.LoadedStates(saved, 4, _ => false).Length);
        }

        [Test]
        public void AnAlreadyLoyalCustomerStillMakesANewIntroduction()
        {
            // Kevin, from a save where he had introduced Dolores and passed 60 long ago.
            var kevin = Roster.Get(1);
            CollectionAssert.AreEqual(new[] { 1 }, SalesRules.NewReferrals(kevin, 75, 1).ToArray());
            Assert.AreEqual("mo", kevin.Referrals[1].Customer.Id);
        }

        [Test]
        public void WhoeverHasWaitedLongestTextsFirst()
        {
            CollectionAssert.AreEqual(new[] { 3, 1, 0, 4, 2 },
                SalesRules.LongestWaitingFirst(new[] { 2.0, 1.5, double.MaxValue, .5, 2.0 }));
        }

        [Test]
        public void ABiggerCircleKeepsAFewMoreOrdersOpen()
        {
            var s = ScriptableObject.CreateInstance<SalesSettings>();
            try
            {
                Assert.AreEqual(4, SalesRules.MaxOpenOrders(s, 3));
                Assert.AreEqual(4, SalesRules.MaxOpenOrders(s, 8));
                Assert.AreEqual(5, SalesRules.MaxOpenOrders(s, 12));
                Assert.AreEqual(6, SalesRules.MaxOpenOrders(s, 16));
                Assert.AreEqual(7, SalesRules.MaxOpenOrders(s, 20));
            }
            finally { Object.DestroyImmediate(s); }
        }
    }
}
