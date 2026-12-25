using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Heist;
using ProteinUnderground.Law;
using ProteinUnderground.Progress;
using ProteinUnderground.Sales;
using ProteinUnderground.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace ProteinUnderground.Tests
{
    /// <summary>The Ministry Quarter: its gate and its locks, a night on television, Thyme's steak, and that everybody can walk there.</summary>
    public class MinistryTests
    {
        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>($"Assets/_Project/Data/{path}.asset");
        static IEnumerable<MinistryDoorKind> Doors => Enum.GetValues(typeof(MinistryDoorKind)).Cast<MinistryDoorKind>();

        // ---------------------------------------------------------------- the gate and the locks

        [Test]
        public void TheGateOpensAtTheLastRankAndStaysOpen()
        {
            Assert.AreEqual(Load<ProgressSettings>("Progress/ProgressSettings").Ranks.Count - 1, ProgressRules.MinistryRank);
            Assert.IsFalse(ProgressRules.OpensMinistry(ProgressRules.MinistryRank - 1, false));
            Assert.IsTrue(ProgressRules.OpensMinistry(ProgressRules.MinistryRank, false));
            Assert.IsTrue(ProgressRules.OpensMinistry(0, true), "losing reputation doesn't lock it again");
        }

        [Test]
        public void ByDayOnlyTheLobbyIsOpen()
        {
            foreach (var door in Doors)
            {
                Assert.AreEqual(door == MinistryDoorKind.Front, MinistryRules.IsOpen(0, door, false), door.ToString());
                Assert.AreEqual(MinistryAnswer.Closed, MinistryRules.Try(door, false, false, true, 100, out var loud), door.ToString());
                Assert.IsFalse(loud);
            }
        }

        [Test]
        public void AfterCurfewThereAreThreeWaysIn()
        {
            Assert.IsFalse(MinistryRules.IsOpen(0, MinistryDoorKind.Front, true));
            Assert.IsTrue(MinistryRules.IsOpen(0, MinistryDoorKind.Staff, true), "whoever hid in the lobby can walk on, and so can the guard");
            foreach (var door in new[] { MinistryDoorKind.Back, MinistryDoorKind.Studio, MinistryDoorKind.Office })
            {
                Assert.AreEqual(MinistryAnswer.Ok, MinistryRules.Try(door, true, false, true, 0, out var loud), $"{door} with the key");
                Assert.IsFalse(loud);
                Assert.AreEqual(MinistryAnswer.DoorHolds, MinistryRules.Try(door, true, false, false, MinistryRules.DoorMuscle - 1, out _), $"{door} with thin arms");
                Assert.AreEqual(MinistryAnswer.Ok, MinistryRules.Try(door, true, false, false, MinistryRules.DoorMuscle, out loud), $"{door} with a shoulder");
                Assert.IsTrue(loud);
            }
            Assert.AreEqual(MinistryAnswer.Closed, MinistryRules.Try(MinistryDoorKind.Front, true, false, true, 100, out _), "not through the front");
            Assert.AreEqual(MinistryAnswer.NoHandle, MinistryRules.Try(MinistryDoorKind.FireExit, true, false, true, 100, out _));
        }

        [Test]
        public void NobodyIsLockedIn()
        {
            foreach (var door in Doors)
            {
                Assert.AreEqual(MinistryAnswer.Ok, MinistryRules.Try(door, true, true, false, 0, out var loud), door.ToString());
                Assert.IsFalse(loud);
                if (door != MinistryDoorKind.Bookcase)
                    Assert.AreEqual(MinistryAnswer.Ok, MinistryRules.Try(door, false, true, false, 0, out _), $"{door} by day");
            }
        }

        [Test]
        public void ADoorStaysOpenUntilTheLocksAreChanged()
        {
            var doors = 1 << (int)MinistryDoorKind.Office;
            Assert.IsTrue(MinistryRules.IsOpen(doors, MinistryDoorKind.Office, true));
            Assert.IsFalse(MinistryRules.IsOpen(doors, MinistryDoorKind.Studio, true));
        }

        [Test]
        public void InsideIsTheSideWithTheHandle()
        {
            var steps = new Dictionary<MinistryDoorKind, Vector3>
            {
                [MinistryDoorKind.Front] = Vector3.left, [MinistryDoorKind.Staff] = Vector3.left, [MinistryDoorKind.Back] = Vector3.forward,
                [MinistryDoorKind.Office] = Vector3.left, [MinistryDoorKind.Studio] = Vector3.back, [MinistryDoorKind.FireExit] = Vector3.right,
            };
            foreach (var (door, inwards) in steps)
            {
                Assert.IsTrue(Ministry.IsInside(door, Ministry.DoorPoint(door) + inwards), door.ToString());
                Assert.IsFalse(Ministry.IsInside(door, Ministry.DoorPoint(door) - inwards), door.ToString());
            }
        }

        // ---------------------------------------------------------------- on air

        [Test]
        public void TheTruthPaysMoreWhenYouHaveSeenTheSteak()
        {
            Assert.Greater(MinistryRules.Reputation(CrewMessage.Truth, true), MinistryRules.Reputation(CrewMessage.Truth, false));
            Assert.Greater(MinistryRules.Resistance(CrewMessage.Truth, true), MinistryRules.Resistance(CrewMessage.Truth, false));
            Assert.AreEqual(0, MinistryRules.Resistance(CrewMessage.Advert, true), "an advert is only business");
            Assert.AreEqual(0, MinistryRules.Reputation(CrewMessage.None, true));
            Assert.Less(MinistryRules.AlarmSeconds, MinistryRules.AirSeconds, "you hear them coming before you're done");
        }

        [Test]
        public void OneBroadcastNeverRepealsAFreshDecreeByItself()
        {
            Assert.AreEqual(0, MinistryRules.RepealSteps(0));
            for (var goal = 2; goal < 30; goal++)
                Assert.That(MinistryRules.RepealSteps(goal), Is.InRange(1, goal - 1));
        }

        [Test]
        public void EveryScreenSaysSomethingThatFits()
        {
            foreach (var message in new[] { CrewMessage.Truth, CrewMessage.Advert })
            foreach (var steak in new[] { false, true })
                for (var slot = -2; slot < 12; slot++)
                {
                    var lines = MinistryRules.Slogan(message, steak, slot).Split('\n');
                    Assert.That(lines.Length, Is.InRange(1, 3));
                    Assert.That(lines, Has.All.Matches<string>(l => l.Length is > 0 and <= 16));
                }
            StringAssert.Contains("STEAK", MinistryRules.Slogan(CrewMessage.Truth, true, 0));
        }

        // ---------------------------------------------------------------- the freezer

        [Test]
        public void ThereIsACrateForThinArmsToo()
        {
            for (var crew = 1; crew <= 4; crew++)
                Assert.That(MinistryRules.Crates(crew), Is.InRange(crew + 1, MinistryRules.MostCrates));
            var kg = HeistRules.UnitKg("steak", 65);
            Assert.AreEqual(HeistAnswer.Ok, HeistRules.CanLift(0, 0, 0, MinistryRules.Steaks(0, kg) * kg));
            Assert.AreEqual(HeistAnswer.TooHeavy, HeistRules.CanLift(0, 0, 0, MinistryRules.Steaks(1, kg) * kg));
        }

        [Test]
        public void SteakIsLastInTheCatalogueAndNobodySellsIt()
        {
            var catalog = Load<ProductCatalog>("ProductCatalog");
            var steak = catalog.Get(25);
            Assert.AreEqual("steak", steak.Id, "saves store positions: the old products stay put");
            Assert.IsTrue(MinistryDirector.IsSteak(steak));
            Assert.IsTrue(steak.IsContraband);
            Assert.AreEqual("1 steak", steak.FormatAmount(1));
            Assert.AreEqual("7 steaks", steak.FormatAmount(7), "not steaks of steak");
            Assert.AreEqual(steak.BaseSellPrice, catalog.Products.Take(26).Where(p => p.Id is not ("steroids" or "peptides")).Max(p => p.BaseSellPrice),
                "the best thing in town to eat; only what comes out of Dmitri's cold box and the lab is dearer");
            foreach (var guid in AssetDatabase.FindAssets("t:VendorDefinition"))
                Assert.IsFalse(AssetDatabase.LoadAssetAtPath<VendorDefinition>(AssetDatabase.GUIDToAssetPath(guid)).Offers.Exists(o => o.Product == steak));
            Assert.AreEqual(4, Load<CustomerRoster>("CustomerRoster").Customers.Count(c => c.WantedProducts.Contains(steak)));
        }

        // ---------------------------------------------------------------- saves

        [Test]
        public void TheMinistryIsSaved()
        {
            var loaded = SaveRules.FromJson(SaveRules.ToJson(new SaveData
            {
                MinistryUnlocked = true,
                Ministry = new MinistrySave { Doors = 0b1010, Key = true, NextAir = 7, NextDesk = 8, NextFile = 9, NextSteak = 10, Message = 2, MessageUntil = 6.5, SawSteak = true, SteakUntil = 9.25 },
            }));
            Assert.IsTrue(loaded.MinistryUnlocked);
            Assert.AreEqual(0b1010, loaded.Ministry.Doors);
            Assert.IsTrue(loaded.Ministry.Key && loaded.Ministry.SawSteak);
            CollectionAssert.AreEqual(new[] { 7, 8, 9, 10 }, new[] { loaded.Ministry.NextAir, loaded.Ministry.NextDesk, loaded.Ministry.NextFile, loaded.Ministry.NextSteak });
            Assert.AreEqual(6.5, loaded.Ministry.MessageUntil);
            Assert.AreEqual(9.25, loaded.Ministry.SteakUntil);
        }

        // ---------------------------------------------------------------- the place

        [Test]
        public void TheQuarterIsWestOfMapleHeights()
        {
            foreach (var place in new[] { Ministry.GatePoint, Ministry.StatuePoint, Ministry.DeskPoint, Ministry.MicPoint, Ministry.CrateSpot(0), Ministry.StudioStation })
                Assert.AreEqual(TownArea.Ministry, TownAreas.At(place), place.ToString());
            Assert.AreEqual(TownArea.MapleHeights, TownAreas.At(new Vector3(-14, 0, 126)), "the meeting spot at the hedge");
            Assert.AreEqual(TownArea.Burrows, TownAreas.At(new Vector3(-45, 0, 25)));
        }

        /// <summary>Everybody can walk to everything, nobody fits in the gaps, and there is nothing solid in a doorway.</summary>
        [Test]
        public void TheBuildingsAreSolidAndTheirDoorwaysAreNot()
        {
            var go = new GameObject("Ministry under test");
            try
            {
                go.AddComponent<Ministry>().Rebuild();
                Physics.SyncTransforms();
                var boxes = go.GetComponentsInChildren<BoxCollider>().Where(b => b.enabled && !b.isTrigger).ToList();
                bool Blocked(Vector3 foot, float half) => boxes.Any(b =>
                    b.bounds.Intersects(new Bounds(foot + Vector3.up * 1.05f, new Vector3(half * 2f, 1.6f, half * 2f))));
                foreach (var door in Doors)
                {
                    var at = Ministry.DoorPoint(door);
                    var across = door is MinistryDoorKind.Back or MinistryDoorKind.Studio or MinistryDoorKind.Bookcase ? Vector3.forward : Vector3.right;
                    for (var d = -1f; d <= 1f; d += .25f)
                        Assert.IsFalse(Blocked(at + across * d, .35f), $"{door} at {d}");
                }
                for (var i = 0; i < MinistryRules.MostCrates; i++)
                    Assert.IsFalse(Blocked(Ministry.CrateSpot(i), .3f), $"crate {i}");
                Assert.IsTrue(Blocked(new Vector3(-93.7f, 0, 125), .1f), "between the headquarters and the wall");
                Assert.IsTrue(Blocked(new Vector3(-88, 0, 113), .1f), "a room nobody uses is not a hole");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void ThePaintingsStayInTheirFramesAndTheLetteringOnItsSigns()
        {
            var go = new GameObject("Ministry under test");
            try
            {
                go.AddComponent<Ministry>().Rebuild();
                var paintings = go.GetComponentsInChildren<Transform>().Where(t => t.name == "Portrait of Minister Thyme").ToList();
                Assert.AreEqual(6, paintings.Count);
                foreach (var painting in paintings)
                {
                    var frame = painting.GetComponentsInChildren<MeshRenderer>().Single(r => r.name == "Canvas and frame").bounds;
                    frame.Expand(.01f);
                    foreach (var paint in painting.Find("Oils").GetComponentsInChildren<MeshFilter>())
                    foreach (var v in paint.sharedMesh.vertices)
                    {
                        var p = paint.transform.TransformPoint(v);
                        Assert.IsTrue(p.y > frame.min.y && p.y < frame.max.y, $"{paint.name} at {p}");
                        Assert.IsTrue(p.x > frame.min.x - .2f && p.x < frame.max.x + .2f && p.z > frame.min.z - .2f && p.z < frame.max.z + .2f, $"{paint.name} at {p}");
                    }
                }
                Assert.Greater(go.GetComponentsInChildren<MeshRenderer>().Count(r => r.name == "Ministry sign"), 20);
                var one = MinistryRules.TextSize("YARD", .02f);
                var two = MinistryRules.TextSize("YARD\nBACK YARD", .02f);
                Assert.Greater(two.x, one.x);
                Assert.AreEqual(one.y * 2f, two.y, .001f);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheRankListMentionsTheMinistry() => StringAssert.Contains("Ministry Quarter",
            Load<ProgressSettings>("Progress/ProgressSettings").Ranks[ProgressRules.MinistryRank].Unlocks);

        [Test]
        public void Statue_HasItsFourMetals_StandsOnItsSoles_AndFitsItsPlinth()
        {
            var mesh = Resources.Load<Mesh>("ThymeStatue");
            Assert.That(mesh, Is.Not.Null);
            Assert.That(mesh.subMeshCount, Is.EqualTo(4), "bronze, dark, gold, patina: needs ThymeStatue.mtl next to the OBJ");
            var parts = Enumerable.Range(0, 4).Select(i => mesh.GetSubMesh(i).bounds).ToArray();
            Assert.That(parts[0].min.y, Is.EqualTo(0f).Within(.03f), "bronze has the shoes");
            Assert.That(parts[1].max.y, Is.GreaterThan(6.5f), "dark bronze has the hat");
            Assert.That(parts[2].min.y, Is.LessThan(.6f), "gold has the shoe buckles");
            Assert.That(mesh.GetSubMesh(3).indexCount, Is.LessThan(mesh.GetSubMesh(0).indexCount / 2), "the greenery is the small one");
            Assert.That(mesh.bounds.min.y, Is.EqualTo(0f).Within(.03f));
            Assert.That(mesh.bounds.size.y, Is.EqualTo(7.3f).Within(.2f));
            Assert.That(parts[0].max.z, Is.GreaterThan(0f));
        }

        [Test]
        public void GuardsAndPlayersCanWalkEverywhere()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Burrows.unity", OpenSceneMode.Single);
            try
            {
                Assert.IsNotNull(Object.FindAnyObjectByType<MinistryDirector>());
                var guards = Object.FindObjectsByType<OfficerNpc>().Where(o => o.GuardsMinistry).ToList();
                Assert.AreEqual(3, guards.Count);
                Assert.AreEqual(2, guards.Count(o => o.WorksNights));
                Assert.IsTrue(NavMesh.SamplePosition(new Vector3(0, 0, -20), out var home, 2f, NavMesh.AllAreas));
                foreach (var place in Ministry.SquareRound.Concat(Ministry.HallRound).Concat(Ministry.StudioRound)
                             .Concat(Enumerable.Range(0, MinistryRules.MostCrates).Select(Ministry.CrateSpot))
                             .Append(Ministry.MeetingPoint).Append(Ministry.MicPoint + new Vector3(0, -.9f, -1)).Append(Ministry.DeskPoint + new Vector3(1, -.9f, 0)))
                {
                    var path = new NavMeshPath();
                    Assert.IsTrue(NavMesh.SamplePosition(place, out var to, .8f, NavMesh.AllAreas), place.ToString());
                    NavMesh.CalculatePath(home.position, to.position, NavMesh.AllAreas, path);
                    Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, place.ToString());
                }
            }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        }
    }
}
