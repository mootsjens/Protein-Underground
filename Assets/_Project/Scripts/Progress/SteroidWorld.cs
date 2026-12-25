using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Progress
{
    /// <summary>
    /// Builds the steroids story's places at runtime, the same on every machine: the little free library with the old book by the
    /// Maple Heights fountain, the Professor behind the old rail yard, and the lab table (hidden until bought, then a flat-pack box
    /// at the door like any furniture). Positions come from <see cref="ProgressSettings"/>, so they can be moved without a scene edit.
    /// </summary>
    public static class SteroidWorld
    {
        static readonly Dictionary<Color, Material> s_Materials = new Dictionary<Color, Material>();

        public static void Build(ProgressDirector director, ProgressSettings s, int labIndex)
        {
            var root = new GameObject("SteroidStory").transform;
            BuildBook(root, s);
            BuildChemist(root, s);
            if (labIndex >= 0)
                BuildLab(root, labIndex, s);
        }

        // ------------------------------------------------------------------ the book

        static void BuildBook(Transform parent, ProgressSettings s)
        {
            var go = new GameObject("OldBook_LittleFreeLibrary");
            go.transform.SetParent(parent, false);
            go.transform.position = s.BookPosition;
            var wood = new Color(0.55f, 0.36f, 0.22f);
            Part(go.transform, PrimitiveType.Cube, "Post", new Vector3(0f, 0.55f, 0f), new Vector3(0.1f, 1.1f, 0.1f), wood, true);
            Part(go.transform, PrimitiveType.Cube, "Box", new Vector3(0f, 1.3f, 0f), new Vector3(0.6f, 0.45f, 0.4f), new Color(0.3f, 0.5f, 0.62f), true);
            Part(go.transform, PrimitiveType.Cube, "Roof", new Vector3(0f, 1.56f, 0f), new Vector3(0.7f, 0.06f, 0.5f), new Color(0.75f, 0.25f, 0.2f), false);
            var book = Part(go.transform, PrimitiveType.Cube, "Book", new Vector3(0f, 1.18f, 0.12f), new Vector3(0.24f, 0.18f, 0.05f), new Color(0.48f, 0.14f, 0.1f), false);
            Label(go.transform, "FREE BOOKS\n(APPROVED)", new Vector3(0f, 1.3f, 0.205f), 0.018f, Color.white);
            var interactable = go.AddComponent<OldBook>();
            interactable.Book = book;
            interactable.Settings = s;
        }

        // ------------------------------------------------------------------ the Professor

        public static World.NpcAppearance ProfessorLook => new World.NpcAppearance
        {
            skin = World.NpcAppearance.Skin.Peach,
            eyes = World.NpcAppearance.Eyes.WideBlue,
            hair = World.NpcAppearance.Hair.Curls,
            facialHair = World.NpcAppearance.Beard.Moustache,
            hairColour = new Color(0.92f, 0.92f, 0.9f),
            clothes = World.NpcAppearance.Outfit.Tee,
            shirt = new Color(0.95f, 0.95f, 0.93f),
            trousers = new Color(0.25f, 0.26f, 0.3f),
            glasses = World.NpcAppearance.Eyewear.RoundGlasses,
        };

        static void BuildChemist(Transform parent, ProgressSettings s)
        {
            var go = new GameObject("Chemist_TheProfessor");
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(s.ChemistPosition, Quaternion.Euler(0f, s.ChemistYaw, 0f));
            var capsule = go.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 0.9f, 0f);
            capsule.height = 1.8f;
            capsule.radius = 0.35f;
            var npc = go.AddComponent<World.ModularNpc>();
            npc.appearance = ProfessorLook;
            npc.muscle = 10f;
            npc.height = 0.92f;
            go.AddComponent<ChemistNpc>().Settings = s;
            // His shed: a crate of beakers and a hand-painted sign.
            var crate = Part(parent, PrimitiveType.Cube, "ChemistCrate", s.ChemistPosition + Quaternion.Euler(0f, s.ChemistYaw, 0f) * new Vector3(0.9f, 0.3f, 0.3f),
                new Vector3(0.7f, 0.6f, 0.5f), new Color(0.5f, 0.36f, 0.22f), true);
            crate.transform.rotation = Quaternion.Euler(0f, s.ChemistYaw, 0f);
            for (var i = 0; i < 3; i++)
                Part(crate.transform, PrimitiveType.Cylinder, "Beaker", new Vector3(-0.28f + i * 0.28f, 0.75f, 0f), new Vector3(0.18f, 0.25f, 0.18f),
                    i == 1 ? new Color(0.55f, 0.95f, 0.45f) : new Color(0.8f, 0.92f, 0.95f), false);
            Label(crate.transform, "FERNS\n(ask for the other ferns)", new Vector3(0f, 0.1f, 0.52f), 0.012f, new Color(0.2f, 0.12f, 0.06f));
            go.SetActive(true);
        }

        // ------------------------------------------------------------------ the lab table

        static void BuildLab(Transform parent, int labIndex, ProgressSettings s)
        {
            var go = new GameObject("LabTable");
            go.transform.SetParent(parent, false);
            // Out of the way until it's put up: it's hidden anyway until it's bought and placed.
            go.transform.position = new Vector3(0f, 0f, -200f);
            var t = go.transform;
            var steel = new Color(0.62f, 0.64f, 0.68f);
            var top = new Color(0.18f, 0.2f, 0.22f);
            var glass = new Color(0.8f, 0.92f, 0.95f);
            var juice = new Color(0.55f, 0.95f, 0.45f);
            Part(t, PrimitiveType.Cube, "Table", new Vector3(0f, 0.45f, 0f), new Vector3(1.4f, 0.9f, 0.7f), steel, true);
            Part(t, PrimitiveType.Cube, "Top", new Vector3(0f, 0.91f, 0f), new Vector3(1.44f, 0.04f, 0.74f), top, false);
            Part(t, PrimitiveType.Cylinder, "Flask", new Vector3(-0.4f, 1.05f, 0.05f), new Vector3(0.22f, 0.12f, 0.22f), glass, false);
            Part(t, PrimitiveType.Sphere, "FlaskBody", new Vector3(-0.4f, 1.05f, 0.05f), new Vector3(0.26f, 0.22f, 0.26f), juice, false);
            Part(t, PrimitiveType.Cylinder, "Burner", new Vector3(-0.4f, 0.95f, 0.05f), new Vector3(0.12f, 0.03f, 0.12f), new Color(0.2f, 0.4f, 0.95f), false);
            Part(t, PrimitiveType.Cube, "Rack", new Vector3(0.3f, 0.97f, -0.1f), new Vector3(0.4f, 0.08f, 0.12f), new Color(0.55f, 0.36f, 0.22f), false);
            for (var i = 0; i < 4; i++)
                Part(t, PrimitiveType.Cylinder, "Tube", new Vector3(0.16f + i * 0.095f, 1.05f, -0.1f), new Vector3(0.04f, 0.09f, 0.04f), i % 2 == 0 ? juice : glass, false);
            Part(t, PrimitiveType.Cube, "Tray", new Vector3(0.35f, 0.94f, 0.2f), new Vector3(0.3f, 0.02f, 0.18f), Color.white, false);
            Part(t, PrimitiveType.Cylinder, "Hood", new Vector3(0f, 1.75f, 0f), new Vector3(0.5f, 0.06f, 0.5f), steel, false);
            Part(t, PrimitiveType.Cylinder, "Pipe", new Vector3(0f, 2.1f, 0f), new Vector3(0.12f, 0.35f, 0.12f), steel, false);
            Part(t, PrimitiveType.Cube, "HoodPole", new Vector3(0.62f, 1.33f, 0.25f), new Vector3(0.04f, 0.85f, 0.04f), steel, false);
            Label(t, "DEFINITELY NOT A LAB", new Vector3(0f, 0.6f, 0.36f), 0.014f, new Color(0.95f, 0.85f, 0.2f));

            var furniture = go.AddComponent<Base.Furniture>();
            furniture.Configure(ProgressDirector.LabFurnitureId, s.Lab != null ? s.Lab.DisplayName : "Lab table",
                new Base.Footprint(Vector2.zero, new Vector2(1.44f, 0.74f)), 1.4f, labIndex);
            var obstacle = go.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            obstacle.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            obstacle.center = new Vector3(0f, 0.7f, 0f);
            obstacle.size = new Vector3(1.44f, 1.4f, 0.74f);
            obstacle.carving = true;
            go.AddComponent<LabStation>().Settings = s;
            furniture.SetShown(false);
        }

        // ------------------------------------------------------------------ parts

        static GameObject Part(Transform parent, PrimitiveType type, string name, Vector3 localPosition, Vector3 scale, Color color, bool solid)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = scale;
            if (!solid)
                UnityEngine.Object.Destroy(go.GetComponent<Collider>());
            var renderer = go.GetComponent<Renderer>();
            var material = MaterialFor(color, renderer.sharedMaterial);
            if (material != null)
                renderer.sharedMaterial = material;
            return go;
        }

        static Material MaterialFor(Color color, Material fallback)
        {
            if (s_Materials.TryGetValue(color, out var material) && material != null)
                return material;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            material = shader != null ? new Material(shader) : fallback != null ? new Material(fallback) : null;
            if (material == null)
                return null;
            material.SetColor("_BaseColor", color);
            material.color = color;
            s_Materials[color] = material;
            return material;
        }

        // On the front (+Z) of what it belongs to. TextMesh reads from its -Z side, so it has to turn round.
        static TextMesh Label(Transform parent, string text, Vector3 localPosition, float size, Color color)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.SetLocalPositionAndRotation(localPosition, Quaternion.Euler(0f, 180f, 0f));
            var mesh = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mesh.font = font;
            mesh.fontSize = 48;
            mesh.characterSize = size;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.fontStyle = FontStyle.Bold;
            // The lettering takes its colour as light: dark paint has to be converted or it comes out pale.
            mesh.color = color.grayscale < .5f ? color.linear : color;
            mesh.text = text;
            go.GetComponent<MeshRenderer>().sharedMaterial = World.ModularBuilding.SolidText(font);
            return mesh;
        }
    }
}
