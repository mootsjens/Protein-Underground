using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ProteinUnderground.Economy;
using ProteinUnderground.Player;
using ProteinUnderground.Progress;
using ProteinUnderground.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProteinUnderground.Tests
{
    /// <summary>The jail, the street finds, the meeting spots, the checkpoint and what you hold: new to look at, the same to bump into.</summary>
    public class RefinedModelTests
    {
        const BindingFlags k_Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        // Every solid and trigger box as it was before the models: where its object stands, and its centre and size in metres.
        static readonly (string path, bool trigger, Vector3 at, Vector3 centre, Vector3 size)[] k_Boxes =
        {
            ("AdditiveSpots/Find_ancient_creatine_2/Locker", false, new(73, 0.3f, 26), new(0, 0, 0), new(1, 0.6f, 0.5f)),
            ("AdditiveSpots/Find_ancient_creatine_2", true, new(73, 0, 26), new(0, 0.7f, 0), new(1.1f, 1.4f, 1.1f)),
            ("AdditiveSpots/Find_ancient_creatine_3/Locker", false, new(-32, 0.31f, 14), new(0, 0, 0), new(1, 0.6f, 0.5f)),
            ("AdditiveSpots/Find_ancient_creatine_3", true, new(-32, 0.01f, 14), new(0, 0.7f, 0), new(1.1f, 1.4f, 1.1f)),
            ("AdditiveSpots/Find_bee_pollen_0/Box", false, new(13, 0.47f, -167), new(0, 0, 0), new(0.6f, 0.7f, 0.5f)),
            ("AdditiveSpots/Find_bee_pollen_0", true, new(13, 0.02f, -167), new(0, 0.7f, 0), new(1.1f, 1.4f, 1.1f)),
            ("AdditiveSpots/Find_bee_pollen_1/Box", false, new(47, 0.47f, -167), new(0, 0, 0), new(0.6f, 0.7f, 0.5f)),
            ("AdditiveSpots/Find_bee_pollen_1", true, new(47, 0.02f, -167), new(0, 0.7f, 0), new(1.1f, 1.4f, 1.1f)),
            ("AdditiveSpots/Find_glow_moss_4/Kerb", false, new(32, 0.07f, 44), new(0, 0, 0), new(0.9f, 0.12f, 0.9f)),
            ("AdditiveSpots/Find_glow_moss_4", true, new(32, 0.01f, 44), new(0, 0.7f, 0), new(1.1f, 1.4f, 1.1f)),
            ("AdditiveSpots/Find_glow_moss_5/Kerb", false, new(-32, 0.07f, -44), new(0, 0, 0), new(0.9f, 0.12f, 0.9f)),
            ("AdditiveSpots/Find_glow_moss_5", true, new(-32, 0.01f, -44), new(0, 0.7f, 0), new(1.1f, 1.4f, 1.1f)),
            ("Greybox/Jail/Awning", false, new(-47, 3.3f, 32.3f), new(0, 0, 0), new(4, 0.15f, 1.4f)),
            ("Greybox/Jail/Bucket", false, new(-49.7f, 0.25f, 48.1f), new(0, 0, 0), new(0.5f, 0.5f, 0.5f)),
            ("Greybox/Jail/Bunk", false, new(-54.8f, 0.35f, 47.4f), new(0, 0, 0), new(1.6f, 0.7f, 2.4f)),
            ("Greybox/Jail/CellBars/Rail_Bottom", false, new(-49, 0.15f, 45.8f), new(0, 0, 0), new(0.1f, 0.1f, 5.6f)),
            ("Greybox/Jail/CellBars/Rail_Bottom", false, new(-52.3f, 0.15f, 43), new(0, 0, 0), new(6.6f, 0.1f, 0.1f)),
            ("Greybox/Jail/CellBars/Rail_Top", false, new(-49, 4.2f, 45.8f), new(0, 0, 0), new(0.1f, 0.1f, 5.6f)),
            ("Greybox/Jail/CellBars/Rail_Top", false, new(-52.3f, 4.2f, 43), new(0, 0, 0), new(6.6f, 0.1f, 0.1f)),
            ("Greybox/Jail/DoorLintel", false, new(-47, 3.9f, 33.2f), new(0, 0, 0), new(2.8f, 1.2f, 0.4f)),
            ("Greybox/Jail/FilingCabinet", false, new(-38.7f, 0.9f, 48), new(0, 0, 0), new(0.9f, 1.8f, 0.7f)),
            ("Greybox/Jail/Floor", false, new(-47, 0.03f, 41), new(0, 0, 0), new(18, 0.06f, 16)),
            ("Greybox/Jail/FrontDesk", false, new(-43.5f, 0.55f, 38.5f), new(0, 0, 0), new(3, 1.1f, 0.9f)),
            ("Greybox/Jail/Roof", false, new(-47, 4.7f, 41), new(0, 0, 0), new(18.6f, 0.4f, 16.6f)),
            ("Greybox/Jail/TipBox", false, new(-44.8f, 0.6f, 33.7f), new(0, 0, 0), new(0.6f, 1.2f, 0.5f)),
            ("Greybox/Jail/Wall_E", false, new(-38.2f, 2.25f, 41), new(0, 0, 0), new(0.4f, 4.5f, 16)),
            ("Greybox/Jail/Wall_N", false, new(-47, 2.25f, 48.8f), new(0, 0, 0), new(18, 4.5f, 0.4f)),
            ("Greybox/Jail/Wall_S_East", false, new(-41.8f, 2.25f, 33.2f), new(0, 0, 0), new(7.6f, 4.5f, 0.4f)),
            ("Greybox/Jail/Wall_S_West", false, new(-52.2f, 2.25f, 33.2f), new(0, 0, 0), new(7.6f, 4.5f, 0.4f)),
            ("Greybox/Jail/Wall_W", false, new(-55.8f, 2.25f, 41), new(0, 0, 0), new(0.4f, 4.5f, 16)),
            ("Greybox/TownWall/Checkpoint/BarrierArm", false, new(-1.5f, 1.1f, -65), new(0, 0, 0), new(5.5f, 0.2f, 0.2f)),
            ("Greybox/TownWall/Checkpoint/BarrierPost", false, new(-4.3f, 0.6f, -65), new(0, 0, 0), new(0.4f, 1.2f, 0.4f)),
            ("Greybox/TownWall/Checkpoint/Booth_E", false, new(5.5f, 1.6f, -64), new(0, 0, 0), new(3, 3.2f, 3)),
            ("Greybox/TownWall/Checkpoint/Booth_W", false, new(-5.5f, 1.6f, -64), new(0, 0, 0), new(3, 3.2f, 3)),
            ("Greybox/TownWall/Checkpoint/CanopyPillar_E", false, new(6.7f, 2.6f, -66.2f), new(0, 0, 0), new(0.4f, 5.2f, 0.4f)),
            ("Greybox/TownWall/Checkpoint/CanopyPillar_W", false, new(-6.7f, 2.6f, -66.2f), new(0, 0, 0), new(0.4f, 5.2f, 0.4f)),
            ("Greybox/TownWall/Checkpoint/Canopy", false, new(0, 5.2f, -64), new(0, 0, 0), new(14, 0.4f, 5)),
            ("Sales/MeetingSpots/Spot_Behind the Laundrette/Prop", false, new(33.9f, 1.2f, -44.5f), new(0, 0, 0), new(0.8f, 0.8f, 0.8f)),
            ("Sales/MeetingSpots/Spot_Behind the Laundrette/Prop", false, new(33.9f, 0.4f, -44.5f), new(0, 0, 0), new(0.9f, 0.8f, 0.9f)),
            ("Sales/MeetingSpots/Spot_Bin Alley/Prop", false, new(-31.1f, 0.6f, -43.5f), new(0, 0, 0), new(1, 1.2f, 0.8f)),
            ("Sales/MeetingSpots/Spot_Bin Alley/Prop", false, new(-31.1f, 0.6f, -44.6f), new(0, 0, 0), new(1, 1.2f, 0.8f)),
            ("Sales/MeetingSpots/Spot_The Broken Vending Machine/Prop", false, new(-31, 1, 0), new(0, 0, 0), new(0.8f, 2, 1.1f)),
        };

        static string PathOf(Transform t) => t.parent ? PathOf(t.parent) + "/" + t.name : t.name;

        static void InBurrows(Action check)
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Burrows.unity", OpenSceneMode.Single);
            try { check(); }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        }

        static void Draw(GeneratedModel model) => typeof(GeneratedModel).GetMethod("RebuildModel", k_Any).Invoke(model, null);
        static bool Seen(Renderer renderer) => renderer.enabled && !renderer.forceRenderingOff;

        static List<string> PlainBlocks(Transform root) => (
            from filter in root.GetComponentsInChildren<MeshFilter>(true)
            let renderer = filter.GetComponent<MeshRenderer>()
            where renderer && Seen(renderer) && filter.sharedMesh && filter.gameObject.activeSelf
                  && AssetDatabase.GetAssetPath(filter.sharedMesh).StartsWith("Library/")
            select PathOf(filter.transform)).ToList();

        static void OnlyTheModelShows(StreetPiece piece)
        {
            Draw(piece);
            var beside = piece.kind is StreetPiece.Kind.Tubs or StreetPiece.Kind.Counter;
            var plain = PlainBlocks(beside ? piece.transform.parent : piece.transform);
            if (beside) // the person next to it has a model of their own
            {
                var replaced = ((string[][])typeof(StreetPiece).GetField("Blocks", k_Any).GetValue(null))[(int)piece.kind];
                Assert.IsTrue(replaced.All(name => piece.transform.parent.Find(name)), piece.kind.ToString());
                plain.RemoveAll(path => !replaced.Contains(path.Split('/').Last()));
            }
            CollectionAssert.IsEmpty(plain, piece.kind.ToString());
            var model = piece.transform.Find(piece.name + " model");
            Assert.IsNotNull(model, piece.kind.ToString());
            var drawn = model.GetComponentsInChildren<MeshRenderer>(true);
            Assert.IsNotEmpty(drawn, piece.kind.ToString());
            Assert.Less(drawn.Length, 5, piece.kind + " costs too many draw calls");
            CollectionAssert.IsEmpty(model.GetComponentsInChildren<Collider>(true), piece.kind + " is in the way");
        }

        /// <summary>A build only holds the see-through shaders that a saved material asks for: anything else turns milky there.</summary>
        [Test]
        public void GlassLooksTheSameInABuild() => InBurrows(() =>
        {
            static string Look(Material material) => material.shader.name + ": " + string.Join(" ", material.enabledKeywords.Select(k => k.name).OrderBy(k => k));
            var saved = AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Project" })
                .Select(id => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(id))).Select(Look).ToHashSet();
            var story = new GameObject("Story"); // the library is only put there when the game starts; it goes with the scene
            typeof(SteroidWorld).GetMethod("BuildBook", k_Any).Invoke(null, new object[] { story.transform, ScriptableObject.CreateInstance<ProgressSettings>() });
            var panes = new HashSet<StreetPiece.Kind>();
            foreach (var piece in Object.FindObjectsByType<StreetPiece>(FindObjectsInactive.Include))
            {
                Draw(piece);
                var model = piece.transform.Find(piece.name + " model");
                foreach (var material in model.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m && m.renderQueue >= 3000))
                {
                    panes.Add(piece.kind);
                    Assert.IsTrue(saved.Contains(Look(material)), piece.kind + " " + Look(material));
                }
            }
            CollectionAssert.AreEquivalent(new[] { StreetPiece.Kind.Vending, StreetPiece.Kind.LittleLibrary }, panes);
        });

        [Test]
        public void StreetFindsAndSpotsAreModelled() => InBurrows(() =>
        {
            var pieces = Object.FindObjectsByType<StreetPiece>(FindObjectsInactive.Include);
            foreach (var (kind, count) in new[]
                     {
                         (StreetPiece.Kind.Vending, 1), (StreetPiece.Kind.Laundry, 1), (StreetPiece.Kind.BinAlley, 1),
                         (StreetPiece.Kind.Hive, 2), (StreetPiece.Kind.Pollen, 2), (StreetPiece.Kind.Locker, 2), (StreetPiece.Kind.Creatine, 2),
                         (StreetPiece.Kind.Drain, 2), (StreetPiece.Kind.Moss, 2), (StreetPiece.Kind.Glint, 6),
                         (StreetPiece.Kind.Tubs, 1), (StreetPiece.Kind.Counter, 1)
                     })
                Assert.AreEqual(count, pieces.Count(p => p.kind == kind), kind.ToString());
            Assert.IsTrue(pieces.Any(p => p.kind == StreetPiece.Kind.SignBoard && p.name == "SignBoard_CHECKPOINT"));
            foreach (var piece in pieces) Draw(piece); // a find is checked with everything in it
            foreach (var piece in pieces) OnlyTheModelShows(piece);
        });

        [Test]
        public void FindsStillShowWhatThereIsToTake() => InBurrows(() =>
        {
            var spots = Object.FindObjectsByType<Powder.AdditiveSpot>(FindObjectsInactive.Include);
            Assert.AreEqual(6, spots.Length);
            foreach (var spot in spots)
            {
                var goods = (GameObject)typeof(Powder.AdditiveSpot).GetField("m_Goods", k_Any).GetValue(spot);
                var glint = (Transform)typeof(Powder.AdditiveSpot).GetField("m_Glint", k_Any).GetValue(spot);
                Assert.IsNotNull(goods.GetComponent<StreetPiece>(), spot.name);
                Assert.IsTrue(glint.IsChildOf(goods.transform), spot.name + ": the glint has to go when it is taken");
                Assert.AreEqual(StreetPiece.Kind.Glint, glint.GetComponent<StreetPiece>().kind, spot.name);
            }
        });

        [Test]
        public void JailAndCheckpointAreModelled() => InBurrows(() =>
        {
            var jail = GameObject.Find("Greybox/Jail").transform;
            Draw(jail.GetComponent<TownExterior>());
            foreach (var name in TownExterior.JailShell)
            {
                var block = jail.Find(name);
                Assert.IsNotNull(block, name);
                CollectionAssert.IsEmpty(PlainBlocks(block), name);
                foreach (var box in block.GetComponentsInChildren<BoxCollider>(true)) Assert.IsTrue(box.enabled, name);
            }
            foreach (var around in Object.FindObjectsByType<Outskirts>()) Draw(around);
            var gate = GameObject.Find("Greybox/TownWall/Checkpoint").transform;
            foreach (var name in new[] { "Canopy", "CanopyPillar_W", "CanopyPillar_E", "BarrierArm", "BarrierPost" })
                CollectionAssert.IsEmpty(PlainBlocks(gate.Find(name)), name);
        });

        [Test]
        public void CollidersAreExactlyWhatTheyWere() => InBurrows(() =>
        {
            var solid = Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Include).ToLookup(c => PathOf(c.transform));
            foreach (var group in k_Boxes.GroupBy(b => b.path))
            {
                Assert.AreEqual(group.Count(), solid[group.Key].Count(), group.Key);
                foreach (var box in group)
                    Assert.IsTrue(solid[group.Key].Any(c => c.enabled && c.isTrigger == box.trigger
                        && Vector3.Distance(c.transform.position, box.at) < .002f
                        && Vector3.Distance(Vector3.Scale(c.center, c.transform.lossyScale), box.centre) < .002f
                        && Vector3.Distance(Vector3.Scale(c.size, c.transform.lossyScale), box.size) < .002f), box.path + " " + box.at);
            }
            // The bars: 19 along the lobby and 22 along the corridor, all thin and full height.
            var bars = solid["Greybox/Jail/CellBars/Bar"].ToList();
            Assert.AreEqual(41, bars.Count);
            Assert.IsTrue(bars.All(b => b.enabled && Vector3.Distance(Vector3.Scale(b.size, b.transform.lossyScale), new(.07f, 4.5f, .07f)) < .002f));
        });

        [Test]
        public void LittleLibraryAndChemistCrateAreModelled()
        {
            var parent = new GameObject("Steroid test");
            try
            {
                var settings = ScriptableObject.CreateInstance<ProgressSettings>();
                foreach (var build in new[] { "BuildBook", "BuildChemist" })
                    typeof(SteroidWorld).GetMethod(build, k_Any).Invoke(null, new object[] { parent.transform, settings });
                var pieces = parent.GetComponentsInChildren<StreetPiece>(true);
                CollectionAssert.AreEquivalent(new[] { StreetPiece.Kind.ChemistCrate, StreetPiece.Kind.LittleLibrary, StreetPiece.Kind.OldBook }, pieces.Select(p => p.kind));
                foreach (var piece in pieces) OnlyTheModelShows(piece);
                var book = parent.GetComponentInChildren<OldBook>(true).Book;
                Assert.IsTrue(pieces.Single(p => p.kind == StreetPiece.Kind.OldBook).transform.IsChildOf(book.transform), "The book goes when it is taken.");
            }
            finally { Object.DestroyImmediate(parent); }
        }

        /// <summary>The points of what the hand would hold.</summary>
        static Vector3[] InTheHand(string id)
        {
            var hand = new GameObject("Hand");
            var owned = new List<Object>();
            try
            {
                var game = typeof(WristSkin).Assembly;
                var type = game.GetType("ProteinUnderground.World.FarmMesh");
                var m = Activator.CreateInstance(type, hand.transform, owned);
                game.GetType("ProteinUnderground.Player.HandProp").GetMethod("Build", k_Any).Invoke(null, new object[] { m, id });
                type.GetMethod("Batch", k_Any).Invoke(m, new object[] { id, false });
                var filter = hand.GetComponentInChildren<MeshFilter>();
                using var data = MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh);
                using var points = new Unity.Collections.NativeArray<Vector3>(data[0].vertexCount, Unity.Collections.Allocator.Temp);
                data[0].GetVertices(points);
                return points.ToArray();
            }
            finally
            {
                Object.DestroyImmediate(hand);
                foreach (var asset in owned) if (asset) Object.DestroyImmediate(asset);
            }
        }

        [Test]
        public void EverythingYouHoldHasItsOwnModel()
        {
            var ids = AssetDatabase.FindAssets("t:ProductDefinition", new[] { "Assets/_Project" })
                .Select(g => AssetDatabase.LoadAssetAtPath<ProductDefinition>(AssetDatabase.GUIDToAssetPath(g)).Id)
                .Concat(new[] { "cash", "phone", "photo", "yoga_mat:4E957F" }).Distinct().ToList();
            Assert.Greater(ids.Count, 25);
            var seen = new Dictionary<string, string>();
            foreach (var id in ids)
            {
                var points = InTheHand(id);
                Assert.Greater(points.Length, 100, id + " is still a plain shape");
                var min = points.Aggregate(Vector3.Min);
                var max = points.Aggregate(Vector3.Max);
                Assert.That((max - min).magnitude, Is.InRange(.05f, .75f), id + " does not fit a hand");
                var shape = points.Length + ":" + string.Join(" ", points.Where((_, i) => i % 7 == 0).Select(p => p.ToString("F4")));
                Assert.IsFalse(seen.TryGetValue(shape, out var twin), id + " looks just like " + twin);
                seen.Add(shape, id);
            }
        }

        [Test]
        public void WristJoinsForearmAndPalmHoweverTheHandTurns()
        {
            var arm = new GameObject("Arm");
            var mesh = new Mesh();
            try
            {
                var hand = new GameObject("Hand").transform;
                hand.SetParent(arm.transform, false);
                var skin = new GameObject("Wrist").AddComponent<WristSkin>();
                skin.transform.SetParent(arm.transform, false);
                hand.localPosition = new Vector3(0, -.52f, 0);
                int Size(string name) => (int)typeof(WristSkin).GetField(name, k_Any).GetValue(null);
                int sides = Size("Sides"), rows = Size("Rows");
                typeof(WristSkin).GetMethod("Bind", k_Any).Invoke(skin, new object[] { mesh, hand, 1 });
                foreach (var turn in new[] { Vector3.zero, new Vector3(50, 0, 0), new Vector3(-30, 80, 10), new Vector3(20, -120, -25) })
                    foreach (var grown in new[] { 0f, .5f, 1f })
                    {
                        hand.localRotation = Quaternion.Euler(turn);
                        typeof(WristSkin).GetMethod("Grow", k_Any).Invoke(skin, new object[] { grown });
                        var points = mesh.vertices;
                        Assert.AreEqual(sides * rows, points.Length);
                        var rings = Enumerable.Range(0, rows).Select(r => points.Skip(r * sides).Take(sides).ToArray()).ToList();
                        for (int r = 0; r < rings.Count; r++)
                        {
                            var middle = rings[r].Aggregate((a, b) => a + b) / sides;
                            Assert.Greater(rings[r].Min(p => Vector3.Distance(p, middle)), .015f, "pinched at " + turn);
                            if (r == 0) continue;
                            var before = rings[r - 1].Aggregate((a, b) => a + b) / sides;
                            Assert.Less(Vector3.Distance(before, middle), .02f, "a gap at " + turn);
                        }
                    }
            }
            finally { Object.DestroyImmediate(arm); Object.DestroyImmediate(mesh); }
        }

        [Test]
        public void ModelsCleanUpAfterThemselves()
        {
            var crate = new GameObject("Crate");
            try
            {
                var piece = StreetPiece.Dress(crate, StreetPiece.Kind.ChemistCrate);
                Draw(piece);
                var mesh = crate.GetComponentInChildren<MeshFilter>().sharedMesh;
                var paint = crate.GetComponentInChildren<MeshRenderer>().sharedMaterial;
                piece.enabled = false;
                Assert.IsTrue(!mesh && !paint);
                Assert.AreEqual(0, crate.transform.childCount);
            }
            finally { Object.DestroyImmediate(crate); }
        }
    }
}
