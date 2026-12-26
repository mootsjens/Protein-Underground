using System.Collections.Generic;
using ProteinUnderground.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProteinUnderground.Base
{
    /// <summary>
    /// Move mode for the local player (0.1.16). Holding E on furniture lifts it: a see-through ghost of it follows your look
    /// across the floor, snapped to the grid, green where it fits and red where it doesn't. R or the mouse wheel (bumpers on a
    /// gamepad) turn it; E or a click puts it down (the host checks the spot again); right-click, Esc or B cancels. You can
    /// walk around while you carry it. Local presentation only: the real piece moves when the host agrees.
    /// </summary>
    public class FurnitureMover : MonoBehaviour
    {
        static FurnitureMover s_Instance;
        static int s_EndedFrame = -1;

        /// <summary>True while the local player is placing furniture.</summary>
        public static bool Active => s_Instance != null && s_Instance.m_Target != null;
        /// <summary>True while placing, or on the frame it ended (so the same Esc doesn't pause the game).</summary>
        public static bool BlocksPause => Active || EndedThisFrame;
        public static bool EndedThisFrame => s_EndedFrame == Time.frameCount;
        /// <summary>The crosshair line while placing.</summary>
        public static string Prompt => s_Instance != null ? s_Instance.m_Prompt : string.Empty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Instance = null;
            s_EndedFrame = -1;
        }

        Furniture m_Target;
        Transform m_Ghost;
        readonly List<Renderer> m_GhostParts = new List<Renderer>();
        Vector2 m_Position;
        float m_Yaw, m_MountY;
        PlaceCheck m_Check;
        bool m_Waiting;
        uint m_Request;
        Furniture m_Blocker;
        float m_WaitUntil;
        int m_StartFrame;
        string m_Prompt = string.Empty;
        string m_Flash;
        float m_FlashUntil;

        void OnEnable()
        {
            s_Instance = this;
            FurnitureDirector.MoveAnswered += OnAnswer;
        }

        void OnDisable()
        {
            FurnitureDirector.MoveAnswered -= OnAnswer;
            End();
            if (s_Instance == this)
                s_Instance = null;
        }

        /// <summary>Lifts this furniture into move mode, if it can be moved.</summary>
        public static bool Begin(Furniture furniture) => s_Instance != null && s_Instance.Lift(furniture);

        bool Lift(Furniture furniture)
        {
            var director = FurnitureDirector.Instance;
            if (furniture == null || director == null || m_Target != null)
                return false;
            if (!furniture.Movable || furniture.InUse)
            {
                Toast(FurnitureRules.Explain(furniture.Movable ? PlaceCheck.InUse : PlaceCheck.NotMovable));
                return false;
            }
            m_FlashUntil = 0;
            m_Target = furniture;
            m_Yaw = furniture.Yaw;
            m_MountY = 0f;
            m_Position = furniture.GroundPosition;
            m_StartFrame = Time.frameCount;
            m_Waiting = false;
            BuildGhost(furniture, director.Settings);
            return true;
        }

        void BuildGhost(Furniture furniture, FurnitureSettings settings)
        {
            m_Ghost = new GameObject("FurnitureGhost").transform;
            m_GhostParts.Clear();
            m_Ghost.SetPositionAndRotation(furniture.transform.position,Quaternion.Euler(0,m_Yaw,0));
            if (furniture.WallMounted) m_Ghost.gameObject.SetActive(false);
            // Show the actual clearance, even under a table or between the feet of a machine.
            var corners = FurnitureRules.Corners(Vector2.zero,0,furniture.Footprint);
            for (int i=0; !furniture.WallMounted && i<corners.Length; i++)
            {
                var a = corners[i];
                var b = corners[(i+1)%corners.Length];
                var mid = (a+b)*.5f;
                var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                strip.name = "Footprint edge";
                var collider = strip.GetComponent<Collider>();
                collider.enabled = false;
                Destroy(collider);
                strip.transform.SetParent(m_Ghost,false);
                strip.transform.localPosition = new Vector3(mid.x,.045f,mid.y);
                strip.transform.localScale = new Vector3(Mathf.Max(.04f,Mathf.Abs(a.x-b.x)),.012f,
                    Mathf.Max(.04f,Mathf.Abs(a.y-b.y)));
                var edge = strip.GetComponent<MeshRenderer>();
                edge.sharedMaterial = settings.GhostOk;
                edge.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                m_GhostParts.Add(edge);
            }
            var root = furniture.transform;
            var toLocal = root.worldToLocalMatrix;
            // Hidden parts count too: a piece still in its flat-pack box is hidden until it's put up.
            foreach (var renderer in furniture.GetComponentsInChildren<MeshRenderer>(true))
            {
                // Nor the plain blocks that a model has replaced.
                if (renderer.name.StartsWith("BusyBox") || renderer.forceRenderingOff)
                    continue;
                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null)
                    continue;
                var part = new GameObject(renderer.name);
                part.transform.SetParent(m_Ghost, false);
                var m = toLocal * renderer.transform.localToWorldMatrix;
                part.transform.localPosition = m.GetColumn(3);
                part.transform.localRotation = m.rotation;
                part.transform.localScale = m.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var r = part.AddComponent<MeshRenderer>();
                var materials = new Material[filter.sharedMesh.subMeshCount];
                for (var i = 0; i < materials.Length; i++)
                    materials[i] = settings.GhostOk;
                r.sharedMaterials = materials;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                m_GhostParts.Add(r);
            }
        }

        void End()
        {
            if (m_Ghost != null)
                Destroy(m_Ghost.gameObject);
            m_Ghost = null;
            m_GhostParts.Clear();
            if (m_Target != null)
                s_EndedFrame = Time.frameCount;
            m_Target = null;
            m_Prompt = string.Empty;
            m_Waiting = false;
        }

        void Update()
        {
            if (m_Target == null)
            {
                if (m_Ghost) End();
                return;
            }
            var director = FurnitureDirector.Instance;
            var local = FirstPersonController.Local;
            var camera = Camera.main;
            if (director == null || local == null || camera == null || FirstPersonController.InputBlocked
                || FirstPersonController.SearchLocked || FirstPersonController.TrainingLocked || local.KnockedDown || local.Riding)
            {
                End();
                return;
            }
            var s = director.Settings;
            if (CancelPressed())
            {
                End();
                return;
            }
            if (m_Waiting)
            {
                if (Time.unscaledTime > m_WaitUntil)
                    m_Waiting = false;
                UpdatePrompt(s);
                return;
            }

            if (m_Target.WallMounted)
            {
                var area = director.GetArea(director.AreaAt(local.transform.position));
                var view = new Ray(camera.transform.position,camera.transform.forward);
                if (area == null || !WallMountRules.Aim(area.Walls,view,s.MoveReach,out var anchor,out m_Yaw))
                {
                    m_Ghost.gameObject.SetActive(false);
                    m_Blocker = null;
                    m_Check = PlaceCheck.NeedsWall;
                    UpdatePrompt(s);
                    return;
                }
                m_Ghost.gameObject.SetActive(true);
                m_Position = new Vector2(anchor.x,anchor.z);
                m_MountY = anchor.y;
                m_Ghost.SetPositionAndRotation(anchor,Quaternion.Euler(0,m_Yaw,0));
                m_Check = director.Check(m_Target,m_Position,m_Yaw,local.transform,out m_Blocker,m_MountY);
            }
            else
            {
                // Turn it.
                var turn = 0f;
                if (KeyBinds.Pressed(GameKey.Turn))
                    turn += s.RotateStep;
                if (Mouse.current != null)
                {
                    var wheel = Mouse.current.scroll.ReadValue().y;
                    if (wheel > 0.1f)
                        turn += s.RotateStep;
                    else if (wheel < -0.1f)
                        turn -= s.RotateStep;
                }
                if (Gamepad.current != null)
                {
                    if (Gamepad.current.rightShoulder.wasPressedThisFrame)
                        turn += s.RotateStep;
                    if (Gamepad.current.leftShoulder.wasPressedThisFrame)
                        turn -= s.RotateStep;
                }
                m_Yaw = FurnitureRules.SnapYaw(m_Yaw + turn, s.RotateStep);

                // Follow the look across the floor, between the closest and furthest hold distance.
                var floor = m_Target.transform.position.y;
                var ray = new Ray(camera.transform.position, camera.transform.forward);
                var player = new Vector2(local.transform.position.x, local.transform.position.z);
                var flatForward = new Vector2(camera.transform.forward.x, camera.transform.forward.z);
                flatForward = flatForward.sqrMagnitude > 1e-4f ? flatForward.normalized : Vector2.up;
                var distance = s.MaxHoldDistance;
                if (ray.direction.y < -0.05f)
                {
                    var t = (floor - ray.origin.y) / ray.direction.y;
                    var hit = ray.GetPoint(t);
                    distance = Vector2.Distance(player, new Vector2(hit.x, hit.z));
                }
                distance = Mathf.Clamp(distance, s.MinHoldDistance, s.MaxHoldDistance);
                var centre = player + flatForward * distance;
                // The look point is the middle of the footprint, not the piece's pivot.
                var pivot = centre - (FurnitureRules.ToWorld(m_Target.Footprint.Center, Vector2.zero, m_Yaw));
                m_Position = FurnitureRules.SnapPosition(pivot, s.Grid);

                m_Ghost.SetPositionAndRotation(new Vector3(m_Position.x, floor + 0.01f, m_Position.y), Quaternion.Euler(0f, m_Yaw, 0f));
                m_Check = director.Check(m_Target, m_Position, m_Yaw, local.transform, out m_Blocker);
            }
            var material = m_Check == PlaceCheck.Ok ? s.GhostOk : s.GhostBad;
            foreach (var r in m_GhostParts)
            {
                if (r != null && r.sharedMaterial != material)
                {
                    var materials = r.sharedMaterials;
                    for (var i = 0; i < materials.Length; i++)
                        materials[i] = material;
                    r.sharedMaterials = materials;
                }
            }

            if (Time.frameCount > m_StartFrame + 1 && PlacePressed() && m_Check == PlaceCheck.Ok)
            {
                m_Waiting = true;
                m_WaitUntil = Time.unscaledTime + 3f;
                director.RequestMove(m_Target, m_Position, m_Yaw, ++m_Request, m_MountY);
            }
            UpdatePrompt(s);
        }

        void UpdatePrompt(FurnitureSettings s)
        {
            if (m_Target == null)
                return;
            var name = m_Target.DisplayName;
            bool pad = Gamepad.current != null && Gamepad.current.lastUpdateTime >
                System.Math.Max(Keyboard.current?.lastUpdateTime ?? 0,Mouse.current?.lastUpdateTime ?? 0);
            var place = pad ? "X" : $"{KeyBinds.Label(GameKey.Use)} / click";
            var controls = pad ? "[LB / RB] turn   ·   [B] cancel" : $"[{KeyBinds.Label(GameKey.Turn)} / wheel] turn   ·   [right-click / Esc] cancel";
            if (m_Target.WallMounted) controls = "Aim to set height   ·   " + (pad ? "[B] cancel" : "[right-click / Esc] cancel");
            var status = m_Waiting ? "Putting it down..." : m_Check == PlaceCheck.Ok ? m_Target.WallMounted
                ? $"[{place}] Hang here at {m_MountY:0.0} m" : $"[{place}] Put the {name.ToLowerInvariant()} here"
                : m_Blocker ? $"Overlaps the {m_Blocker.DisplayName.ToLowerInvariant()}." : FurnitureRules.Explain(m_Check);
            var flash = Time.unscaledTime < m_FlashUntil ? $"\n{m_Flash}" : string.Empty;
            m_Prompt = $"MOVING: {name.ToUpperInvariant()}\n{status}\n{controls}{flash}";
        }

        void OnAnswer(uint request, PlaceCheck result)
        {
            if (m_Target == null || !m_Waiting || request != m_Request)
                return;
            m_Waiting = false;
            if (result == PlaceCheck.Ok)
                End();
            else
                Flash(FurnitureRules.Explain(result));
        }

        void Flash(string text)
        {
            m_Flash = text;
            m_FlashUntil = Time.unscaledTime + 2f;
        }

        static bool PlacePressed() =>
            KeyBinds.Pressed(GameKey.Use) ||
            (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
            (Gamepad.current != null && (Gamepad.current.buttonWest.wasPressedThisFrame));

        static bool CancelPressed() =>
            (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
            (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);

        static void Toast(string text)
        {
            var law = FindAnyObjectByType<UI.LawHudController>();
            if (law != null)
                law.Push(text, false);
        }

        /// <summary>For automated playtests: the pose and check the ghost shows now.</summary>
        public static string Debug() => s_Instance == null || s_Instance.m_Target == null ? "not moving"
            : $"{s_Instance.m_Target.DisplayName} at {s_Instance.m_Position} yaw {s_Instance.m_Yaw}: {s_Instance.m_Check}";
    }
}
