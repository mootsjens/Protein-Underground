using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Progress;
using ProteinUnderground.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Tests
{
    /// <summary>The Sewers: the water, what it takes, which grates are open, and that the tunnels hang together.</summary>
    public class SewerTests
    {
        // ---------------------------------------------------------------- the water

        [Test]
        public void OnlyAThunderstormFloodsTheTunnels()
        {
            float Steady(WeatherKind kind) => SewerRules.WaterFor(Weather.For(kind).Rain);
            Assert.AreEqual(SewerRules.DryWater, Steady(WeatherKind.Clear), .001f);
            Assert.Less(Steady(WeatherKind.Drizzle), SewerRules.Rising);
            Assert.That(Steady(WeatherKind.Rain), Is.InRange(SewerRules.Rising, SewerRules.TooDeep - .05f), "wading, but you can still climb down");
            Assert.Greater(Steady(WeatherKind.Thunderstorm), SewerRules.Flood);
        }

        [Test]
        public void TheWaterRisesDuringTheStormAndDrainsAfterIt()
        {
            var storm = Enumerable.Range(6, 2000).First(p => Weather.Forecast(p) == WeatherKind.Thunderstorm
                && Weather.For(Weather.Forecast(p - 1)).Rain == 0 && Weather.For(Weather.Forecast(p + 1)).Rain == 0 && Weather.For(Weather.Forecast(p + 2)).Rain == 0);
            var start = storm / (double)Weather.PeriodsPerDay;
            Assert.AreEqual(SewerRules.DryWater, SewerRules.Water(start), .01f);
            Assert.Less(SewerRules.Water(start + 1 / 24.0), SewerRules.Flood, "there's time to get out");
            Assert.GreaterOrEqual(SewerRules.Water(start + 3.9 / 24.0), SewerRules.Flood);
            Assert.AreEqual(SewerRules.DryWater, SewerRules.Water(start + 8 / 24.0), .01f);
            Assert.That(SewerRules.HoursToFlood(start - 1 / 24.0), Is.InRange(1.5, 4.5));
            Assert.AreEqual(0, SewerRules.HoursToFlood(start + 3.9 / 24.0));
        }

        [Test]
        public void TheFloodTakesYouInTheTunnelsButNotInThePumpRoom()
        {
            var ledge = new Vector3(0, SewerRules.Ledge, 0);
            var channel = new Vector3(0, SewerRules.Bottom, 0);
            var water = SewerRules.WaterFor(1);
            Assert.IsTrue(SewerRules.Sweeps(ledge, water));
            Assert.IsTrue(SewerRules.Sweeps(channel, water));
            Assert.IsFalse(SewerRules.Sweeps(Sewers.StationPoint, water), "wait it out up there");
            Assert.IsFalse(SewerRules.Sweeps(channel, SewerRules.WaterFor(Weather.For(WeatherKind.Rain).Rain)));
            Assert.AreEqual(0, SewerRules.Depth(ledge, SewerRules.DryWater), "dry feet on the side");
            Assert.AreEqual(SewerRules.DryWater, SewerRules.Depth(channel, SewerRules.DryWater), .001f);
            Assert.AreEqual(0, SewerRules.Depth(Vector3.zero, water), "the street stays dry");
        }

        [Test]
        public void NobodySprintsThroughTheChannelEvenInDryWeather()
        {
            // A CharacterController floats its skin (4 cm) above the floor.
            var feet = new Vector3(0, SewerRules.Bottom + .04f, 0);
            Assert.Greater(SewerRules.Depth(feet, SewerRules.DryWater), WillowPond.NoSprint);
            Assert.Less(WillowPond.PaceFor(SewerRules.Depth(feet, SewerRules.DryWater)), 1);
        }

        [Test]
        public void TheFloodTakesAQuarterOfTheBag()
        {
            var bag = new[] { ItemStack.Create(0, 6, 0), ItemStack.Empty, ItemStack.Create(3, 1, 0), ItemStack.Create(4, 2, 0) };
            Assert.AreEqual(3, SewerRules.WashAway(bag));
            Assert.AreEqual(6, bag[0].Quantity);
            Assert.IsTrue(bag[2].IsEmpty && bag[3].IsEmpty);
            Assert.AreEqual(0, SewerRules.WashAway(new[] { ItemStack.Empty }));
            Assert.AreEqual(1, SewerRules.WashAway(new[] { ItemStack.Create(0, 1, 0) }));
        }

        // ---------------------------------------------------------------- grates, the inspector and the strainer

        [Test]
        public void GratesOpenOneByOneAndTheFirstOneAlwaysIs()
        {
            var mask = SewerRules.Clean(0);
            Assert.IsTrue(SewerRules.IsOpen(mask, 0));
            Assert.AreEqual(1, Enumerable.Range(0, Sewers.Grates.Length).Count(i => SewerRules.IsOpen(mask, i)));
            mask = SewerRules.Open(mask, 3);
            Assert.IsTrue(SewerRules.IsOpen(mask, 3));
            Assert.IsFalse(SewerRules.IsOpen(mask, 2));
            Assert.AreEqual((1 << Sewers.Grates.Length) - 1, SewerRules.Clean(-1), "a damaged save opens nothing that isn't there");
        }

        [Test]
        public void TheInspectorGoesHomeAtTenAndWhenItFloods()
        {
            Assert.IsFalse(SewerRules.InspectorOnShift(7.5, .1f));
            Assert.IsTrue(SewerRules.InspectorOnShift(12, .1f));
            Assert.IsFalse(SewerRules.InspectorOnShift(12, 1.2f));
            Assert.IsFalse(SewerRules.InspectorOnShift(23, .1f));
        }

        [Test]
        public void TheStrainerFillsUpOvernight()
        {
            Assert.IsTrue(SewerRules.StrainerFull(1, 0));
            Assert.IsFalse(SewerRules.StrainerFull(4, 4));
            Assert.IsTrue(SewerRules.StrainerFull(5, 4));
            for (var day = 1; day < 10; day++)
                Assert.That(SewerRules.Tubs(day), Is.InRange(1, 2));
        }

        [Test]
        public void TheSewersAreSaved()
        {
            var loaded = SaveRules.FromJson(SaveRules.ToJson(new SaveData { SewersKnown = true, SewerGrates = 0b1001, StrainerDay = 6 }));
            Assert.IsTrue(loaded.SewersKnown);
            Assert.AreEqual(0b1001, loaded.SewerGrates);
            Assert.AreEqual(6, loaded.StrainerDay);
        }

        // ---------------------------------------------------------------- the layout

        [Test]
        public void EveryTunnelIsStraightAndEveryLadderIsConnected()
        {
            foreach (var (a, b) in Sewers.Tunnels)
            {
                var d = Sewers.Nodes[a] - Sewers.Nodes[b];
                Assert.IsTrue(d.x == 0 || d.y == 0, $"{a} to {b}");
                Assert.Greater(d.magnitude, Sewers.Half * 2 + 2);
            }
            var reached = new HashSet<int> { 0 };
            for (var i = 0; i < Sewers.Nodes.Length; i++)
                foreach (var (a, b) in Sewers.Tunnels)
                    if (reached.Contains(a) || reached.Contains(b)) { reached.Add(a); reached.Add(b); }
            Assert.AreEqual(Sewers.Nodes.Length, reached.Count);
        }

        [Test]
        public void TheRoadGrateIsPastTheCheckpointAndTheFirstIsInTown()
        {
            Assert.Less(Sewers.TopExit(Sewers.Outfall).z, -70f);
            Assert.That(Sewers.TopExit(0).x, Is.InRange(30.5f, 34.5f), "in the alley, not in a wall");
            for (var i = 0; i < Sewers.Grates.Length; i++)
            {
                Assert.IsFalse(SewerRules.Below(Sewers.TopExit(i)));
                Assert.IsTrue(SewerRules.Below(Sewers.LadderFoot(i)));
            }
        }

        [Test]
        public void SignsPointToTheNearestGrates()
        {
            CollectionAssert.AreEqual(new[] { 2 }, SewerRules.Leads(1, 2), "only the rail yard is east");
            CollectionAssert.AreEqual(new[] { 3 }, SewerRules.Leads(9, 10));
            Assert.AreEqual(0, SewerRules.Leads(3, 1)[0], "the lock-up is the nearest one east of the pump room");
        }

        [Test]
        public void NobodyGetsStuckBehindThePumps()
        {
            var go = new GameObject("Sewers under test");
            try
            {
                var sewers = go.AddComponent<Sewers>();
                sewers.Rebuild();
                Physics.SyncTransforms();
                // Half a player wide: whoever fits in here with a squeeze does not get out again.
                bool Blocked(float x, float z)
                {
                    var foot = Sewers.StationPoint + new Vector3(x - 2.9f, 0f, z - 6.8f);
                    return go.GetComponentsInChildren<BoxCollider>().Any(b => b.bounds.Contains(foot + Vector3.up * .5f));
                }
                Assert.IsFalse(Blocked(2.9f, 6.8f), "where the inspector stands");
                Assert.IsTrue(Blocked(0f, 7.3f), "between the pumps");
                Assert.IsTrue(Blocked(1.1f, 8.7f), "behind the pumps");
                Assert.IsTrue(Blocked(-4.7f, 6.6f), "beside the Great Ratsby");
                Assert.IsTrue(Blocked(-4.8f, 3.4f), "beside the strainer");
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ---------------------------------------------------------------- the scene

        [Test]
        public void TheRankListMentionsTheSewers() => StringAssert.Contains("Sewers",
            AssetDatabase.LoadAssetAtPath<ProgressSettings>("Assets/_Project/Data/Progress/ProgressSettings.asset").Ranks[SewerRules.Rank].Unlocks);

        [Test]
        public void TheInspectorCanWalkEverywhereBelowAndNobodyWalksDown()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Burrows.unity", OpenSceneMode.Single);
            try
            {
                Assert.IsNotNull(Object.FindAnyObjectByType<SewerDirector>());
                Assert.AreEqual(1, Object.FindObjectsByType<OfficerNpc>().Count(o => o.IsSewerInspector));
                Assert.IsTrue(NavMesh.SamplePosition(Sewers.StationPoint, out var station, 1f, NavMesh.AllAreas));
                foreach (var place in Sewers.Round.Concat(Enumerable.Range(0, Sewers.Grates.Length).Select(Sewers.LadderFoot)))
                {
                    var path = new NavMeshPath();
                    Assert.IsTrue(NavMesh.SamplePosition(place, out var to, 1f, NavMesh.AllAreas), place.ToString());
                    NavMesh.CalculatePath(station.position, to.position, NavMesh.AllAreas, path);
                    Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, place.ToString());
                }
                var up = new NavMeshPath();
                Assert.IsTrue(NavMesh.SamplePosition(new Vector3(0, 0, -20), out var street, 2f, NavMesh.AllAreas));
                NavMesh.CalculatePath(station.position, street.position, NavMesh.AllAreas, up);
                Assert.AreNotEqual(NavMeshPathStatus.PathComplete, up.status);
            }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        }
    }
}
