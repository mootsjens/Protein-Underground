using System.Reflection;
using NUnit.Framework;
using ProteinUnderground.Player;
using ProteinUnderground.World;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProteinUnderground.Tests
{
    /// <summary>A surface without a normal is a broken pixel (NaN), and bloom makes a white flash of every one of those.</summary>
    public class CharacterMeshTests
    {
        static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        static void AssertDrawable(GameObject root, string who)
        {
            foreach (var part in root.GetComponentsInChildren<Renderer>())
            {
                if (!part.enabled) continue;
                var scale = part.transform.lossyScale;
                Assert.Greater(Mathf.Min(Mathf.Abs(scale.x), Mathf.Min(Mathf.Abs(scale.y), Mathf.Abs(scale.z))), 1e-5f, $"{who}: {part.name} is squashed flat");
                var skin = part as SkinnedMeshRenderer;
                var mesh = skin ? new Mesh() : part.GetComponent<MeshFilter>().sharedMesh;
                if (skin) skin.BakeMesh(mesh);
                var (points, normals, triangles) = (mesh.vertices, mesh.normals, mesh.triangles);
                if (skin) Object.DestroyImmediate(mesh);
                Assert.AreEqual(points.Length, normals.Length, $"{who}: {part.name}");
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    var (a, b, c) = (points[triangles[i]], points[triangles[i + 1]], points[triangles[i + 2]]);
                    var area = Vector3.Cross(b - a, c - a).magnitude;
                    if (!float.IsFinite(area)) Assert.Fail($"{who}: {part.name} has a point nowhere");
                    if (area < 1e-12f) continue; // never drawn, like the folded corners of a jacket
                    for (int j = 0; j < 3; j++)
                        if (!(normals[triangles[i + j]].sqrMagnitude > .01f)) Assert.Fail($"{who}: {part.name} has a triangle without a normal");
                }
            }
        }

        [Test]
        public void EveryOutfitHasNormalsAtEverySize([Values] NpcAppearance.Outfit clothes)
        {
            foreach (var muscle in new[] { 0f, 49f, 100f })
            {
                var root = new GameObject();
                try
                {
                    var npc = root.AddComponent<ModularNpc>();
                    int i = (int)clothes * 3 + (int)muscle / 49;
                    npc.appearance.clothes = clothes;
                    npc.appearance.hair = (NpcAppearance.Hair)(i % 12);
                    npc.appearance.facialHair = (NpcAppearance.Beard)(i % 6);
                    npc.appearance.eyes = (NpcAppearance.Eyes)(i % 4);
                    npc.appearance.hat = (NpcAppearance.Hat)(i % 13);
                    npc.appearance.glasses = (NpcAppearance.Eyewear)(i % 5);
                    npc.appearance.neck = (NpcAppearance.Neckwear)(i % 7);
                    npc.appearance.shoes = (NpcAppearance.Shoes)(i % 5);
                    npc.appearance.gloves = i % 3 == 0;
                    npc.appearance.scrawny = muscle == 0;
                    npc.muscle = muscle;
                    npc.Refresh();
                    foreach (var part in root.GetComponentsInChildren<Transform>())
                        if (part.name == "Elbow") part.localRotation = Quaternion.Euler(-120, 0, 0);
                    AssertDrawable(root, $"{clothes}, muscle {muscle}");
                }
                finally { Object.DestroyImmediate(root); }
            }
        }

        // The whole face, from the first surprise to the angriest shout.
        [Test]
        public void NoFaceIsEverSquashedFlat()
        {
            var root = new GameObject();
            try
            {
                var model = CharacterModel.Create(root.transform, null, new CharacterLook(0));
                void Set(string field, object value) => typeof(CharacterModel).GetField(field, Hidden).SetValue(model, value);
                bool surprised = false, angry = false;
                for (float elapsed = 0; elapsed < 3f; elapsed += .02f)
                {
                    Set("m_Reacting", true);
                    Set("m_ReactionStart", Time.time - elapsed);
                    Set("m_ShoutStart", Time.time - elapsed + 1.6f);
                    Set("m_CalmAt", Time.time + 2.8f - elapsed);
                    typeof(CharacterModel).GetMethod("ApplyOfficerReaction", Hidden).Invoke(model, null);
                    var mouth = model.transform.Find("Rig/Upper body/Head/Shout");
                    var teeth = mouth.Find("Teeth").gameObject.activeInHierarchy;
                    surprised |= mouth.gameObject.activeSelf && !teeth;
                    angry |= teeth;
                    AssertDrawable(mouth.parent.gameObject, $"{elapsed:0.00} s into a fright");
                }
                Assert.IsTrue(surprised && angry);
            }
            finally { Object.DestroyImmediate(root); }
        }

        // A crowd is thousands of parts: they are only drawn together when parts of one colour share a material.
        [Test]
        public void EverybodySharesOneMaterialPerColour()
        {
            var root = new GameObject();
            var paint = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            try
            {
                var first = CharacterModel.Create(root.transform, paint, new CharacterLook(0)).GetComponentsInChildren<Renderer>(true);
                var second = CharacterModel.Create(root.transform, paint, new CharacterLook(0)).GetComponentsInChildren<Renderer>(true);
                Assert.That(second.Length, Is.EqualTo(first.Length).And.GreaterThan(20));
                for (var i = 0; i < first.Length; i++)
                {
                    Assert.IsFalse(first[i].HasPropertyBlock(), first[i].name);
                    Assert.AreSame(first[i].sharedMaterial, second[i].sharedMaterial, first[i].name);
                }
                Assert.AreNotSame(CharacterModel.Tinted(paint, Color.red, -1), CharacterModel.Tinted(paint, Color.blue, -1));
                Assert.That(CharacterModel.Tinted(paint, Color.red, -1).GetColor("_BaseColor"), Is.EqualTo(Color.red));
                Assert.AreNotSame(CharacterModel.Tinted(paint, Color.red, 16), CharacterModel.Tinted(paint, Color.red, 5), "faint creases and deep ones");
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(paint);
            }
        }

        [Test]
        public void OneBrokenPixelCannotFillTheScreen()
        {
            var bloom = System.Array.Find(UnityEditor.AssetDatabase.LoadAllAssetsAtPath("Assets/Settings/SampleSceneProfile.asset"), part => part.name == "Bloom");
            var clamp = new UnityEditor.SerializedObject(bloom).FindProperty("clamp");
            Assert.IsTrue(clamp.FindPropertyRelative("m_OverrideState").boolValue);
            Assert.LessOrEqual(clamp.FindPropertyRelative("m_Value").floatValue, 10f);
        }
    }
}
