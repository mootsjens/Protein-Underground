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
            Solid(go, new Vector3(0f, 0.55f, 0f), new Vector3(0.1f, 1.1f, 0.1f));
            Solid(go, new Vector3(0f, 1.3f, 0f), new Vector3(0.6f, 0.45f, 0.4f));
            var around = go.AddComponent<UnityEngine.AI.NavMeshObstacle>(); // people walk round it
            around.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            around.center = new Vector3(0f, 0.75f, 0f);
            around.size = new Vector3(0.6f, 1.5f, 0.4f);
            around.carving = true;
            World.StreetPiece.Dress(go, World.StreetPiece.Kind.LittleLibrary);
            // Behind the glass, in the gap the approved books leave.
            var book = new GameObject("Book");
            book.transform.SetParent(go.transform, false);
            book.transform.localPosition = new Vector3(0f, 1.18f, 0.12f);
            World.StreetPiece.Dress(book, World.StreetPiece.Kind.OldBook);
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
            var crate = new GameObject("ChemistCrate");
            crate.transform.SetParent(parent, false);
            crate.transform.SetPositionAndRotation(s.ChemistPosition + Quaternion.Euler(0f, s.ChemistYaw, 0f) * new Vector3(0.9f, 0.3f, 0.3f), Quaternion.Euler(0f, s.ChemistYaw, 0f));
            Solid(crate, Vector3.zero, new Vector3(0.7f, 0.6f, 0.5f));
            World.StreetPiece.Dress(crate, World.StreetPiece.Kind.ChemistCrate);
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
            Part(t, PrimitiveType.Cube, "Table", new Vector3(0f, 0.45f, 0f), new Vector3(1.4f, 0.9f, 0.7f), steel, true);

            var furniture = go.AddComponent<Base.Furniture>();
            furniture.Configure(ProgressDirector.LabFurnitureId, s.Lab != null ? s.Lab.DisplayName : "Lab table",
                new Base.Footprint(Vector2.zero, new Vector2(1.44f, 0.74f)), 1.4f, labIndex);
            var obstacle = go.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            obstacle.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            obstacle.center = new Vector3(0f, 0.7f, 0f);
            obstacle.size = new Vector3(1.44f, 1.4f, 0.74f);
            obstacle.carving = true;
            go.AddComponent<LabStation>().Settings = s;
            World.HideoutPiece.Dress(go, World.HideoutPiece.Kind.LabTable);
            furniture.SetShown(false);
        }

        // ------------------------------------------------------------------ parts

        static void Solid(GameObject on, Vector3 centre, Vector3 size)
        {
            var box = on.AddComponent<BoxCollider>();
            box.center = centre;
            box.size = size;
        }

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
    }
}
