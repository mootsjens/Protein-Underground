using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProteinUnderground.Player;
using ProteinUnderground.Sales;
using ProteinUnderground.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace ProteinUnderground.Tests
{
    /// <summary>The people of Maple Heights and Crown Park: their clothes, where they hang out, and who introduces them when.</summary>
    public class ResidentTests
    {
        static CustomerRoster Roster => AssetDatabase.LoadAssetAtPath<CustomerRoster>("Assets/_Project/Data/CustomerRoster.asset");
        static CustomerDefinition Who(string id) => Roster.Customers.Single(c => c.Id == id);

        // ---------------------------------------------------------------- the wardrobe

        static IEnumerable<TestCaseData> Parts()
        {
            TestCaseData Case(object part, NpcAppearance look) => new TestCaseData(look).SetName($"Fits_{part.GetType().Name}_{part}");
            NpcAppearance Plain() => NpcAppearance.Default;
            foreach (NpcAppearance.Outfit v in Enum.GetValues(typeof(NpcAppearance.Outfit)))
                foreach (var gloves in new[] { false, true })
                {
                    var look = Plain(); look.clothes = v; look.gloves = gloves;
                    yield return new TestCaseData(look).SetName($"Fits_Outfit_{v}{(gloves ? "_Gloves" : "")}");
                }
            foreach (NpcAppearance.Hair v in Enum.GetValues(typeof(NpcAppearance.Hair)))
                foreach (var hat in new[] { NpcAppearance.Hat.None, NpcAppearance.Hat.TopHat })
                {
                    var look = Plain(); look.hair = v; look.hat = hat;
                    yield return new TestCaseData(look).SetName($"Fits_Hair_{v}_{hat}");
                }
            foreach (NpcAppearance.Beard v in Enum.GetValues(typeof(NpcAppearance.Beard))) { var l = Plain(); l.facialHair = v; yield return Case(v, l); }
            foreach (NpcAppearance.Hat v in Enum.GetValues(typeof(NpcAppearance.Hat))) { var l = Plain(); l.hat = v; yield return Case(v, l); }
            foreach (NpcAppearance.Eyewear v in Enum.GetValues(typeof(NpcAppearance.Eyewear))) { var l = Plain(); l.glasses = v; yield return Case(v, l); }
            foreach (NpcAppearance.Neckwear v in Enum.GetValues(typeof(NpcAppearance.Neckwear))) { var l = Plain(); l.neck = v; yield return Case(v, l); }
            foreach (NpcAppearance.Shoes v in Enum.GetValues(typeof(NpcAppearance.Shoes))) { var l = Plain(); l.shoes = v; yield return Case(v, l); }
            var cane = Plain(); cane.cane = true;
            yield return new TestCaseData(cane).SetName("Fits_Cane");
            foreach (NpcAppearance.Outfit v in Enum.GetValues(typeof(NpcAppearance.Outfit)))
            {
                var thin = Plain(); thin.clothes = v; thin.scrawny = true;
                yield return new TestCaseData(thin).SetName($"Fits_Scrawny_{v}");
            }
        }

        [TestCaseSource(nameof(Parts))]
        public void EveryPartFitsAtEverySize(NpcAppearance look)
        {
            var root = new GameObject("Dressed");
            try
            {
                var npc = root.AddComponent<ModularNpc>();
                npc.characterMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Greybox/GB_Player.mat");
                npc.appearance = look;
                foreach (var seated in new[] { false, true })
                foreach (var muscle in new[] { 0f, 100f })
                {
                    npc.muscle = muscle;
                    npc.seated = seated;
                    npc.Refresh();
                    var renderers = root.GetComponentsInChildren<Renderer>(true);
                    Assert.That(renderers.Length, Is.GreaterThan(20));
                    foreach (var r in renderers)
                    {
                        var mesh = r is SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<MeshFilter>().sharedMesh;
                        Assert.IsNotNull(mesh, r.name);
                        foreach (var v in mesh.vertices)
                            Assert.IsTrue(!float.IsNaN(v.x + v.y + v.z) && v.magnitude < 3, $"{r.name} at muscle {muscle}");
                    }
                }
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void JacketsAndSkirtsGrowWithTheBody()
        {
            var root = new GameObject("Gown");
            try
            {
                var npc = root.AddComponent<ModularNpc>();
                npc.characterMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Greybox/GB_Player.mat");
                foreach (var (outfit, part) in new[] { (NpcAppearance.Outfit.Blazer, "Blazer"), (NpcAppearance.Outfit.BallGown, "Gown"), (NpcAppearance.Outfit.FurCoat, "Coat skirt") })
                {
                    npc.appearance.clothes = outfit;
                    float Width(float muscle)
                    {
                        npc.muscle = muscle;
                        npc.Refresh();
                        var renderer = root.GetComponentsInChildren<Renderer>().Single(r => r.name == part);
                        var mesh = renderer is SkinnedMeshRenderer s ? s.sharedMesh : renderer.GetComponent<MeshFilter>().sharedMesh;
                        return mesh.vertices.Max(v => v.x);
                    }
                    Assert.Greater(Width(100), Width(0) * 1.08f, part);
                }
            }
            finally { Object.DestroyImmediate(root); }
        }

        // ---------------------------------------------------------------- where they live

        [Test]
        public void TheLaterAreasHaveTheirPeople()
        {
            CollectionAssert.AreEquivalent(new[] { "bernard", "ingrid", "otis", "bibi", "mo", "norman" },
                Roster.Customers.Where(c => c.Area == TownArea.MapleHeights).Select(c => c.Id));
            CollectionAssert.AreEquivalent(new[] { "viktor", "beatrix", "reginald", "odette", "barnaby", "contessa" },
                Roster.Customers.Where(c => c.Area == TownArea.CrownPark).Select(c => c.Id));
            foreach (var c in Roster.Customers.Take(8)) Assert.AreEqual(TownArea.Burrows, c.Area, c.name);
            foreach (var c in Roster.Customers)
            {
                Assert.AreEqual(TownArea.Burrows, TownAreas.At(c.HomePosition), c.name);
                if (c.Area == TownArea.Burrows) continue;
                Assert.AreEqual(c.Area, TownAreas.At(c.AreaHangout), c.name);
                StringAssert.Contains(c.Area == TownArea.CrownPark ? " Crown " : " Maple ", c.HomeAddress);
            }
        }

        [Test]
        public void HangoutsSpotsAndStrollersAreOnThePavementAndApart()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Burrows.unity", OpenSceneMode.Single);
            try
            {
                var residents = Roster.Customers.Where(c => c.Area != TownArea.Burrows).ToList();
                var places = residents.ToDictionary(c => c.name, c => c.AreaHangout);
                foreach (var citizen in Object.FindObjectsByType<CitizenNpc>().Where(c => c.CitizenIndex >= 10))
                    places.Add(citizen.name, citizen.transform.position);
                Assert.AreEqual(26, places.Count);
                var spots = Object.FindObjectsByType<MeetingSpot>();
                Assert.AreEqual(3, spots.Count(s => s.Area == TownArea.MapleHeights));
                Assert.AreEqual(3, spots.Count(s => s.Area == TownArea.CrownPark));
                Assert.AreEqual(1, spots.Count(s => s.Area == TownArea.Harbour));
                Assert.AreEqual(1, spots.Count(s => s.Area == TownArea.Ministry));
                foreach (var spot in spots) places.Add(spot.DisplayName, spot.transform.position);
                var doors = Doorway.All().ToList();
                foreach (var (name, place) in places)
                {
                    Assert.IsTrue(NavMesh.SamplePosition(place, out var hit, 1.6f, NavMesh.AllAreas), name);
                    var path = new NavMeshPath();
                    NavMesh.CalculatePath(hit.position, Roster.Get(0).HomePosition, NavMesh.AllAreas, path);
                    Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, name);
                }
                foreach (var a in residents)
                {
                    foreach (var door in doors) Assert.Greater(Vector3.Distance(a.AreaHangout, door.Position), 4, a.name);
                    foreach (var b in residents)
                        if (a != b) Assert.Greater(Vector3.Distance(a.AreaHangout, b.AreaHangout), 7, a.name + " and " + b.name);
                }
            }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        }

        [Test]
        public void SavedMeetingSpotsKeepTheirNumbers()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/_Project/Scenes/Burrows.unity");
            try
            {
                var director = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SalesDirector>(true)).Single();
                var spots = new SerializedObject(director).FindProperty("m_Spots");
                var names = Enumerable.Range(0, spots.arraySize).Select(i => ((MeetingSpot)spots.GetArrayElementAtIndex(i).objectReferenceValue).DisplayName);
                CollectionAssert.AreEqual(new[]
                {
                    "Bin Alley", "The Broken Vending Machine", "Behind the Laundrette", "Maple Heights fountain", "Crown Park Golden Broccoli",
                    "Inside the Maple Heights arch", "Maple Square's west hedge", "Inside the Crown Park gates", "Behind the Minister's hedge",
                    "Under the harbour crane", "Under Thyme's statue",
                }, names);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        // ---------------------------------------------------------------- closed gates

        [Test]
        public void FriendsWaitInTheBurrowsUntilTheirAreaOpens()
        {
            var beatrix = Who("beatrix");
            Assert.AreEqual(beatrix.HomePosition, beatrix.Hangout(known: true, areaOpen: false), "an older save");
            Assert.AreEqual(beatrix.AreaHangout, beatrix.Hangout(true, true));
            Assert.AreEqual(beatrix.AreaHangout, beatrix.Hangout(false, false), "a stranger, behind the gate");
            var kevin = Who("kevin");
            Assert.AreEqual(kevin.HomePosition, kevin.Hangout(true, true));
        }

        [Test]
        public void AnIntroductionWaitsForTheGateAndIsNotLost()
        {
            var gary = Who("gary");
            bool Open(CustomerDefinition c) => c.Area != TownArea.CrownPark;
            CollectionAssert.IsEmpty(SalesRules.NewReferrals(gary, 100, 0, Open).Where(i => gary.Referrals[i].Customer.Area == TownArea.CrownPark));
            CollectionAssert.IsSubsetOf(new[] { "viktor", "reginald" },
                SalesRules.NewReferrals(gary, 100, 0, _ => true).Select(i => gary.Referrals[i].Customer.Id));
        }

        [TestCase(TownArea.Burrows)]
        [TestCase(TownArea.MapleHeights)]
        [TestCase(TownArea.CrownPark)]
        public void EverybodyInTheOpenAreasCanBeMet(TownArea opened)
        {
            bool Open(CustomerDefinition c) => c.Area <= opened;
            var met = new HashSet<CustomerDefinition>(Roster.Customers.Where(c => c.KnownAtStart));
            var queue = new Queue<CustomerDefinition>(met);
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                foreach (var i in SalesRules.NewReferrals(c, 100, 0, Open))
                    if (met.Add(c.Referrals[i].Customer)) queue.Enqueue(c.Referrals[i].Customer);
            }
            CollectionAssert.AreEquivalent(Roster.Customers.Where(Open), met);
        }

        [Test]
        public void NothingIsOpenWithoutAGame()
        {
            Assert.IsTrue(TownAreas.IsOpen(TownArea.Burrows));
            Assert.IsFalse(TownAreas.IsOpen(TownArea.MapleHeights));
            Assert.IsFalse(TownAreas.IsOpen(TownArea.CrownPark));
        }

        [Test]
        public void ALongWalkStartsEarlier()
        {
            var s = ScriptableObject.CreateInstance<SalesSettings>();
            try
            {
                Assert.AreEqual(s.TravelLeadHours, SalesRules.TravelLead(10, s));
                Assert.AreEqual(2, SalesRules.TravelLead(200, s), .001f);
                var order = new Order { Id = 1, State = OrderState.Accepted, SpotIndex = 0, WindowStart = 1, WindowEnd = 1.2 };
                var leave = 1 - SalesRules.Hours(1);
                Assert.IsFalse(SalesRules.CustomerShouldBeAtMeeting(order, leave, s));
                Assert.IsTrue(SalesRules.CustomerShouldBeAtMeeting(order, leave, s, 200));
            }
            finally { Object.DestroyImmediate(s); }
        }
    }
}
