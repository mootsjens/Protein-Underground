using ProteinUnderground.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProteinUnderground.World
{
    /// <summary>Takes the actual pictures: one small render of the world from wherever a phone is held, as a JPEG.</summary>
    public static class PhotoCamera
    {
        public const int Width = 256, Height = 192;
        const int k_Quality = 65;

        /// <summary>Someone else's picture. The local player's first-person arms are swapped for their whole body, because
        /// they may well be the one in it.</summary>
        public static byte[] TakeOf(Vector3 eye, Vector3 target)
        {
            var towards = target - eye;
            if (towards.sqrMagnitude < 0.01f)
                return System.Array.Empty<byte>();
            var local = FirstPersonController.Local;
            var body = local != null && local.TryGetComponent<PlayerIdentity>(out var identity) ? identity.Model : null;
            // Start just past the photographer's own phone and hands.
            var lens = eye + towards.normalized * Mathf.Min(0.55f, towards.magnitude * 0.3f);
            try
            {
                if (body != null) body.ShowInMirror(true);
                return Take(lens, Quaternion.LookRotation(towards), Sales.PhotoRules.Zoom(towards.magnitude));
            }
            finally
            {
                if (body != null) body.ShowInMirror(false);
            }
        }

        public static byte[] Take(Vector3 position, Quaternion rotation, float fieldOfView)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                return System.Array.Empty<byte>();
            var target = RenderTexture.GetTemporary(Width, Height, 24);
            var picture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            var camera = new GameObject("Phone camera").AddComponent<Camera>();
            var previous = RenderTexture.active;
            try
            {
                camera.enabled = false;
                camera.transform.SetPositionAndRotation(position, rotation);
                camera.fieldOfView = fieldOfView;
                camera.aspect = (float)Width / Height;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 120f;
                camera.useOcclusionCulling = false;
                camera.allowHDR = false;
                camera.allowMSAA = false;
                camera.targetTexture = target;
                var request = new RenderPipeline.StandardRequest { destination = target };
                if (RenderPipeline.SupportsRenderRequest(camera, request))
                    RenderPipeline.SubmitRenderRequest(camera, request);
                else
                    camera.Render();
                RenderTexture.active = target;
                picture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                return picture.EncodeToJPG(k_Quality);
            }
            finally
            {
                RenderTexture.active = previous;
                camera.targetTexture = null;
                Object.Destroy(camera.gameObject);
                Object.Destroy(picture);
                RenderTexture.ReleaseTemporary(target);
            }
        }

        /// <summary>The flash everyone nearby sees.</summary>
        public static void Flash(Vector3 at)
        {
            var light = new GameObject("Camera flash").AddComponent<Light>();
            light.transform.position = at;
            light.type = LightType.Point;
            light.color = new Color(0.93f, 0.97f, 1f);
            light.range = 9f;
            light.intensity = 14f;
            Object.Destroy(light.gameObject, 0.12f);
        }
    }
}
