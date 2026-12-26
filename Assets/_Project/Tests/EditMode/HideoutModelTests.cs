using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ProteinUnderground.Base;
using ProteinUnderground.Player;
using ProteinUnderground.Progress;
using ProteinUnderground.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace ProteinUnderground.Tests
{
    /// <summary>The garage and the lock-up: the models only draw. What you bump into, reach and move is the same as with the plain blocks.</summary>
    public class HideoutModelTests
    {
        const BindingFlags k_Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        static readonly string[] k_Things =
        {
            "GarageFridge", "BlenderSetup", "Regime/GymBench", "Days/Bed", "Progress/GarageSink", "Progress/BigRonEnvelope",
            "Runners/WageTin", "Runners/CashDrop", "Properties/GarageForSale"
        };

        // Every collider: owner/child, trigger, centre in the owner's space, size.
        static readonly (string path, bool trigger, Vector3 centre, Vector3 size)[] k_Boxes =
        {
            ("GarageFridge", false, new(0, 1, 0), new(1.1f, 2, .9f)),
            ("BlenderSetup/Jug", false, new(-.15f, 1.24f, 0), new(.32f, .36f, .24f)),
            ("BlenderSetup/Motor", false, new(-.12f, .96f, 0), new(.36f, .2f, .34f)),
            ("BlenderSetup/Top", false, new(.08f, .84f, 0), new(1.4f, .04f, .66f)),
            ("BlenderSetup/Leg", false, new(-.58f, .41f, -.29f), new(.05f, .82f, .05f)),
            ("BlenderSetup/Leg", false, new(.74f, .41f, -.29f), new(.05f, .82f, .05f)),
            ("BlenderSetup/Leg", false, new(-.58f, .41f, .29f), new(.05f, .82f, .05f)),
            ("BlenderSetup/Leg", false, new(.74f, .41f, .29f), new(.05f, .82f, .05f)),
            ("Regime/GymBench", false, new(0, .5f, .2f), new(2.2f, 1, 1.9f)),
            ("Regime/GymBench/Reach", true, new(0, 1.3f, .2f), new(2.6f, 2.6f, 2.3f)),
            ("Days/Bed", false, new(0, .3f, 0), new(2.2f, .6f, 1.1f)),
            ("Days/Bed", true, new(0, 1.1f, 0), new(2.4f, 2.2f, 1.3f)),
            ("Progress/GarageSink", false, new(0, .48f, 0), new(.9f, .96f, .55f)),
            ("Progress/GarageSink/Reach", true, new(0, 1, .5f), new(1.2f, 2, 1.4f)),
            ("Progress/BigRonEnvelope", true, new(0, -.2f, -.5f), new(1, 1.6f, 1.2f)),
            ("Runners/WageTin/Shelf", false, new(0, 1.05f, -.1f), new(1, .05f, .3f)),
            ("Runners/WageTin/Reach", true, new(0, 1.1f, -.5f), new(1.2f, 1.2f, 1.2f)),
            ("Runners/CashDrop/Crate", false, new(0, .25f, 0), new(.6f, .5f, .6f)),
            ("Properties/GarageForSale/RollerDoor", false, new(0, 1.9f, 0), new(8, 3.8f, .22f)),
        };

        static GameObject Root(string path)
        {
            var steps = path.Split('/');
            var at = EditorSceneManager.GetActiveScene().GetRootGameObjects().First(o => o.name == steps[0]).transform;
            return (steps.Length == 1 ? at : at.Find(string.Join("/", steps.Skip(1)))).gameObject;
        }

        static void InBurrows(Action check)
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Burrows.unity", OpenSceneMode.Single);
            try { check(); }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        }

        static void Draw(GeneratedModel model) => typeof(GeneratedModel).GetMethod("RebuildModel", k_Any).Invoke(model, null);

        static bool Seen(Renderer renderer) => renderer.enabled && !renderer.forceRenderingOff;

        static IEnumerable<string> PlainBlocks(GameObject root) =>
            from filter in root.GetComponentsInChildren<MeshFilter>(true)
            let renderer = filter.GetComponent<MeshRenderer>()
            where renderer && Seen(renderer) && filter.sharedMesh && filter.gameObject.activeSelf
                  && AssetDatabase.GetAssetPath(filter.sharedMesh).StartsWith("Library/")
            select root.name + "/" + filter.name;

        static void OnlyTheModelShows(GameObject root)
        {
            CollectionAssert.IsEmpty(PlainBlocks(root).ToList(), root.name);
            var drawn = root.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh && f.GetComponent<MeshRenderer>() is var r && r && Seen(r)).ToList();
            Assert.IsNotEmpty(drawn, root.name);
            Assert.Less(drawn.Count, 9, root.name + " costs too many draw calls");
            CollectionAssert.IsEmpty(root.GetComponentsInChildren<TextMesh>(true)
                .Where(t => !t.GetComponent<NameTag>() && Seen(t.GetComponent<MeshRenderer>())).Select(t => t.text), root.name + " still has floating text");
        }

        [Test]
        public void NothingYouOwnIsAPlainBlockAnyMore() => InBurrows(() =>
        {
            foreach (var path in k_Things)
            {
                var root = Root(path);
                Assert.IsTrue(root.TryGetComponent<HideoutPiece>(out var piece), path);
                Draw(piece);
                OnlyTheModelShows(root);
            }
        });

        [Test]
        public void RoomsCratesAndTheBulbAreModelled() => InBurrows(() =>
        {
            foreach (var (path, shell) in new[] { ("Greybox/PlayerGarage", TownExterior.GarageShell), ("Greybox/LockUp7", TownExterior.LockUpShell) })
            {
                var root = Root(path);
                Draw(root.GetComponent<TownExterior>());
                foreach (var name in shell)
                {
                    var block = root.transform.Find(name);
                    Assert.IsNotNull(block, path + "/" + name);
                    Assert.IsFalse(Seen(block.GetComponent<Renderer>()), path + "/" + name);
                    if (name != "Bulb") Assert.IsTrue(block.GetComponent<BoxCollider>().enabled, path + "/" + name);
                }
            }
        });

        [Test]
        public void CollidersAreExactlyWhatTheyWere() => InBurrows(() =>
        {
            foreach (var path in k_Things)
            {
                var root = Root(path);
                if (root.TryGetComponent<HideoutPiece>(out var piece)) Draw(piece);
                string Name(Transform t) => t == root.transform ? path : path + "/" + t.name;
                var expected = k_Boxes.Where(b => b.path == path || b.path.StartsWith(path + "/")).ToList();
                var real = root.GetComponentsInChildren<Collider>(true);
                Assert.AreEqual(expected.Count, real.Length, path);
                foreach (var box in expected)
                    Assert.IsTrue(real.OfType<BoxCollider>().Any(c => Name(c.transform) == box.path && c.isTrigger == box.trigger
                        && Vector3.Distance(root.transform.InverseTransformPoint(c.transform.TransformPoint(c.center)), box.centre) < .002f
                        && Vector3.Distance(Vector3.Scale(c.size, c.transform.lossyScale), box.size) < .002f), box.path + " " + box.centre);
            }
        });

        [Test]
        public void FurnitureKeepsItsPlaceOnTheFloor() => InBurrows(() =>
        {
            foreach (var (path, centre, size) in new[]
                     {
                         ("GarageFridge", new Vector3(0, 1, 0), new Vector3(1.1f, 2, .9f)),
                         ("BlenderSetup", new Vector3(.08f, .71f, 0), new Vector3(1.4f, 1.42f, .66f)),
                         ("Regime/GymBench", new Vector3(0, .5f, .2f), new Vector3(2.2f, 1, 1.9f)),
                         ("Days/Bed", new Vector3(0, .3f, 0), new Vector3(2.2f, .6f, 1.1f)),
                     })
            {
                var root = Root(path);
                var obstacle = root.GetComponent<NavMeshObstacle>();
                Assert.Less(Vector3.Distance(centre, obstacle.center), .002f, path);
                Assert.Less(Vector3.Distance(size, obstacle.size), .002f, path);
                var print = root.GetComponent<Furniture>().Footprint;
                Assert.AreEqual(size.x, print.Size.x, .002f, path);
                Assert.AreEqual(size.z, print.Size.y, .002f, path);

                // And the model does not stick out of it, apart from handles and hems.
                Draw(root.GetComponent<HideoutPiece>());
                foreach (var filter in root.transform.Find(root.name + " model").GetComponentsInChildren<MeshFilter>(true))
                {
                    var bounds = filter.sharedMesh.bounds;
                    Assert.Less(bounds.max.x, centre.x + size.x / 2 + .03f, path + "/" + filter.name);
                    Assert.Greater(bounds.min.x, centre.x - size.x / 2 - .03f, path + "/" + filter.name);
                    Assert.Less(bounds.max.z, centre.z + size.z / 2 + .09f, path + "/" + filter.name);
                    Assert.Greater(bounds.min.z, centre.z - size.z / 2 - .03f, path + "/" + filter.name);
                    Assert.Greater(bounds.min.y, -.001f, path + "/" + filter.name);
                }
            }
        });

        [Test]
        public void ReliefOnTheWallsLeavesRoomForPictures() => InBurrows(() =>
        {
            foreach (var (path, panelling, room, top) in new[]
                     {
                         ("Greybox/PlayerGarage", "Garage panelling", Rect.MinMaxRect(8.4f, -6.6f, 21.6f, 6.6f), 4.6f),
                         ("Greybox/LockUp7", "Lock-up boards", Rect.MinMaxRect(8.4f, -18.1f, 14.6f, -11.9f), 2.95f),
                     })
            {
                var root = Root(path);
                Draw(root.GetComponent<TownExterior>());
                var mesh = root.transform.Find(root.name + " model/" + panelling).GetComponent<MeshFilter>().sharedMesh;
                var data = MeshUtility.AcquireReadOnlyMeshData(mesh);
                try
                {
                    using var points = new Unity.Collections.NativeArray<Vector3>(data[0].vertexCount, Unity.Collections.Allocator.Temp);
                    data[0].GetVertices(points);
                    var deepest = points.Where(p => p.y > .36f && p.y < top - .01f)
                        .Max(p => Mathf.Min(Mathf.Min(p.x - room.xMin, room.xMax - p.x), Mathf.Min(p.z - room.yMin, room.yMax - p.z)));
                    Assert.LessOrEqual(deepest, .015f, path);
                }
                finally { data.Dispose(); }
            }
        });

        [Test]
        public void LabTableAndFlatPacksAreModelled()
        {
            var parent = new GameObject("Hideout test");
            try
            {
                typeof(SteroidWorld).GetMethod("BuildLab", k_Any).Invoke(null, new object[] { parent.transform, 3, ScriptableObject.CreateInstance<ProgressSettings>() });
                var lab = parent.transform.Find("LabTable").gameObject;
                Draw(lab.GetComponent<HideoutPiece>());
                OnlyTheModelShows(lab);
                Assert.IsFalse(lab.transform.Find("LabTable model").gameObject.activeSelf, "Not bought yet, so not in sight.");
                var solid = lab.GetComponentsInChildren<BoxCollider>(true).Single();
                Assert.Less(Vector3.Distance(new Vector3(1.4f, .9f, .7f), solid.transform.localScale), .001f);
                Assert.AreEqual(new Vector2(1.44f, .74f), lab.GetComponent<Furniture>().Footprint.Size);

                var director = parent.AddComponent<FurnitureDirector>();
                var box = (GameObject)typeof(FurnitureDirector).GetMethod("BuildBox", k_Any).Invoke(director, new object[] { lab.GetComponent<Furniture>() });
                box.transform.SetParent(parent.transform, true);
                Draw(box.GetComponentInChildren<HideoutPiece>());
                OnlyTheModelShows(box);
                Assert.AreEqual(new Vector3(1.1f, .35f, .7f), box.transform.localScale);
                Assert.IsNotNull(box.GetComponent<BoxCollider>());
                Assert.IsNotNull(box.GetComponent<DeliveryBox>());
                var bounds = box.GetComponentsInChildren<MeshRenderer>().Where(Seen).Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
                Assert.Less(Mathf.Abs(bounds.size.y - .35f), .02f);
            }
            finally { Object.DestroyImmediate(parent); }
        }

        [Test]
        public void ModelsCleanUpAfterThemselves()
        {
            var bed = new GameObject("Bed");
            try
            {
                var piece = HideoutPiece.Dress(bed, HideoutPiece.Kind.Bed);
                Draw(piece);
                var mesh = bed.GetComponentInChildren<MeshFilter>().sharedMesh;
                var paint = bed.GetComponentInChildren<MeshRenderer>().sharedMaterial;
                piece.enabled = false;
                Assert.IsTrue(!mesh && !paint);
                Assert.AreEqual(0, bed.transform.childCount);
            }
            finally { Object.DestroyImmediate(bed); }
        }
    }
}
