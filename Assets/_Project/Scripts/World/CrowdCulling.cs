using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProteinUnderground.World
{
    /// <summary>
    /// Doesn't draw people behind a wall or a house, or the buttons of people far away. Everybody is made of about a hundred little parts, and Unity draws whatever
    /// is in front of the camera, walls or no walls, so looking across town used to cost more than everything else together.
    /// Decided for each camera just before it renders, so a player, a mirror and a photo each see who they should. Drawing only:
    /// people keep walking, thinking and bumping into things.
    /// </summary>
    static class CrowdCulling
    {
        static readonly List<SolidBox> s_Boxes = new();
        static readonly List<BoxCollider> s_Found = new();
        static readonly Vector3[] s_Corners = new Vector3[Sightlines.Corners];
        static int s_Version = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            RenderPipelineManager.beginCameraRendering -= BeforeCamera;
            RenderPipelineManager.beginCameraRendering += BeforeCamera;
        }

        static void BeforeCamera(ScriptableRenderContext context, Camera camera)
        {
            // The Scene view shows what the player's camera left.
            if (!Application.isPlaying || camera.cameraType != CameraType.Game) return;
            var everyone = ModularNpc.Everyone;
            var eye = camera.transform.position;
            // The mirror's camera stands behind its own wall, and the map looks through the roof of the world. They see everybody.
            if (!camera.CompareTag("MainCamera"))
            {
                var range = camera.farClipPlane + Sightlines.Reach;
                foreach (var npc in everyone)
                    if ((npc.Feet - eye).sqrMagnitude < range * range) npc.SmallestPart = 0f;
                return;
            }
            if (s_Version != GeneratedModel.Version) FindBoxes();
            var sun = RenderSettings.sun;
            Vector3? light = sun && sun.isActiveAndEnabled && sun.intensity > 0f ? sun.transform.forward : null;
            foreach (var npc in everyone)
            {
                var feet = npc.Feet;
                var near = (feet - eye).sqrMagnitude < Sightlines.ShadowRange * Sightlines.ShadowRange;
                var count = Sightlines.Outline(feet, near ? light : null, s_Corners);
                var hidden = Sightlines.GroundBetween(eye, s_Corners)
                    || Sightlines.Hidden(eye, s_Corners, count, s_Boxes, ref npc.HiddenBy);
                npc.SmallestPart = hidden ? float.PositiveInfinity
                    : Sightlines.SmallestSeen(Vector3.Distance(eye, feet), camera.fieldOfView, camera.pixelHeight);
            }
        }

        static void FindBoxes()
        {
            s_Version = GeneratedModel.Version;
            s_Boxes.Clear();
            s_Found.Clear();
            foreach (var model in GeneratedModel.Built) model.AddWalls(s_Found);
            foreach (var box in s_Found)
            {
                var size = Vector3.Scale(box.size, box.transform.lossyScale);
                // Too low or too narrow to hide the room around a person.
                if (box.isTrigger || size.y < 2.4f || Mathf.Max(size.x, size.z) < 4f) continue;
                // The collider may stick out a little past what is drawn.
                size -= new Vector3(Mathf.Min(.3f, size.x * .3f), .2f, Mathf.Min(.3f, size.z * .3f));
                s_Boxes.Add(new SolidBox(box.transform.TransformPoint(box.center), size, box.transform.eulerAngles.y));
            }
        }
    }
}
