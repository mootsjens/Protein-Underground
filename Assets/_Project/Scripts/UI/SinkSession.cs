using System.Collections.Generic;
using ProteinUnderground.Audio;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// Pouring out by hand (0.1.15), local to the pouring player. At a sink with oat milk or kale smoothies the camera looks
    /// down into the basin and the next carton is in your hand: hold the mouse button (or A) and move up to tip it (or squeeze
    /// RT). A full carton pours at a small tilt, the last drops only when it's tipped right over (<see cref="GroceryRules.PourFlow"/>).
    /// When it's empty it gets a rinse under the tap and the host turns one unit into a rinsed carton (one request per carton,
    /// with the host's own range and cooldown checks), then the next carton comes. Tipping too hard splashes the counter:
    /// only a mess, nothing is lost. Esc / B stops; whatever is still in your hand stays full.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class SinkSession : MonoBehaviour
    {
        enum Phase { Idle, Pouring, Rinsing, Sending, Synced }

        static SinkSession s_Instance;

        /// <summary>True while the local player is pouring at a sink.</summary>
        public static bool IsPouring => s_Instance != null && s_Instance.m_Phase != Phase.Idle;

        /// <summary>Opens the sink view at this sink (the sink's root transform: basin at local y 0.9, the player on +z).</summary>
        public static bool Begin(Transform sink) => s_Instance != null && s_Instance.Open(sink);

        /// <summary>For automated playtests only: when 0..1, the carton is tipped this far as if the button were held.</summary>
        public static float DebugTilt = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Instance = null;
            DebugTilt = -1f;
        }

        [Header("Materials (set by the setup)")]
        [SerializeField] Material m_OatCarton;
        [SerializeField] Material m_OatLiquid;
        [SerializeField] Material m_KaleBottle;
        [SerializeField] Material m_KaleLiquid;
        [SerializeField] Material m_Cap;
        [SerializeField] Material m_Water;
        [SerializeField] Material m_Drain;

        Phase m_Phase;
        Transform m_Sink;
        Camera m_Camera, m_PlayerCamera;
        Transform m_Root, m_Carton, m_Stream, m_Swirl, m_TapStream, m_Level;
        readonly List<(Transform drop, Vector3 velocity, float landed)> m_Drops = new List<(Transform, Vector3, float)>();
        readonly List<Transform> m_Splats = new List<Transform>();
        Material m_Liquid;
        bool m_Kale;
        GrocerySettings m_Settings;
        float m_Left;       // 1 full, 0 empty
        float m_Tilt;       // 0 upright, 1 upside down
        float m_GrabY;
        bool m_Holding;
        float m_PhaseUntil;
        float m_NextGlug;
        float m_SwirlSize;
        int m_Poured;
        int m_Expected; // what should be left to pour once the host's backpack change arrives
        string m_Flash;
        float m_FlashUntil;

        VisualElement m_Panel;
        Label m_Title, m_Instruction, m_Status, m_Footer;

        static readonly Vector3 k_Hold = new Vector3(0.14f, 1.2f, 0.1f);   // carton base, in the sink's space
        float m_BasinTop = 0.965f; // where the water lands: the bottom of a hollow basin, or the top of a plain one
        const float k_CartonH = 0.2f;

        // ================================================================ life cycle

        void OnEnable()
        {
            s_Instance = this;
            BuildUi(GetComponent<UIDocument>().rootVisualElement);
            DisguiseDirector.RequestAnswered += OnAnswer;
        }

        void OnDisable()
        {
            DisguiseDirector.RequestAnswered -= OnAnswer;
            Close();
            if (s_Instance == this)
                s_Instance = null;
        }

        bool Open(Transform sink)
        {
            var director = DisguiseDirector.Instance;
            if (m_Phase != Phase.Idle || sink == null || director == null || NextProduct() < 0 || !PanelState.TryOpen(this))
                return false;
            m_Settings = director.GrocerySettings != null ? director.GrocerySettings : ScriptableObject.CreateInstance<GrocerySettings>();
            m_Sink = sink;
            m_Poured = 0;
            m_BasinTop = sink.TryGetComponent<World.HideoutPiece>(out _) ? World.HideoutPiece.BasinFloor : 0.965f;

            m_Root = new GameObject("SinkProps").transform;
            m_Root.SetParent(sink, false);
            var camGo = new GameObject("SinkCamera");
            camGo.transform.SetParent(sink, false);
            m_Camera = camGo.AddComponent<Camera>();
            m_Camera.fieldOfView = 55f;
            m_Camera.nearClipPlane = 0.03f;
            m_Camera.depth = 5f;
            m_Camera.GetUniversalAdditionalCameraData().renderPostProcessing = true; // the same colours as the player's own view
            camGo.transform.position = sink.TransformPoint(new Vector3(0f, 1.62f, 0.62f));
            camGo.transform.LookAt(sink.TransformPoint(new Vector3(0f, 1.0f, -0.05f)));

            m_PlayerCamera = FirstPersonController.Local != null ? FirstPersonController.Local.GetComponentInChildren<Camera>() : null;
            if (m_PlayerCamera != null)
                m_PlayerCamera.enabled = false;

            // The drain, and the swirl of liquid going down it.
            Prop(PrimitiveType.Cylinder, "Drain", m_Root, new Vector3(0f, m_BasinTop + 0.001f, 0f), new Vector3(0.07f, 0.001f, 0.07f), m_Drain);
            m_TapStream = Prop(PrimitiveType.Cylinder, "TapWater", m_Root, new Vector3(0f, (1.055f + m_BasinTop) * 0.5f, -0.2f), new Vector3(0.018f, (1.055f - m_BasinTop) * 0.5f, 0.018f), m_Water);
            m_TapStream.gameObject.SetActive(false);
            m_Panel.style.display = DisplayStyle.Flex;
            NextCarton();
            return true;
        }

        void Close()
        {
            foreach (var d in m_Drops)
                if (d.drop != null)
                    Destroy(d.drop.gameObject);
            m_Drops.Clear();
            m_Splats.Clear();
            if (m_Root != null)
                Destroy(m_Root.gameObject);
            m_Root = null;
            if (m_Camera != null)
                Destroy(m_Camera.gameObject);
            m_Camera = null;
            if (m_PlayerCamera != null)
                m_PlayerCamera.enabled = true;
            m_PlayerCamera = null;
            if (m_Panel != null)
                m_Panel.style.display = DisplayStyle.None;
            if (m_Phase != Phase.Idle)
                PanelState.Close(this);
            m_Phase = Phase.Idle;
        }

        void Stop(string message)
        {
            Close();
            if (!string.IsNullOrEmpty(message))
                Toast(message);
        }

        /// <summary>The grocery the host will pour next from the local backpack, or -1.</summary>
        static int NextProduct()
        {
            var director = DisguiseDirector.Instance;
            var state = GameState.Instance;
            var backpack = InventoryContainer.LocalBackpack;
            if (director == null || state == null || backpack == null)
                return -1;
            return GroceryRules.NextPour(backpack.Snapshot(), director.GroceryProducts(state.Catalog), director.StoreWrapperProducts(state.Catalog));
        }

        static int PourableLeft()
        {
            var director = DisguiseDirector.Instance;
            var state = GameState.Instance;
            var backpack = InventoryContainer.LocalBackpack;
            if (director == null || state == null || backpack == null)
                return 0;
            return GroceryRules.Pourable(backpack.Snapshot(), director.GroceryProducts(state.Catalog), director.StoreWrapperProducts(state.Catalog));
        }

        void NextCarton()
        {
            var product = NextProduct();
            if (product < 0)
            {
                Stop(m_Poured > 0
                    ? $"All poured out: {m_Poured} rinsed {(m_Poured == 1 ? "carton" : "cartons")}."
                    : string.Empty);
                return;
            }
            var definition = GameState.Instance != null ? GameState.Instance.Catalog.Get(product) : null;
            var name = definition != null ? definition.DisplayName : "Oat milk";
            m_Kale = definition != null && (definition.Id.ToLowerInvariant().Contains("kale") || name.ToLowerInvariant().Contains("kale"));
            m_Liquid = m_Kale ? m_KaleLiquid : m_OatLiquid;

            if (m_Carton != null)
                Destroy(m_Carton.gameObject);
            m_Carton = new GameObject("Carton").transform;
            m_Carton.SetParent(m_Root, false);
            m_Carton.localPosition = k_Hold + new Vector3(0.1f, -0.15f, 0.05f); // comes up into the hand
            if (m_Kale)
            {
                // A squat smoothie bottle with a fat green cap.
                Prop(PrimitiveType.Cylinder, "Bottle", m_Carton, new Vector3(0f, k_CartonH * 0.45f, 0f), new Vector3(0.085f, k_CartonH * 0.45f, 0.085f), m_KaleBottle);
                Prop(PrimitiveType.Sphere, "Shoulder", m_Carton, new Vector3(0f, k_CartonH * 0.9f, 0f), new Vector3(0.085f, 0.05f, 0.085f), m_KaleBottle);
                Prop(PrimitiveType.Cylinder, "Cap", m_Carton, new Vector3(0f, k_CartonH * 0.98f, 0f), new Vector3(0.04f, 0.015f, 0.04f), m_Cap);
            }
            else
            {
                // A gable-top oat milk carton.
                Prop(PrimitiveType.Cube, "Body", m_Carton, new Vector3(0f, k_CartonH * 0.4f, 0f), new Vector3(0.085f, k_CartonH * 0.8f, 0.085f), m_OatCarton);
                var gable = Prop(PrimitiveType.Cube, "Gable", m_Carton, new Vector3(0f, k_CartonH * 0.86f, 0f), new Vector3(0.06f, 0.06f, 0.085f), m_OatCarton);
                gable.localRotation = Quaternion.Euler(0f, 0f, 45f);
                Prop(PrimitiveType.Cube, "Fin", m_Carton, new Vector3(0f, k_CartonH * 0.99f, 0f), new Vector3(0.012f, 0.025f, 0.085f), m_OatCarton);
                Prop(PrimitiveType.Cube, "Stripe", m_Carton, new Vector3(0f, k_CartonH * 0.35f, 0.0435f), new Vector3(0.086f, 0.04f, 0.002f), m_Cap);
            }
            // The level you can see through the side window.
            m_Level = Prop(PrimitiveType.Cube, "Level", m_Carton, new Vector3(-0.0435f, 0f, 0f), new Vector3(0.002f, 0.001f, 0.03f), m_Liquid);

            if (m_Stream == null)
            {
                m_Stream = Prop(PrimitiveType.Cylinder, "Stream", m_Root, Vector3.zero, new Vector3(0.016f, 0.05f, 0.016f), m_Liquid);
                m_Swirl = Prop(PrimitiveType.Cylinder, "Swirl", m_Root, new Vector3(0f, m_BasinTop + 0.002f, 0f), Vector3.one * 0.001f, m_Liquid);
            }
            m_Stream.GetComponent<Renderer>().sharedMaterial = m_Liquid;
            m_Swirl.GetComponent<Renderer>().sharedMaterial = m_Liquid;
            m_Stream.gameObject.SetActive(false);

            m_Left = 1f;
            m_Tilt = 0f;
            m_Holding = false;
            m_Phase = Phase.Pouring;
            var left = PourableLeft();
            m_Title.text = $"THE SINK  ·  {name.ToUpperInvariant()}  ·  {left} to pour";
            m_Instruction.text = "Tip it over the drain.";
        }

        // ================================================================ every frame

        void Update()
        {
            if (m_Phase == Phase.Idle)
                return;
            if (CancelPressed())
            {
                Stop(m_Poured > 0 ? $"Stopped pouring: {m_Poured} rinsed {(m_Poured == 1 ? "carton" : "cartons")}." : "Stopped pouring.");
                return;
            }
            if (m_Sink == null || FirstPersonController.Local == null)
            {
                Close();
                return;
            }
            UpdateDrops();
            m_SwirlSize = Mathf.MoveTowards(m_SwirlSize, m_Stream != null && m_Stream.gameObject.activeSelf ? 0.2f : 0f, Time.deltaTime * 0.35f);
            if (m_Swirl != null)
            {
                m_Swirl.localScale = new Vector3(Mathf.Max(0.001f, m_SwirlSize), 0.0008f, Mathf.Max(0.001f, m_SwirlSize));
                m_Swirl.Rotate(0f, 360f * Time.deltaTime, 0f, Space.Self);
            }

            switch (m_Phase)
            {
                case Phase.Pouring:
                    UpdatePour();
                    break;
                case Phase.Rinsing:
                    // Under the tap for a moment, then shake it off.
                    var t = 1f - Mathf.Clamp01((m_PhaseUntil - Time.unscaledTime) / 0.8f);
                    m_Carton.localPosition = Vector3.Lerp(m_Carton.localPosition, new Vector3(0.0f, 0.99f, -0.12f), Time.deltaTime * 10f);
                    m_Carton.localRotation = Quaternion.Euler(0f, 0f, t > 0.7f ? Mathf.Sin(Time.unscaledTime * 50f) * 15f : 0f);
                    m_TapStream.gameObject.SetActive(t < 0.75f);
                    if (Time.unscaledTime >= m_PhaseUntil)
                    {
                        m_TapStream.gameObject.SetActive(false);
                        m_Phase = Phase.Sending;
                        m_PhaseUntil = Time.unscaledTime + 4f;
                        m_Expected = PourableLeft() - 1;
                        DisguiseDirector.Instance?.RequestPour();
                    }
                    break;
                case Phase.Sending:
                    if (Time.unscaledTime >= m_PhaseUntil)
                        Stop("The sink didn't answer. Try again.");
                    break;
                case Phase.Synced:
                    // The answer can arrive before the backpack change: wait for it, so the next carton is a real one.
                    if (PourableLeft() <= m_Expected || Time.unscaledTime >= m_PhaseUntil)
                        NextCarton();
                    break;
            }
            UpdateStatus();
        }

        void UpdatePour()
        {
            var s = m_Settings;
            if (PrimaryPressed())
            {
                m_Holding = true;
                m_GrabY = MouseY() - m_Tilt * Screen.height * 0.35f;
            }
            if (PrimaryReleased())
                m_Holding = false;
            var target = 0f;
            if (m_Holding && PrimaryHeld())
                target = Mathf.Clamp01((MouseY() - m_GrabY) / (Screen.height * 0.35f));
            if (Gamepad.current != null)
                target = Mathf.Max(target, Gamepad.current.rightTrigger.ReadValue());
            if (DebugTilt >= 0f)
                target = Mathf.Clamp01(DebugTilt);
            m_Tilt = Mathf.MoveTowards(m_Tilt, target, Time.deltaTime * 2.5f);

            // The carton swings over the drain as it tips, mouth first.
            var over = Mathf.Clamp01(m_Tilt * 2.5f);
            var hold = Vector3.Lerp(k_Hold, new Vector3(0.1f, 1.2f + m_Tilt * 0.12f, 0.02f), over);
            m_Carton.localPosition = Vector3.Lerp(m_Carton.localPosition, hold, Time.deltaTime * 12f);
            m_Carton.localRotation = Quaternion.Euler(0f, 0f, m_Tilt * 150f);

            var flow = GroceryRules.PourFlow(m_Tilt, m_Left, Time.deltaTime, s);
            m_Left = Mathf.Max(0f, m_Left - flow);
            var flowing = flow > 0f;
            var mouth = m_Carton.TransformPoint(new Vector3(-0.03f, k_CartonH, 0f));
            m_Stream.gameObject.SetActive(flowing);
            if (flowing)
            {
                var local = m_Root.InverseTransformPoint(mouth);
                var fall = Mathf.Max(0.01f, local.y - m_BasinTop);
                var thick = Mathf.Lerp(0.008f, 0.03f, Mathf.Clamp01(flow / Mathf.Max(0.0001f, Time.deltaTime) * s.PourSecondsAtFullTilt));
                m_Stream.localPosition = new Vector3(local.x, m_BasinTop + fall * 0.5f, local.z);
                m_Stream.localScale = new Vector3(thick, fall * 0.5f, thick);
                m_Swirl.localPosition = new Vector3(local.x * 0.5f, m_BasinTop + 0.002f, local.z * 0.5f);
                if (Time.unscaledTime >= m_NextGlug)
                {
                    GameAudio.PlayLocal(SoundId.Glug);
                    m_NextGlug = Time.unscaledTime + Mathf.Lerp(0.55f, 0.28f, m_Tilt);
                }
                if (m_Tilt > s.PourSplashTilt && Random.value < 0.5f)
                    Splash(local);
            }
            // The level inside drops (seen through the side).
            var h = Mathf.Max(0.001f, k_CartonH * 0.78f * m_Left);
            m_Level.localScale = new Vector3(0.002f, h, 0.03f);
            m_Level.localPosition = new Vector3(-0.0435f, h * 0.5f, 0f);

            if (m_Left <= 0.001f)
            {
                m_Holding = false;
                m_Stream.gameObject.SetActive(false);
                m_Phase = Phase.Rinsing;
                m_PhaseUntil = Time.unscaledTime + 0.8f;
                m_Instruction.text = "Empty! A quick rinse under the tap...";
            }
            else if (m_Tilt > 0.1f && !flowing && m_Left < 0.5f)
                m_Instruction.text = "Nearly empty: tip it further.";
            else if (m_Tilt > s.PourSplashTilt && flowing)
                Flash("Easy! It's splashing all over the counter.");
        }

        void Splash(Vector3 at)
        {
            if (m_Drops.Count > 40)
                return;
            var drop = Prop(PrimitiveType.Sphere, "Drop", m_Root, at + new Vector3(0f, -0.05f, 0f), Vector3.one * 0.018f, m_Liquid);
            var v = new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(0.4f, 1.1f), Random.Range(-0.4f, 0.7f));
            m_Drops.Add((drop, v, -1f));
        }

        void UpdateDrops()
        {
            for (var i = m_Drops.Count - 1; i >= 0; i--)
            {
                var (drop, v, landed) = m_Drops[i];
                if (drop == null)
                {
                    m_Drops.RemoveAt(i);
                    continue;
                }
                if (landed < 0f)
                {
                    v.y -= 9.8f * Time.deltaTime;
                    var p = drop.localPosition + v * Time.deltaTime;
                    // The counter around the basin is about level with its rim.
                    if (p.y <= m_BasinTop)
                    {
                        p.y = m_BasinTop + 0.002f;
                        drop.localScale = new Vector3(Random.Range(0.03f, 0.06f), 0.002f, Random.Range(0.03f, 0.06f));
                        landed = Time.unscaledTime;
                    }
                    drop.localPosition = p;
                    m_Drops[i] = (drop, v, landed);
                }
                else if (Time.unscaledTime - landed > 6f)
                {
                    Destroy(drop.gameObject);
                    m_Drops.RemoveAt(i);
                }
            }
        }

        void OnAnswer(CoverRequestResult result, int index, int count)
        {
            if (m_Phase != Phase.Sending)
                return;
            switch (result)
            {
                case CoverRequestResult.Poured:
                    m_Poured += count;
                    m_Expected = Mathf.Min(m_Expected, PourableLeft() - count + 1);
                    m_Phase = Phase.Synced;
                    m_PhaseUntil = Time.unscaledTime + 1.5f;
                    break;
                case CoverRequestResult.Wait:
                    m_Phase = Phase.Rinsing; // the host's cooldown: ask again in a moment
                    m_PhaseUntil = Time.unscaledTime + 0.3f;
                    break;
                case CoverRequestResult.NoRoom:
                    Stop("No room in your backpack.");
                    break;
                default:
                    Stop(string.Empty); // the law HUD explains (too far, nothing to pour...)
                    break;
            }
        }

        // ================================================================ helpers

        Transform Prop(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            if (material != null)
                renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        static float MouseY() => Mouse.current != null ? Mouse.current.position.ReadValue().y : 0f;

        static bool PrimaryPressed() =>
            (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);

        static bool PrimaryHeld() =>
            (Mouse.current != null && Mouse.current.leftButton.isPressed) ||
            (Gamepad.current != null && Gamepad.current.buttonSouth.isPressed);

        static bool PrimaryReleased() =>
            (Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonSouth.wasReleasedThisFrame);

        static bool CancelPressed() =>
            (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);

        void Flash(string text)
        {
            m_Flash = text;
            m_FlashUntil = Time.unscaledTime + 1.5f;
        }

        void UpdateStatus()
        {
            var flash = Time.unscaledTime < m_FlashUntil ? $"   ·   {m_Flash}" : string.Empty;
            m_Status.text = $"{Mathf.RoundToInt(m_Left * 100f)}% left{flash}";
        }

        static void Toast(string text)
        {
            var law = FindAnyObjectByType<LawHudController>();
            if (law != null)
                law.Push(text, false);
        }

        void BuildUi(VisualElement root)
        {
            m_Panel = new VisualElement { name = "sink", pickingMode = PickingMode.Ignore };
            m_Panel.style.position = Position.Absolute;
            m_Panel.style.left = m_Panel.style.right = m_Panel.style.top = m_Panel.style.bottom = 0;
            var banner = new VisualElement { pickingMode = PickingMode.Ignore };
            banner.style.position = Position.Absolute;
            banner.style.left = Length.Percent(20);
            banner.style.right = Length.Percent(20);
            banner.style.top = 12;
            banner.style.backgroundColor = new Color(0.1f, 0.14f, 0.16f, 0.86f);
            banner.style.paddingLeft = banner.style.paddingRight = 14;
            banner.style.paddingTop = banner.style.paddingBottom = 8;
            banner.style.borderTopLeftRadius = banner.style.borderTopRightRadius = 6;
            banner.style.borderBottomLeftRadius = banner.style.borderBottomRightRadius = 6;
            m_Title = NewLabel(banner, 15, new Color(0.7f, 0.92f, 1f), true);
            m_Instruction = NewLabel(banner, 19, Color.white, true);
            m_Instruction.style.whiteSpace = WhiteSpace.Normal;
            m_Status = NewLabel(banner, 13, new Color(0.8f, 0.8f, 0.75f), false);
            m_Panel.Add(banner);
            m_Footer = NewLabel(m_Panel, 14, new Color(1f, 1f, 1f, 0.85f), false);
            m_Footer.style.position = Position.Absolute;
            m_Footer.style.left = 0;
            m_Footer.style.right = 0;
            m_Footer.style.bottom = 118;
            m_Footer.style.unityTextAlign = TextAnchor.MiddleCenter;
            m_Footer.text = "Hold click / A and move up: tip   ·   RT: tip   ·   Esc / B: stop pouring";
            root.Add(m_Panel);
            m_Panel.style.display = DisplayStyle.None;
        }

        static Label NewLabel(VisualElement parent, int size, Color color, bool bold)
        {
            var label = new Label { pickingMode = PickingMode.Ignore };
            label.style.fontSize = size;
            label.style.color = color;
            if (bold)
                label.style.unityFontStyleAndWeight = FontStyle.Bold;
            parent.Add(label);
            return label;
        }
    }
}
