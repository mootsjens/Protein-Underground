using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// Renders the town once from straight above into a texture (players and NPCs hidden) and converts world positions to
    /// map positions. Local only. It takes tens of milliseconds, so the phone asks for it while the main menu is up.
    /// </summary>
    public static class PhoneMap
    {
        static Texture2D s_Texture;

        /// <summary>World position to map position: (0,0) top-left, (1,1) bottom-right, north up.</summary>
        public static Vector2 ToMap(Vector3 world, MapSettings s)
        {
            var u = (world.x - (s.Center.x - s.Size.x * 0.5f)) / s.Size.x;
            var v = 1f - (world.z - (s.Center.y - s.Size.y * 0.5f)) / s.Size.y;
            return new Vector2(u, v);
        }

        public static bool OnMap(Vector2 map) => map.x >= 0f && map.x <= 1f && map.y >= 0f && map.y <= 1f;

        public static Texture Get(MapSettings s)
        {
            if (s_Texture != null)
                return s_Texture;
            var height = s.TextureHeight;
            var width = Mathf.Max(64, Mathf.RoundToInt(height * s.Size.x / s.Size.y));
            // No MSAA: a one-off render into an MSAA target never resolves. The render target is copied into a plain
            // texture straight away, because its contents do not survive between frames.
            var target = RenderTexture.GetTemporary(width, height, 24);

            var go = new GameObject("PhoneMapCamera");
            var camera = go.AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = s.Size.y * 0.5f;
            camera.aspect = s.Size.x / s.Size.y;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = s.Background;
            camera.nearClipPlane = 1f;
            camera.farClipPlane = 400f;
            camera.targetTexture = target;
            go.transform.SetPositionAndRotation(new Vector3(s.Center.x, 200f, s.Center.y), Quaternion.Euler(90f, 0f, 0f));

            // People are not part of the map: hide players, customers, citizens and officers while it renders.
            var hidden = new List<Renderer>();
            foreach (var agent in Object.FindObjectsByType<NavMeshAgent>())
                Hide(agent.gameObject, hidden);
            foreach (var controller in Object.FindObjectsByType<CharacterController>())
                Hide(controller.gameObject, hidden);
            var lighting = Object.FindAnyObjectByType<World.DayNightLighting>();
            var fog = RenderSettings.fog;
            try
            {
                // The picture is taken once: not at night, in the rain or in the dark of the sewers.
                if (lighting != null)
                    lighting.ShowTown();
                RenderSettings.fog = false;
                // URP ignores Camera.Render(); a render request draws this one camera into the texture right now.
                var request = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = target };
                if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(camera, request))
                    UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera, request);
                else
                    camera.Render();
                var previous = RenderTexture.active;
                RenderTexture.active = target;
                s_Texture = new Texture2D(width, height, TextureFormat.RGB24, false) { name = "PhoneMap" };
                s_Texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                s_Texture.Apply(false, true);
                RenderTexture.active = previous;
            }
            finally
            {
                RenderSettings.fog = fog;
                if (lighting != null)
                    lighting.ShowNow();
                camera.targetTexture = null;
                RenderTexture.ReleaseTemporary(target);
                foreach (var r in hidden)
                    if (r != null)
                        r.enabled = true;
                Object.Destroy(go);
            }
            return s_Texture;
        }

        static void Hide(GameObject root, List<Renderer> hidden)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                if (r.enabled)
                {
                    r.enabled = false;
                    hidden.Add(r);
                }
            }
        }
    }

    /// <summary>The meeting spot the player chose to go to (local only). The HUD and a beacon in the world point at it.</summary>
    public static class Waypoint
    {
        public static bool Active { get; private set; }
        public static Vector3 Position { get; private set; }
        public static string Label { get; private set; } = string.Empty;
        public static int OrderId { get; private set; }

        public static void Set(Vector3 position, string label, int orderId)
        {
            Active = true;
            Position = position;
            Label = label;
            OrderId = orderId;
        }

        public static void Clear()
        {
            Active = false;
            OrderId = 0;
            Label = string.Empty;
        }
    }
}
