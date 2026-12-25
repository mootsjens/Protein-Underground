using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Heist;
using ProteinUnderground.Progress;
using ProteinUnderground.UI;
using ProteinUnderground.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Tests
{
    /// <summary>The Harbour: when the tunnel opens, what the night boat brings, and that everybody can walk there.</summary>
    public class HarbourTests
    {
        static readonly HarbourRules.Goods[] k_Goods =
        {
            new() { Product = 0, UnitKg = 1.5f, Price = 4 },
            new() { Product = 4, UnitKg = 5f, Price = 18 },
            new() { Product = 24, UnitKg = 2f, Price = 10, Fish = true },
        };

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>($"Assets/_Project/Data/{path}.asset");

        // ---------------------------------------------------------------- the tunnel

        [Test]
        public void TheTunnelOpensAtDistributorAndStaysOpen()
        {
            Assert.IsFalse(ProgressRules.OpensHarbour(2, false));
            Assert.IsTrue(ProgressRules.OpensHarbour(3, false));
            Assert.IsTrue(ProgressRules.OpensHarbour(1, true), "losing reputation doesn't brick it up again");
        }

        [Test]
        public void TheHarbourStartsWhereTheTunnelLeavesTown()
        {
            Assert.AreEqual(TownArea.Burrows, TownAreas.At(new Vector3(88, 0, 70)));
            Assert.AreEqual(TownArea.CrownPark, TownAreas.At(new Vector3(88, 0, 125)), "the Minister hasn't moved");
            foreach (var place in new[] { Harbour.TunnelMouth, Harbour.CaptainPoint, Harbour.CustomsPoint, Harbour.CranePoint, new Vector3(104, 0, 120) })
                Assert.AreEqual(TownArea.Harbour, TownAreas.At(place), place.ToString());
        }

        [Test]
        public void TheTunnelStaysClearOfCrownPark()
        {
            var corner = new Vector2(96.4f, 101.4f); // the outside of the hedge
            for (var i = 1; i < Harbour.Track.Length; i++)
            {
                var a = Harbour.Track[i - 1];
                var b = Harbour.Track[i];
                var t = Mathf.Clamp01(Vector2.Dot(corner - a, b - a) / (b - a).sqrMagnitude);
                Assert.Greater(Vector2.Distance(corner, Vector2.Lerp(a, b, t)), Harbour.HalfWidth + .5f, $"piece {i}");
            }
        }

        // ---------------------------------------------------------------- the night boat

        [Test]
        public void TheBoatComesEveryFewDaysAndIsAnnouncedInTheAfternoon()
        {
            for (var roll = 0f; roll <= 1f; roll += .1f)
                Assert.That(HarbourRules.NextDay(10, roll), Is.InRange(13, 15));
            Assert.IsFalse(HarbourRules.TimeToText(4, 5, 15), "not today");
            Assert.IsFalse(HarbourRules.TimeToText(5, 5, 9), "too early");
            Assert.IsTrue(HarbourRules.TimeToText(5, 5, 15));
            Assert.IsFalse(HarbourRules.TimeToText(5, 5, 20), "too late for tonight");
            Assert.IsTrue(HarbourRules.TimeToText(9, 5, 14), "a day that was missed isn't lost");
            Assert.IsFalse(HarbourRules.TimeToDock(18.9));
            Assert.IsTrue(HarbourRules.TimeToDock(19));
            Assert.IsTrue(HarbourRules.TimeToDock(1), "after midnight it's still there");
        }

        [Test]
        public void EveryLoadHasFishFirstAndSomethingForWeakAndStrongArms()
        {
            for (var seed = 0; seed < 200; seed++)
            for (var crew = 1; crew <= 4; crew++)
            {
                var load = HarbourRules.Load(new System.Random(seed), k_Goods, crew);
                Assert.AreEqual(HarbourRules.Crates(crew), load.Count);
                Assert.AreEqual(24, load[0].Product, "it is a fishing boat");
                var kg = load.Select(c => c.Units * k_Goods.First(g => g.Product == c.Product).UnitKg).ToList();
                Assert.AreEqual(HeistAnswer.Ok, HeistRules.CanLift(0, 0, 0, kg[0]), "nobody goes home with nothing");
                Assert.AreEqual(HeistAnswer.TooHeavy, HeistRules.CanLift(0, 0, 0, kg[1]), "the gym pays off");
                Assert.That(kg, Has.All.LessThanOrEqualTo(HeistRules.FullCrateKg));
                foreach (var crate in load)
                {
                    var normal = crate.Units * k_Goods.First(g => g.Product == crate.Product).Price;
                    Assert.That(crate.Price, Is.InRange(1, normal - 1), "cheaper than from a seller, but never free");
                }
            }
        }

        [Test]
        public void ThereIsRoomOnTheQuayForEveryCrate()
        {
            Assert.That(HarbourRules.Crates(4), Is.LessThanOrEqualTo(HarbourRules.MostCrates));
            var spots = Enumerable.Range(0, HarbourRules.MostCrates).Select(Harbour.CrateSpot).ToList();
            foreach (var spot in spots)
            {
                Assert.IsTrue(Harbour.OnQuay(spot));
                Assert.AreEqual(1, spots.Count(s => Vector3.Distance(s, spot) < 1.2f), "side by side, not on top of each other");
            }
            Assert.IsFalse(Harbour.OnQuay(Harbour.TunnelMouth), "in front of the tunnel a crate is safe from customs");
        }

        [Test]
        public void OnlyBulkyContrabandThatIsForSaleComesByBoat()
        {
            Assert.IsTrue(HarbourRules.Ships(2f, 10, true));
            Assert.IsFalse(HarbourRules.Ships(1f, 32, true), "a crate of peptides would end the game");
            Assert.IsFalse(HarbourRules.Ships(4f, 0, true), "homemade");
            Assert.IsFalse(HarbourRules.Ships(2f, 3, false), "carrots");
        }

        [Test]
        public void TheCaptainMentionsHowItWent()
        {
            StringAssert.Contains("5 crates", HarbourRules.Coming(1, 5));
            StringAssert.Contains("curfew", HarbourRules.Coming(2, 5));
            StringAssert.Contains("Nobody came", HarbourRules.Goodbye(0, 3));
            StringAssert.Contains("customs took one crate", HarbourRules.Goodbye(2, 1));
            StringAssert.DoesNotContain("customs", HarbourRules.Goodbye(3, 0));
        }

        [Test]
        public void TheTunnelTheBoatAndItsCratesAreSaved()
        {
            var data = new SaveData { HarbourUnlocked = true };
            data.EvidenceRoom.Boat = (int)BoatStage.Moored;
            data.EvidenceRoom.NextBoatDay = 12;
            data.EvidenceRoom.Crates.Add(new CrateSave { FromBoat = true, Price = 70, Contents = new List<StackSave>() });
            var loaded = SaveRules.FromJson(SaveRules.ToJson(data));
            Assert.IsTrue(loaded.HarbourUnlocked);
            Assert.AreEqual((int)BoatStage.Moored, loaded.EvidenceRoom.Boat);
            Assert.AreEqual(12, loaded.EvidenceRoom.NextBoatDay);
            Assert.IsTrue(loaded.EvidenceRoom.Crates[0].FromBoat);
            Assert.AreEqual(70, loaded.EvidenceRoom.Crates[0].Price);
        }

        // ---------------------------------------------------------------- data and scene

        [Test]
        public void FishIsLastInTheCatalogAndTheCaptainSellsIt()
        {
            var catalog = Load<ProductCatalog>("ProductCatalog");
            var progress = Load<ProgressSettings>("Progress/ProgressSettings");
            var captain = Load<VendorDefinition>("CaptainBrine");
            Assert.AreEqual("fish", catalog.Get(24).Id, "saves store positions: the old products stay put");
            Assert.AreEqual(progress.Fish, catalog.Get(24));
            Assert.AreEqual(progress.Fish, captain.Offers.Single().Product);
            Assert.AreEqual(ProgressRules.HarbourRank, captain.RequiredRank);
            StringAssert.Contains("Harbour", progress.Ranks[ProgressRules.HarbourRank].Unlocks);
        }

        [Test]
        public void TheMapShowsTheWholeHarbour()
        {
            var map = Load<MapSettings>("MapSettings");
            Assert.That(map.Center.x + map.Size.x / 2, Is.GreaterThanOrEqualTo(Harbour.East));
            Assert.That(map.Center.y + map.Size.y / 2, Is.GreaterThanOrEqualTo(Harbour.Quay));
            Assert.That(map.Center.x - map.Size.x / 2, Is.LessThanOrEqualTo(-93), "and still Willow Green");
            Assert.That(map.Center.y - map.Size.y / 2, Is.LessThanOrEqualTo(-176), "and the farm");
        }

        [Test]
        public void EverybodyCanWalkThroughTheTunnelAndVendorsKeepTheirOrder()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Burrows.unity", OpenSceneMode.Single);
            try
            {
                var yard = new Vector3(88, 0, 70);
                foreach (var place in new[] { new Vector3(88, 0, 90), new Vector3(104, 0, 130), Harbour.TunnelMouth, Harbour.CrateSpot(0), Harbour.CustomsPoint })
                {
                    var path = new NavMeshPath();
                    Assert.IsTrue(NavMesh.SamplePosition(yard, out var from, 3f, NavMesh.AllAreas));
                    Assert.IsTrue(NavMesh.SamplePosition(place, out var to, 1.5f, NavMesh.AllAreas), place.ToString());
                    NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path);
                    Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, place.ToString());
                }
                var vendors = Object.FindObjectsByType<VendorNpc>().Select(v => v.name).OrderBy(n => n, System.StringComparer.Ordinal).ToList();
                Assert.AreEqual("WharfCaptain", vendors.Last(), "saves store trust in name order");
            }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        }
    }
}
