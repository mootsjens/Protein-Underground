using ProteinUnderground.Player;
using ProteinUnderground.Interaction;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProteinUnderground.Base
{
    // Only draw the extra view when the player can see the glass.
    [DefaultExecutionOrder(200)]
    public sealed class GarageMirror : MonoBehaviour, IInteractable
    {
        const float HalfWidth = .65f, HalfHeight = .96f;
        readonly Plane[] m_Planes = new Plane[6];
        Rect m_Room;
        Renderer m_Glass;
        Material m_Surface, m_Frame, m_Trim;
        Camera m_Camera;
        RenderTexture m_Texture;
        RenderPipeline.StandardRequest m_Request;
        PlayerIdentity m_Poser;
        PlayerInteractor m_Interactor;

        public bool CanInteract => FirstPersonController.Local != null && !FirstPersonController.TrainingLocked
            && InsideRoom(FirstPersonController.Local.transform.position + Vector3.up);

        public string InteractionText => m_Poser == null ? "Flex in the mirror" : m_Poser.Pose switch
        {
            FlexPose.DoubleBiceps => "Double biceps · Next pose",
            FlexPose.LatSpread => "Lat spread · Next pose",
            FlexPose.Archer => "Archer · Relax",
            _ => "Flex in the mirror"
        };

        public void Interact()
        {
            var player = FirstPersonController.Local;
            if (!CanInteract || !player.TryGetComponent<PlayerIdentity>(out var identity)
                || !player.TryGetComponent<PlayerInteractor>(out var interactor))
                return;
            m_Poser = identity;
            m_Interactor = interactor;
            var next = identity.Pose.Next();
            identity.SetPose(next);
            if (next == FlexPose.Relaxed)
                m_Poser = null;
        }

        void OnDisable() => Relax();

        void Relax()
        {
            if (m_Poser != null)
                m_Poser.SetPose(FlexPose.Relaxed);
            m_Poser = null;
            m_Interactor = null;
        }

        internal static void Install(Transform parent, PropertyArea area)
        {
            var room = area.Room;
            Vector3 position;
            float yaw;
            if (area.Name == "Lock-up")
            {
                // Inside the west wall between the door and the sink, opposite the crate gym.
                position = new Vector3(room.xMin + .065f, 1.23f, room.yMin + 1.4f);
                yaw = 90;
            }
            else if (area.Name == "Garage")
            {
                position = new Vector3(room.center.x + .9f, 1.23f, room.yMin + .065f);
                yaw = 0;
            }
            else return;

            var root = new GameObject(area.Name + " mirror");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            var mirror = root.AddComponent<GarageMirror>();
            mirror.m_Room = room;
            mirror.Build();
        }

        void Build()
        {
            var target = gameObject.AddComponent<BoxCollider>();
            target.isTrigger = true;
            target.size = new Vector3(2 * HalfWidth, 2 * HalfHeight, .04f);
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            m_Surface = new Material(unlit) { name = "Silvered glass" };
            m_Frame = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m_Frame.SetColor("_BaseColor", new Color(.11f, .14f, .15f));
            m_Trim = new Material(unlit);
            m_Trim.SetColor("_BaseColor", new Color(1f, .83f, .48f));

            Part("Steel surround", PrimitiveType.Cube, m_Frame, new(0, 0, -.03f),
                new(2 * HalfWidth + .14f, 2 * HalfHeight + .14f, .055f));
            foreach (int side in new[] { -1, 1 })
                Part("Light strip", PrimitiveType.Cube, m_Trim, new(side * (HalfWidth + .035f), 0, 0),
                    new(.019f, 2 * HalfHeight - .04f, .01f));
            m_Glass = Part("Glass", PrimitiveType.Quad, m_Surface, Vector3.zero, new(2 * HalfWidth, 2 * HalfHeight, 1));
            m_Glass.transform.localRotation = Quaternion.Euler(0, 180, 0);
            m_Surface.SetTextureScale("_BaseMap", new Vector2(-1, 1));
            m_Surface.SetTextureOffset("_BaseMap", Vector2.right);
            m_Surface.SetColor("_BaseColor", new Color(.32f, .4f, .43f));

            var light = new GameObject("Mirror light").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.transform.localPosition = new Vector3(0, .66f, .24f);
            light.type = LightType.Point;
            light.color = new Color(1, .91f, .79f);
            light.range = 3.8f;
            light.intensity = 2.2f;
        }

        Renderer Part(string label, PrimitiveType shape, Material material, Vector3 position, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(shape);
            go.name = label;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = position;
            go.transform.localScale = size;
            var collider = go.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        void PrepareCamera()
        {
            m_Texture = new RenderTexture(512, 768, 24) { name = "Garage reflection" };
            m_Surface.SetTexture("_BaseMap", m_Texture);
            m_Surface.SetColor("_BaseColor", new Color(.93f, .97f, 1));
            m_Camera = new GameObject("Mirror camera").AddComponent<Camera>();
            m_Camera.enabled = false;
            m_Camera.transform.SetParent(transform, false);
            m_Camera.useOcclusionCulling = false;
            m_Camera.allowHDR = false;
            m_Camera.allowMSAA = false;
            m_Camera.targetTexture = m_Texture;
            m_Request = new RenderPipeline.StandardRequest { destination = m_Texture };
        }

        void LateUpdate()
        {
            if (m_Poser != null && (m_Interactor == null || !m_Interactor.IsTarget(this) || !CanInteract))
                Relax();
            var player = FirstPersonController.Local;
#if UNITY_EDITOR
            var stage = GameObject.Find("Dressing room");
            if (stage != null && player == null)
            {
                var testView = stage.GetComponentInChildren<Camera>();
                var testModel = stage.GetComponentInChildren<CharacterModel>();
                if (testView == null || testModel == null || (testView.orthographicSize < .5f) != (m_Room.width > 10)) return;
                foreach (var bulb in stage.GetComponentsInChildren<Light>()) bulb.enabled = false;
                stage.transform.SetPositionAndRotation(transform.TransformPoint(0, -1.17f, 1.85f), transform.rotation * Quaternion.Euler(0,180,0));
                testView.transform.localPosition = Vector3.up * 1.65f;
                testView.transform.localRotation = Quaternion.Euler(14,0,0);
                testView.orthographic = false;
                testView.fieldOfView = 46;
                m_Glass.enabled = true;
                if (m_Camera == null)
                {
                    Physics.SyncTransforms();
                    Physics.Raycast(testView.transform.position, testView.transform.forward, out var hit, 3f, ~0, QueryTriggerInteraction.Collide);
                    Debug.Log($"Mirror check {name}: hit {hit.collider?.name}");
                }
                Reflect(testView.transform.position, testModel);
                return;
            }
#endif
            var view = player != null ? Camera.main : null;
            if (view == null || !InsideRoom(view.transform.position))
            {
                // Don't leave a frozen image of the player visible through an open door.
                if (m_Glass.enabled)
                    m_Glass.enabled = false;
                return;
            }
            var eye = view.transform.position;
            if (!m_Glass.enabled)
                m_Glass.enabled = true;
            GeometryUtility.CalculateFrustumPlanes(view, m_Planes);
            if (!GeometryUtility.TestPlanesAABB(m_Planes, m_Glass.bounds))
                return;
            if (player.TryGetComponent<PlayerIdentity>(out var identity) && identity.Model != null)
                Reflect(eye, identity.Model);
        }

        bool InsideRoom(Vector3 eye) => eye.y > 0 && eye.y < 3.5f && m_Room.Contains(new Vector2(eye.x, eye.z));

        void Reflect(Vector3 eye, CharacterModel model)
        {
            var p = transform.InverseTransformPoint(eye);
            if (p.z < .05f)
                return;
            if (m_Camera == null)
                PrepareCamera();

            // Project through the four edges of the mirror from the reflected eye.
            // The near plane clips the wall behind the glass, even from an oblique angle.
            m_Camera.transform.localPosition = new Vector3(p.x, p.y, -p.z);
            var near = p.z + .01f;
            var factor = near / p.z;
            m_Camera.nearClipPlane = near;
            m_Camera.farClipPlane = near + 24;
            m_Camera.projectionMatrix = Matrix4x4.Frustum(
                (-HalfWidth - p.x) * factor, (HalfWidth - p.x) * factor,
                (-HalfHeight - p.y) * factor, (HalfHeight - p.y) * factor, near, m_Camera.farClipPlane);
            try
            {
                m_Glass.forceRenderingOff = true;
                model.ShowInMirror(true);
                if (RenderPipeline.SupportsRenderRequest(m_Camera, m_Request))
                    RenderPipeline.SubmitRenderRequest(m_Camera, m_Request);
                else
                    m_Camera.Render();
            }
            finally
            {
                model.ShowInMirror(false);
                m_Glass.forceRenderingOff = false;
            }
        }

        void OnDestroy()
        {
            if (m_Camera != null)
                m_Camera.targetTexture = null;
            if (m_Texture != null)
            {
                m_Texture.Release();
                Destroy(m_Texture);
            }
            Destroy(m_Surface);
            Destroy(m_Frame);
            Destroy(m_Trim);
        }
    }
}
