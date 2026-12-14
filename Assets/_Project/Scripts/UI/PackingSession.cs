using System.Collections.Generic;
using ProteinUnderground.Audio;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// The packing view at the garage workbench, local to the packing player. The camera looks down at the
    /// bench, greybox props appear on it, and the player packs one unit at a time with the mouse or a gamepad
    /// (left stick moves a hand, A grabs, the right trigger tilts the bottle):
    /// milk is poured into an oat-milk carton, the flaps folded, the top sealed and stamped; eggs are nested in
    /// the foam tray of a tofu box, covered with silken tofu, cling-filmed and labelled. Each finished unit gets a
    /// score (<see cref="PackingRules"/>) and is sent to the host, which checks it and packs it.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public partial class PackingSession : MonoBehaviour
    {
        const float k_HandSpeed = 0.9f; // screen heights per second at full stick
        const float k_ResultSeconds = 2.2f;
        const float k_RestoreDrift = 2.5f; // metres: further than this, the player was moved on purpose
        const string k_PracticeKey = "ProteinUnderground.Practice.";

        [Header("Greybox materials (set by the setup)")]
        [SerializeField] Material m_Carton;
        [SerializeField] Material m_MilkMat;
        [SerializeField] Material m_BottleMat;
        [SerializeField] Material m_Egg;
        [SerializeField] Material m_Yolk;
        [SerializeField] Material m_Foam;
        [SerializeField] Material m_TofuBox;
        [SerializeField] Material m_Tofu;
        [SerializeField] Material m_Film;
        [SerializeField] Material m_Label;
        [SerializeField] Material m_ClothMat;
        [SerializeField] Material m_Ink;
        [SerializeField] Material m_EggCarton;
        [SerializeField] Material m_Powder;
        [SerializeField] Material m_KaleBag;

        enum Phase { Idle, Asking, Packing, Sending, Result }

        enum Step { Pour, Fold, Seal, Stamp, Nest, Tofu, Film, Label, Weigh, Tip, HeatSeal, BagLabel, Scrape }

        static PackingSession s_Instance;

        /// <summary>True while the local player is at the bench in the packing view (or waiting to get in).</summary>
        public static bool IsPacking => s_Instance != null && s_Instance.m_Phase != Phase.Idle;
        /// <summary>The spot this player last asked to pack at (-1: none yet).</summary>
        public static int LastSpot => s_Instance != null ? s_Instance.m_Spot : -1;

        /// <summary>Asks the host for a packing spot; the view opens when it agrees.</summary>
        public static void Begin(int spot)
        {
            if (s_Instance != null)
                s_Instance.RequestBegin(spot);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Instance = null;

        Phase m_Phase;
        Step m_Step;
        int m_Spot = -1;
        int m_Slot = -1;
        int m_CoverIndex = -1;
        CoverDefinition m_Cover;
        PackingSettings m_Settings;
        float m_Practice = 1f;
        float m_PhaseUntil;
        float m_StepStart;
        int m_UnitsDone;
        bool m_StorePackaging; // this unit goes into store-bought packaging (silken tofu: scoop it out first)

        // view
        Camera m_PlayerCamera;
        Vector3 m_SavedPosition;
        float m_SavedYaw;
        bool m_HasPose;
        Camera m_Camera;
        Transform m_Root;
        readonly Dictionary<Collider, Transform> m_Pickable = new Dictionary<Collider, Transform>();
        Font m_Font;

        // input
        Vector2 m_Cursor;
        bool m_UsingPad;
        readonly Queue<(float time, Vector2 pos)> m_Trail = new Queue<(float, Vector2)>();
        float m_Speed;
        Vector2 m_LastCursor;
        Vector2 m_LastMouse;

        // UI
        VisualElement m_Panel, m_Hand, m_ResultBox;
        Label m_Title, m_Instruction, m_Status, m_Footer, m_ResultGrade, m_ResultLine;

        // milk
        Transform m_Bottle, m_CartonBody, m_FillBar, m_Stream, m_Puddle, m_LeftFlap, m_RightFlap, m_Gable, m_SealStrip, m_StampTool, m_StampMark;
        readonly List<Transform> m_SealDots = new List<Transform>();
        bool m_HoldingBottle;
        float m_GrabY;
        MilkPack m_Milk;
        bool m_LeftDone, m_RightDone, m_GableDone;
        bool[] m_SealSegments = new bool[6];

        // eggs
        readonly List<Transform> m_Eggs = new List<Transform>();
        readonly List<Vector3> m_EggHome = new List<Vector3>();
        readonly List<Vector3> m_Cups = new List<Vector3>();
        bool[] m_CupFull = new bool[12];
        readonly List<(Transform drip, float wiped)> m_Drips = new List<(Transform, float)>();
        Transform m_Carried, m_Cloth, m_TofuSlab, m_TofuBoxRoot, m_FilmWrap, m_LabelTool;
        Vector3 m_ClothHome, m_SlabHome;
        int m_EggsLeft;
        EggPack m_EggResult;
        float m_FilmTurns, m_LastAngle;
        // store-bought silken tofu (0.1.11): the cups are scooped out of a real block first
        float[] m_TofuScoop = new float[12];
        bool[] m_Torn = new bool[12];
        readonly List<Transform> m_Hollows = new List<Transform>();
        Transform m_Spoon;
        float m_NextScoopTick;
        bool m_Circling;
        float m_NextTape;

        // ================================================================ life cycle

        void OnEnable()
        {
            s_Instance = this;
            m_Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildUi(GetComponent<UIDocument>().rootVisualElement);
            DisguiseDirector.RequestAnswered += OnAnswer;
        }

        void OnDisable()
        {
            DisguiseDirector.RequestAnswered -= OnAnswer;
            CloseView();
            m_Phase = Phase.Idle;
            if (s_Instance == this)
                s_Instance = null;
        }

        void RequestBegin(int spot)
        {
            var director = DisguiseDirector.Instance;
            if (m_Phase != Phase.Idle || director == null || PanelState.IsOpen)
                return;
            m_Spot = spot;
            m_Phase = Phase.Asking;
            m_PhaseUntil = Time.unscaledTime + 5f;
            m_UnitsDone = 0;
            director.RequestStartPack(spot);
        }

        void OnAnswer(CoverRequestResult result, int index, int count)
        {
            switch (result)
            {
                case CoverRequestResult.PackStarted when m_Phase == Phase.Asking:
                    if (!OpenView())
                    {
                        DisguiseDirector.Instance?.RequestEndPack();
                        m_Phase = Phase.Idle;
                        return;
                    }
                    StartNextUnit();
                    break;
                case CoverRequestResult.UnitPacked when m_Phase == Phase.Sending:
                    m_UnitsDone++;
                    if (m_Cover != null)
                        PlayerPrefs.SetInt(k_PracticeKey + m_Cover.Id, PlayerPrefs.GetInt(k_PracticeKey + m_Cover.Id, 0) + 1);
                    ShowResult(count, false);
                    break;
                case CoverRequestResult.UnitRuined when m_Phase == Phase.Sending:
                    ShowResult(0, true);
                    break;
                case CoverRequestResult.TooFast when m_Phase == Phase.Sending:
                    Flash("Big Ron: \"Nobody packs that fast. Do it properly.\"");
                    BuildUnit();
                    break;
                case CoverRequestResult.PackEnded when m_Phase != Phase.Idle && m_Phase != Phase.Asking:
                    Leave(false);
                    break;
                case CoverRequestResult.PackEnded:
                case CoverRequestResult.PackStarted:
                    break;
                default:
                    if (m_Phase == Phase.Asking)
                        m_Phase = Phase.Idle; // the law HUD explains why (spot taken, no wrappers...)
                    else if (m_Phase == Phase.Sending)
                        Leave(true);
                    break;
            }
        }

        // ================================================================ the view

        bool OpenView()
        {
            var director = DisguiseDirector.Instance;
            var spot = director != null ? director.GetSpot(m_Spot) : null;
            if (spot == null || !PanelState.TryOpen(this))
                return false;
            m_Settings = director.PackingSettings != null ? director.PackingSettings : ScriptableObject.CreateInstance<PackingSettings>();

            m_Root = new GameObject("PackingProps").transform;
            m_Root.SetParent(spot, false);
            // Props use x = right on screen, y = up, z = away from the camera.
            m_Root.localRotation = Quaternion.Euler(0f, 180f, 0f);

            var camGo = new GameObject("PackingCamera");
            camGo.transform.SetParent(spot, false);
            m_Camera = camGo.AddComponent<Camera>();
            m_Camera.fieldOfView = 50f;
            m_Camera.nearClipPlane = 0.03f;
            m_Camera.depth = 5f;
            camGo.transform.position = spot.TransformPoint(new Vector3(0f, 0.6f, 0.36f));
            camGo.transform.LookAt(spot.TransformPoint(new Vector3(0f, 0f, -0.02f)));

            m_PlayerCamera = null;
            m_HasPose = false;
            var local = FirstPersonController.Local;
            if (local != null)
            {
                // Remember exactly where the player stood, to put them back there on the way out.
                m_SavedPosition = local.transform.position;
                m_SavedYaw = local.transform.eulerAngles.y;
                m_HasPose = true;
                m_PlayerCamera = local.GetComponentInChildren<Camera>();
            }
            if (m_PlayerCamera != null)
                m_PlayerCamera.enabled = false;

            m_Cursor = Mouse.current != null ? Mouse.current.position.ReadValue() : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            m_Trail.Clear();
            m_LastMouse = m_Cursor;
            m_Panel.style.display = DisplayStyle.Flex;
            return true;
        }

        void CloseView()
        {
            ClearProps();
            if (m_Root != null)
                Destroy(m_Root.gameObject);
            m_Root = null;
            if (m_Camera != null)
                Destroy(m_Camera.gameObject);
            m_Camera = null;
            if (m_PlayerCamera != null)
                m_PlayerCamera.enabled = true;
            m_PlayerCamera = null;
            if (m_HasPose)
            {
                m_HasPose = false;
                var local = FirstPersonController.Local;
                // Back to the exact spot by the bench, unless the player was moved on purpose meanwhile
                // (hauled to jail, sent to bed at the end of the day): then leave them where they are.
                if (local != null && PackingRules.ShouldRestorePose(m_SavedPosition, local.transform.position, k_RestoreDrift))
                    local.TeleportTo(m_SavedPosition, m_SavedYaw);
            }
            if (m_Panel != null)
                m_Panel.style.display = DisplayStyle.None;
            PanelState.Close(this);
        }

        /// <summary>Leaves the bench. A half-done unit simply stays unpacked.</summary>
        void Leave(bool tellHost)
        {
            if (tellHost)
                DisguiseDirector.Instance?.RequestEndPack();
            CloseView();
            m_Phase = Phase.Idle;
        }

        void StartNextUnit()
        {
            var director = DisguiseDirector.Instance;
            var state = GameState.Instance;
            var backpack = InventoryContainer.LocalBackpack;
            if (director == null || state == null || backpack == null)
            {
                Leave(true);
                return;
            }
            var slots = backpack.Snapshot();
            var covers = director.CoverProducts(state.Catalog);
            var storeWrappers = director.StoreWrapperProducts(state.Catalog);
            var wrapperSlots = director.WrapperSlots(m_Spot);
            m_Slot = DisguiseRules.NextWrappable(slots, covers, director.WrapperProducts(state.Catalog), state.Now, wrapperSlots, storeWrappers);
            if (m_Slot < 0)
            {
                Leave(true);
                Toast(m_UnitsDone > 0 ? $"All packed: {m_UnitsDone} {(m_UnitsDone == 1 ? "unit" : "units")}." : "Nothing left to pack.");
                return;
            }
            m_CoverIndex = DisguiseRules.CoverFor(slots[m_Slot].ProductIndex, covers);
            m_Cover = director.GetCover(m_CoverIndex);
            m_StorePackaging = DisguiseRules.UsesStorePackaging(wrapperSlots ?? slots, m_CoverIndex, storeWrappers);
            m_Practice = PackingRules.PracticeScale(PlayerPrefs.GetInt(k_PracticeKey + m_Cover.Id, 0), m_Settings);
            var product = state.Catalog.Get(slots[m_Slot].ProductIndex);
            m_PourWhat = product != null && product.Id != "milk" ? product.DisplayName.ToLowerInvariant() : "milk"; // shakes go in cartons too (0.1.24)
            m_Title.text = $"PACKING {product?.SaleName.ToUpperInvariant()} INTO {m_Cover.PluralName.ToUpperInvariant()}";
            BuildUnit();
        }

        void BuildUnit()
        {
            ClearProps();
            m_Phase = Phase.Packing;
            m_ResultBox.style.display = DisplayStyle.None;
            // Eggs are packed from straight above; a carton is watched from the front, to see the fill line.
            var spot = m_Root.parent;
            var carton = m_Cover.Style != PackStyle.Box; // powder is weighed from the front too, to read the scale
            m_Camera.transform.position = spot.TransformPoint(carton ? new Vector3(0f, 0.36f, 0.44f) : new Vector3(0f, 0.6f, 0.36f));
            m_Camera.transform.LookAt(spot.TransformPoint(carton ? new Vector3(0f, 0.09f, -0.05f) : new Vector3(0f, 0f, -0.02f)));
            if (m_Cover.Style == PackStyle.Carton)
                BuildMilk();
            else if (m_Cover.Style == PackStyle.Powder)
                BuildPowder();
            else
                BuildEggs();
            UpdateStatus();
        }

        void ClearProps()
        {
            m_Pickable.Clear();
            m_Eggs.Clear();
            m_EggHome.Clear();
            m_Cups.Clear();
            m_Hollows.Clear();
            m_Spoon = null;
            m_Drips.Clear();
            m_SealDots.Clear();
            m_Carried = null;
            m_HoldingBottle = false;
            m_Circling = false;
            if (m_Root == null)
                return;
            for (var i = m_Root.childCount - 1; i >= 0; i--)
                Destroy(m_Root.GetChild(i).gameObject);
        }

        void SetStep(Step step, string instruction)
        {
            m_Step = step;
            m_StepStart = Time.time;
            m_Instruction.text = instruction;
        }

        // ================================================================ props

        Transform Prop(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Material material, bool pickable)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent != null ? parent : m_Root, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            var collider = go.GetComponent<Collider>();
            if (pickable)
                m_Pickable[collider] = go.transform;
            else
                Destroy(collider);
            return go.transform;
        }

        Transform Pivot(string name, Transform parent, Vector3 position)
        {
            var go = new GameObject(name).transform;
            go.SetParent(parent != null ? parent : m_Root, false);
            go.localPosition = position;
            return go;
        }

        TextMesh Text(Transform parent, string text, Vector3 position, float size, Color color, bool flat = true)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = flat ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity; // flat: lying face up
            var mesh = go.AddComponent<TextMesh>();
            mesh.font = m_Font;
            mesh.fontSize = 48;
            mesh.characterSize = size;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.fontStyle = FontStyle.Bold;
            mesh.color = color;
            mesh.text = text;
            go.GetComponent<MeshRenderer>().sharedMaterial = m_Font.material;
            return mesh;
        }

        // ================================================================ milk

        const float k_CartonW = 0.09f, k_CartonH = 0.17f;
        static readonly Vector3 k_CartonPos = new Vector3(0.07f, 0f, 0.02f);
        static readonly Vector3 k_BottleHome = new Vector3(-0.16f, 0.11f, 0f);

        string m_PourWhat = "milk";

        void BuildMilk()
        {
            m_Milk = new MilkPack { StampError = -1f };
            m_LeftDone = m_RightDone = m_GableDone = false;
            m_SealSegments = new bool[6];

            var carton = Pivot("Carton", null, k_CartonPos);
            m_CartonBody = Prop(PrimitiveType.Cube, "Body", carton, new Vector3(0f, k_CartonH * 0.5f, 0f), new Vector3(k_CartonW, k_CartonH, k_CartonW), m_Carton, true);
            // Fill gauge on the front: a milk bar and the red fill line.
            m_FillBar = Prop(PrimitiveType.Cube, "Fill", carton, new Vector3(0f, 0f, -k_CartonW * 0.5f - 0.002f), new Vector3(0.03f, 0.001f, 0.002f), m_MilkMat, false);
            Prop(PrimitiveType.Cube, "FillLine", carton, new Vector3(0f, k_CartonH * m_Settings.TargetFill, -k_CartonW * 0.5f - 0.003f),
                new Vector3(0.05f, 0.004f, 0.002f), m_Ink, false);

            var top = k_CartonH;
            m_LeftFlap = Pivot("LeftFlapHinge", carton, new Vector3(-k_CartonW * 0.5f, top, 0f));
            Prop(PrimitiveType.Cube, "LeftFlap", m_LeftFlap, new Vector3(0f, 0.022f, 0f), new Vector3(0.004f, 0.044f, k_CartonW * 0.95f), m_Carton, true);
            m_LeftFlap.localRotation = Quaternion.Euler(0f, 0f, 20f);
            m_RightFlap = Pivot("RightFlapHinge", carton, new Vector3(k_CartonW * 0.5f, top, 0f));
            Prop(PrimitiveType.Cube, "RightFlap", m_RightFlap, new Vector3(0f, 0.022f, 0f), new Vector3(0.004f, 0.044f, k_CartonW * 0.95f), m_Carton, true);
            m_RightFlap.localRotation = Quaternion.Euler(0f, 0f, -20f);
            m_Gable = Pivot("GableHinge", carton, new Vector3(0f, top, k_CartonW * 0.5f));
            Prop(PrimitiveType.Cube, "Gable", m_Gable, new Vector3(0f, 0.03f, 0f), new Vector3(k_CartonW, 0.06f, 0.004f), m_Carton, true);

            m_Bottle = Prop(PrimitiveType.Cylinder, "MilkBottle", null, k_BottleHome, new Vector3(0.055f, 0.11f, 0.055f), m_BottleMat, true);
            Prop(PrimitiveType.Cylinder, "Cap", m_Bottle, new Vector3(0f, 1.05f, 0f), new Vector3(0.5f, 0.08f, 0.5f), m_Ink, false);
            m_Stream = Prop(PrimitiveType.Cylinder, "Stream", null, Vector3.zero, new Vector3(0.008f, 0.05f, 0.008f), m_MilkMat, false);
            m_Stream.gameObject.SetActive(false);
            m_Puddle = Prop(PrimitiveType.Cylinder, "Puddle", null, new Vector3(0.0f, 0.001f, -0.07f), new Vector3(0.001f, 0.001f, 0.001f), m_MilkMat, false);
            m_Puddle.gameObject.SetActive(false);

            m_StampTool = Prop(PrimitiveType.Cube, "Stamp", null, new Vector3(0.21f, 0.03f, -0.04f), new Vector3(0.06f, 0.06f, 0.035f), m_Ink, false);
            m_StampTool.gameObject.SetActive(false);

            SetStep(Step.Pour, $"POUR: grab the {m_PourWhat} bottle and hold. Move up to tilt it (or squeeze RT). Fill to the line on the carton, gently.");
        }

        void UpdateMilk(bool pressed, bool held, bool released, Transform hit)
        {
            var s = m_Settings;
            switch (m_Step)
            {
                case Step.Pour:
                {
                    if (pressed && hit == m_Bottle)
                    {
                        m_HoldingBottle = true;
                        m_GrabY = m_Cursor.y;
                    }
                    var flowing = false;
                    if (m_HoldingBottle && held)
                    {
                        var tilt = Mathf.Clamp01((m_Cursor.y - m_GrabY) / (Screen.height * 0.3f));
                        if (Gamepad.current != null)
                            tilt = Mathf.Max(tilt, Gamepad.current.rightTrigger.ReadValue());
                        m_Bottle.localPosition = Vector3.Lerp(m_Bottle.localPosition, new Vector3(-0.025f, 0.25f, k_CartonPos.z), Time.deltaTime * 12f);
                        m_Bottle.localRotation = Quaternion.Euler(0f, 0f, -20f - tilt * 100f);
                        var flow = s.PourRate * Mathf.Clamp01((tilt - 0.15f) / 0.85f) * Time.deltaTime;
                        if (flow > 0f)
                        {
                            flowing = true;
                            var spillTilt = Mathf.Min(1f, s.SpillTilt * m_Practice);
                            var spill = tilt > spillTilt ? flow * 0.6f : 0f;
                            m_Milk.Fill += flow - spill;
                            m_Milk.Spilled += spill;
                            if (m_Milk.Fill > 1f)
                            {
                                m_Milk.Spilled += m_Milk.Fill - 1f;
                                m_Milk.Fill = 1f;
                            }
                        }
                    }
                    if (released && m_HoldingBottle)
                    {
                        m_HoldingBottle = false;
                        if (m_Milk.Fill >= 0.35f)
                        {
                            m_Bottle.gameObject.SetActive(false);
                            SetStep(Step.Fold, "FOLD: click the two side flaps in, then fold the top flap down.");
                        }
                        else
                            m_Instruction.text = "POUR: not enough yet. Grab the bottle again.";
                    }
                    if (!m_HoldingBottle && m_Bottle.gameObject.activeSelf)
                    {
                        m_Bottle.localPosition = Vector3.Lerp(m_Bottle.localPosition, k_BottleHome, Time.deltaTime * 10f);
                        m_Bottle.localRotation = Quaternion.Slerp(m_Bottle.localRotation, Quaternion.identity, Time.deltaTime * 10f);
                    }
                    // The stream and the gauge.
                    m_Stream.gameObject.SetActive(flowing);
                    if (flowing)
                    {
                        var mouth = m_Bottle.TransformPoint(new Vector3(0f, 1f, 0f));
                        var into = m_Root.TransformPoint(k_CartonPos + new Vector3(0f, k_CartonH, 0f));
                        m_Stream.position = (mouth + into) * 0.5f;
                        m_Stream.up = (mouth - into).normalized;
                        var scale = m_Stream.localScale;
                        scale.y = Vector3.Distance(mouth, into) * 0.5f / m_Root.lossyScale.y;
                        m_Stream.localScale = scale;
                    }
                    SetFill(m_Milk.Fill);
                    if (m_Milk.Spilled > 0.005f)
                    {
                        m_Puddle.gameObject.SetActive(true);
                        var r = Mathf.Min(0.13f, 0.03f + Mathf.Sqrt(m_Milk.Spilled) * 0.12f);
                        m_Puddle.localScale = new Vector3(r, 0.001f, r * 0.8f);
                    }
                    break;
                }
                case Step.Fold:
                    if (!pressed || hit == null)
                        break;
                    if (hit.IsChildOf(m_LeftFlap) && !m_LeftDone)
                    {
                        m_LeftDone = true;
                        GameAudio.PlayLocal(SoundId.UiClick);
                    }
                    else if (hit.IsChildOf(m_RightFlap) && !m_RightDone)
                    {
                        m_RightDone = true;
                        GameAudio.PlayLocal(SoundId.UiClick);
                    }
                    else if (hit.IsChildOf(m_Gable) && !m_GableDone)
                    {
                        m_GableDone = true;
                        m_Milk.Crooked = !(m_LeftDone && m_RightDone);
                        m_LeftDone = m_RightDone = true; // squashed down with it
                        GameAudio.PlayLocal(SoundId.UiClick);
                        BuildSealStrip();
                        SetStep(Step.Seal, m_Milk.Crooked
                            ? "Oops, top flap first: it's crooked now. SEAL: hold and drag along the top edge."
                            : "SEAL: hold and drag along the top edge to press it shut.");
                    }
                    break;
                case Step.Seal:
                    if (held && hit == m_SealStrip)
                    {
                        var local = m_SealStrip.InverseTransformPoint(HitPoint());
                        var segment = Mathf.Clamp(Mathf.FloorToInt((local.x + 0.5f) * m_SealSegments.Length), 0, m_SealSegments.Length - 1);
                        if (!m_SealSegments[segment])
                        {
                            m_SealSegments[segment] = true;
                            m_SealDots[segment].gameObject.SetActive(true);
                            GameAudio.PlayLocal(SoundId.UiClick);
                        }
                    }
                    var pressedShare = Share(m_SealSegments);
                    if (pressedShare >= 1f || (released && pressedShare >= 0.5f))
                    {
                        m_Milk.SealCoverage = pressedShare;
                        m_StampTool.gameObject.SetActive(true);
                        SetStep(Step.Stamp, "STAMP (optional): click when the BEST BEFORE stamp is straight. Space / Y to skip.");
                    }
                    break;
                case Step.Stamp:
                {
                    var angle = PackingRules.WobbleAngle(Time.time - m_StepStart, s) / m_Practice;
                    m_StampTool.localPosition = k_CartonPos + new Vector3(0f, k_CartonH * 0.45f, -k_CartonW * 0.5f - 0.05f);
                    m_StampTool.localRotation = Quaternion.Euler(0f, 0f, angle);
                    if (pressed)
                    {
                        m_Milk.StampError = PackingRules.WobbleError(angle, s);
                        var mark = Pivot("StampMark", null, k_CartonPos + new Vector3(0f, k_CartonH * 0.45f, -k_CartonW * 0.5f - 0.003f));
                        mark.localRotation = Quaternion.Euler(0f, 0f, angle);
                        Prop(PrimitiveType.Cube, "Ink", mark, Vector3.zero, new Vector3(0.06f, 0.024f, 0.002f), m_Ink, false);
                        Text(mark, "BEST BEFORE\nNEVER", new Vector3(0f, 0f, -0.0015f), 0.0016f, Color.white, false);
                        m_StampTool.gameObject.SetActive(false);
                        GameAudio.PlayLocal(SoundId.UiClick);
                        FinishMilk();
                    }
                    else if (SkipPressed())
                        FinishMilk();
                    break;
                }
            }
            AnimateFlaps();
        }

        void SetFill(float fill)
        {
            var h = Mathf.Max(0.001f, k_CartonH * Mathf.Clamp01(fill));
            m_FillBar.localScale = new Vector3(0.03f, h, 0.002f);
            m_FillBar.localPosition = new Vector3(0f, h * 0.5f, -k_CartonW * 0.5f - 0.002f);
        }

        void AnimateFlaps()
        {
            var crooked = m_Milk.Crooked ? 14f : 0f;
            Turn(m_LeftFlap, m_LeftDone ? Quaternion.Euler(0f, 0f, -88f) : Quaternion.Euler(0f, 0f, 20f));
            Turn(m_RightFlap, m_RightDone ? Quaternion.Euler(0f, 0f, 88f) : Quaternion.Euler(0f, 0f, -20f));
            Turn(m_Gable, m_GableDone ? Quaternion.Euler(-92f, crooked, crooked) : Quaternion.Euler(12f, 0f, 0f));
        }

        static void Turn(Transform t, Quaternion target)
        {
            if (t != null)
                t.localRotation = Quaternion.Slerp(t.localRotation, target, Time.deltaTime * 14f);
        }

        void BuildSealStrip()
        {
            var carton = m_CartonBody.parent;
            m_SealStrip = Prop(PrimitiveType.Cube, "Seal", carton, new Vector3(0f, k_CartonH + 0.008f, -0.005f), new Vector3(k_CartonW * 1.05f, 0.012f, 0.03f), m_Carton, true);
            for (var i = 0; i < m_SealSegments.Length; i++)
            {
                var x = (i + 0.5f) / m_SealSegments.Length - 0.5f;
                var dot = Prop(PrimitiveType.Cube, "Pressed", carton, new Vector3(x * k_CartonW, k_CartonH + 0.0145f, -0.005f),
                    new Vector3(k_CartonW / m_SealSegments.Length * 0.85f, 0.002f, 0.028f), m_Ink, false);
                dot.gameObject.SetActive(false);
                m_SealDots.Add(dot);
            }
        }

        void FinishMilk()
        {
            if (m_Milk.Fill < m_Settings.TargetFill - m_Settings.FillTolerance * m_Practice)
                m_CartonBody.localScale = new Vector3(k_CartonW * 0.93f, k_CartonH * 0.97f, k_CartonW * 1.02f); // crumpled: not full
            var tolerance = m_Settings.FillTolerance;
            m_Settings.FillTolerance = tolerance * m_Practice;
            var score = PackingRules.MilkScore(m_Milk, m_Settings);
            m_Settings.FillTolerance = tolerance;
            Send(score, false);
        }

        // ================================================================ eggs

        static readonly Vector3 k_EggCartonPos = new Vector3(-0.17f, 0f, 0.0f);
        static readonly Vector3 k_TofuBoxPos = new Vector3(0.1f, 0f, 0.0f);
        const float k_Hover = 0.07f;

        void BuildEggs()
        {
            m_EggResult = default;
            m_FilmTurns = 0f;
            m_CupFull = new bool[12];

            // The egg carton (left) with two rows of six.
            Prop(PrimitiveType.Cube, "EggCarton", null, k_EggCartonPos + new Vector3(0f, 0.012f, 0f), new Vector3(0.1f, 0.024f, 0.26f), m_EggCarton, false);
            for (var row = 0; row < 6; row++)
            {
                for (var col = 0; col < 2; col++)
                {
                    var home = k_EggCartonPos + new Vector3((col - 0.5f) * 0.045f, 0.042f, (row - 2.5f) * 0.042f);
                    var egg = Prop(PrimitiveType.Sphere, "Egg", null, home, new Vector3(0.032f, 0.04f, 0.032f), m_Egg, true);
                    m_Eggs.Add(egg);
                    m_EggHome.Add(home);
                }
            }
            m_EggsLeft = 12;

            // The open tofu box (right) with a foam tray of 3 x 4 cups.
            m_TofuBoxRoot = Pivot("TofuBox", null, k_TofuBoxPos);
            Prop(PrimitiveType.Cube, "Base", m_TofuBoxRoot, new Vector3(0f, 0.003f, 0f), new Vector3(0.16f, 0.006f, 0.21f), m_TofuBox, false);
            Prop(PrimitiveType.Cube, "WallL", m_TofuBoxRoot, new Vector3(-0.08f, 0.025f, 0f), new Vector3(0.004f, 0.05f, 0.21f), m_TofuBox, false);
            Prop(PrimitiveType.Cube, "WallR", m_TofuBoxRoot, new Vector3(0.08f, 0.025f, 0f), new Vector3(0.004f, 0.05f, 0.21f), m_TofuBox, false);
            Prop(PrimitiveType.Cube, "WallF", m_TofuBoxRoot, new Vector3(0f, 0.025f, -0.105f), new Vector3(0.16f, 0.05f, 0.004f), m_TofuBox, false);
            Prop(PrimitiveType.Cube, "WallB", m_TofuBoxRoot, new Vector3(0f, 0.025f, 0.105f), new Vector3(0.16f, 0.05f, 0.004f), m_TofuBox, false);
            m_TofuScoop = new float[12];
            m_Torn = new bool[12];
            if (m_StorePackaging)
                Prop(PrimitiveType.Cube, "TofuBlock", m_TofuBoxRoot, new Vector3(0f, 0.021f, 0f), new Vector3(0.15f, 0.03f, 0.2f), m_Tofu, false);
            else
                Prop(PrimitiveType.Cube, "Foam", m_TofuBoxRoot, new Vector3(0f, 0.009f, 0f), new Vector3(0.15f, 0.006f, 0.2f), m_Foam, false);
            for (var row = 0; row < 4; row++)
            {
                for (var col = 0; col < 3; col++)
                {
                    if (m_StorePackaging)
                    {
                        // A hollow in the top of the tofu, growing as it is scooped out.
                        var hollow = new Vector3((col - 1f) * 0.045f, k_TofuTop + 0.0005f, (row - 1.5f) * 0.045f);
                        var h = Prop(PrimitiveType.Cylinder, "Hollow", m_TofuBoxRoot, hollow, new Vector3(0.001f, 0.001f, 0.001f), m_Foam, false);
                        m_Hollows.Add(h);
                        m_Cups.Add(k_TofuBoxPos + new Vector3(hollow.x, k_TofuTop - 0.006f, hollow.z));
                        continue;
                    }
                    var cup = new Vector3((col - 1f) * 0.045f, 0.012f, (row - 1.5f) * 0.045f);
                    Prop(PrimitiveType.Cylinder, "Cup", m_TofuBoxRoot, cup, new Vector3(0.034f, 0.001f, 0.034f), m_Yolk, false)
                        .GetComponent<Renderer>().sharedMaterial = m_EggCarton;
                    m_Cups.Add(k_TofuBoxPos + cup);
                }
            }

            m_ClothHome = new Vector3(-0.03f, 0.004f, -0.17f);
            m_Cloth = Prop(PrimitiveType.Cube, "Cloth", null, m_ClothHome, new Vector3(0.07f, 0.008f, 0.05f), m_ClothMat, true);
            m_SlabHome = k_EggCartonPos + new Vector3(0f, 0.04f, 0f); // appears on the empty egg carton once the eggs are nested
            m_TofuSlab = Prop(PrimitiveType.Cube, "SilkenTofu", null, m_SlabHome, new Vector3(0.14f, 0.03f, 0.19f), m_Tofu, true);
            m_TofuSlab.gameObject.SetActive(false);
            m_FilmWrap = Prop(PrimitiveType.Cube, "ClingFilm", m_TofuBoxRoot, new Vector3(0f, 0f, 0f), new Vector3(0.17f, 0.001f, 0.22f), m_Film, false);
            m_FilmWrap.gameObject.SetActive(false);
            m_LabelTool = Pivot("Label", null, k_TofuBoxPos + new Vector3(0f, 0.12f, 0f));
            Prop(PrimitiveType.Cube, "Card", m_LabelTool, Vector3.zero, new Vector3(0.12f, 0.003f, 0.05f), m_Label, false);
            Text(m_LabelTool, "SILKEN TOFU", new Vector3(0f, 0.002f, 0f), 0.0042f, new Color(0.15f, 0.42f, 0.15f));
            m_LabelTool.gameObject.SetActive(false);

            if (m_StorePackaging)
            {
                m_Spoon = Prop(PrimitiveType.Cube, "Spoon", null, k_TofuBoxPos + new Vector3(0f, 0.08f, -0.15f), new Vector3(0.022f, 0.006f, 0.07f), m_BottleMat, false);
                SetStep(Step.Scrape, "SCOOP: hold and sweep the spoon over the 12 egg spots in the silken tofu until each hole is deep enough. " +
                                     "Not too long, or you're through the bottom!");
                return;
            }
            SetStep(Step.Nest, "NEST: drag each egg into a cup of the foam tray. Slowly! Wipe up any yolk with the cloth.");
        }

        const float k_TofuTop = 0.036f;

        void UpdateScrape(bool held)
        {
            var s = m_Settings;
            var point = BenchPoint(k_TofuTop);
            if (m_Spoon != null)
                m_Spoon.localPosition = Vector3.Lerp(m_Spoon.localPosition, point + new Vector3(0f, held ? 0.004f : 0.03f, -0.03f), Time.deltaTime * 25f);
            if (held)
            {
                var cup = -1;
                var best = 0.026f;
                for (var i = 0; i < m_Cups.Count; i++)
                {
                    var d = new Vector2(m_Cups[i].x - point.x, m_Cups[i].z - point.z).magnitude;
                    if (d <= best)
                    {
                        best = d;
                        cup = i;
                    }
                }
                if (cup >= 0)
                {
                    m_TofuScoop[cup] += Time.deltaTime / Mathf.Max(0.05f, s.ScrapeSecondsPerCup);
                    if (Time.time >= m_NextScoopTick)
                    {
                        m_NextScoopTick = Time.time + 0.22f;
                        GameAudio.PlayLocal(SoundId.UiClick);
                    }
                    if (!m_Torn[cup] && m_TofuScoop[cup] >= s.ScrapeTearAt * m_Practice)
                    {
                        m_Torn[cup] = true;
                        m_EggResult.TornCups++;
                        Flash("Through the bottom! That one will show.");
                        GameAudio.PlayLocal(SoundId.DealFailed);
                    }
                }
            }
            var done = 0;
            for (var i = 0; i < m_Hollows.Count; i++)
            {
                var depth = Mathf.Clamp01(m_TofuScoop[i]);
                if (depth >= 1f)
                    done++;
                // The hollow widens as it is scooped; done ones go darker, torn ones show the box through the tofu.
                m_Hollows[i].localScale = new Vector3(0.036f * Mathf.Sqrt(depth), 0.001f, 0.036f * Mathf.Sqrt(depth));
                var mat = m_Torn[i] ? m_TofuBox : depth >= 1f ? m_EggCarton : m_Foam;
                var r = m_Hollows[i].GetComponent<Renderer>();
                if (r.sharedMaterial != mat)
                    r.sharedMaterial = mat;
            }
            m_Instruction.text = $"SCOOP: hold and sweep the spoon over the egg spots in the tofu. {done}/12 deep enough" +
                                 (m_EggResult.TornCups > 0 ? $" · {m_EggResult.TornCups} through the bottom" : string.Empty);
            if (done < m_Hollows.Count || held)
                return;
            if (m_Spoon != null)
                m_Spoon.gameObject.SetActive(false);
            SetStep(Step.Nest, "NEST: drag each egg into a hollow in the tofu. Slowly! Wipe up any yolk with the cloth.");
        }

        void UpdateEggs(bool pressed, bool held, bool released, Transform hit)
        {
            var s = m_Settings;
            // The cloth works at any time until the film goes on.
            if (m_Step == Step.Nest || m_Step == Step.Tofu)
                UpdateCloth(pressed, held, released, hit);

            switch (m_Step)
            {
                case Step.Scrape:
                    UpdateScrape(held);
                    break;
                case Step.Nest:
                {
                    if (pressed && m_Carried == null && hit != null && m_Eggs.Contains(hit) && !IsPlaced(hit))
                        Grab(hit);
                    if (m_Carried == null || !m_Eggs.Contains(m_Carried))
                        break;
                    var point = BenchPoint(k_Hover);
                    m_Carried.localPosition = Vector3.Lerp(m_Carried.localPosition, point, Time.deltaTime * 25f);
                    if (held && m_Speed > s.CarryBreakSpeed * m_Practice)
                    {
                        CrackEgg(m_Carried, new Vector3(point.x, 0.006f, point.z), "Too fast! It broke in your hand.");
                        break;
                    }
                    if (!released)
                        break;
                    var egg = m_Carried;
                    m_Carried = null;
                    // Where the hand points on the tray itself (not at carrying height, which is off by the parallax).
                    var cup = NearestFreeCup(BenchPoint(m_StorePackaging ? k_TofuTop : 0.012f), 0.035f);
                    if (cup < 0)
                    {
                        egg.localPosition = m_EggHome[m_Eggs.IndexOf(egg)]; // put back in the carton
                        break;
                    }
                    if (m_Speed > s.CrackSpeed * m_Practice)
                    {
                        CrackEgg(egg, m_Cups[cup] + new Vector3(0f, 0.014f, 0f), "Crack! Gently does it.");
                        break;
                    }
                    m_CupFull[cup] = true;
                    egg.localPosition = m_Cups[cup] + new Vector3(0f, 0.024f, 0f);
                    egg.name = "PlacedEgg";
                    m_EggsLeft--;
                    if (m_EggsLeft <= 0)
                        AfterNest();
                    break;
                }
                case Step.Tofu:
                    if (pressed && hit == m_TofuSlab)
                        Grab(m_TofuSlab);
                    if (m_Carried != m_TofuSlab)
                        break;
                    m_TofuSlab.localPosition = Vector3.Lerp(m_TofuSlab.localPosition, BenchPoint(0.06f), Time.deltaTime * 20f);
                    if (!released)
                        break;
                    m_Carried = null;
                    var flat = m_TofuSlab.localPosition - k_TofuBoxPos;
                    flat.y = 0f;
                    if (flat.magnitude < 0.06f)
                    {
                        m_TofuSlab.localPosition = k_TofuBoxPos + new Vector3(0f, m_StorePackaging ? 0.07f : 0.042f, 0f);
                        m_Pickable.Remove(m_TofuSlab.GetComponent<Collider>());
                        GameAudio.PlayLocal(SoundId.UiClick);
                        m_EggResult.UnwipedDrips = m_Drips.Count;
                        foreach (var d in m_Drips)
                            if (d.drip != null)
                                d.drip.gameObject.SetActive(false); // under the film now, sticky forever
                        m_Cloth.gameObject.SetActive(false);
                        m_FilmWrap.gameObject.SetActive(true);
                        SetStep(Step.Film, $"CLING FILM: hold and circle the box with the hand ({m_Settings.FilmTurns:0.#} turns).");
                    }
                    else
                        m_TofuSlab.localPosition = m_SlabHome;
                    break;
                case Step.Film:
                {
                    var centre = (Vector2)m_Camera.WorldToScreenPoint(m_Root.TransformPoint(k_TofuBoxPos + new Vector3(0f, 0.03f, 0f)));
                    var offset = m_Cursor - centre;
                    if (held && offset.magnitude > Screen.height * 0.04f)
                    {
                        var angle = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;
                        if (m_Circling)
                            m_FilmTurns += Mathf.Abs(Mathf.DeltaAngle(m_LastAngle, angle)) / 360f;
                        m_LastAngle = angle;
                        m_Circling = true;
                        if (Time.time >= m_NextTape)
                        {
                            m_NextTape = Time.time + 0.45f;
                            GameAudio.PlayLocal(SoundId.PackTape);
                        }
                    }
                    else
                        m_Circling = false;
                    var progress = Mathf.Clamp01(m_FilmTurns / m_Settings.FilmTurns);
                    var h = Mathf.Max(0.001f, 0.062f * progress);
                    m_FilmWrap.localScale = new Vector3(0.17f, h, 0.22f);
                    m_FilmWrap.localPosition = new Vector3(0f, h * 0.5f, 0f);
                    m_Instruction.text = $"CLING FILM: hold and circle the box with the hand. {Mathf.RoundToInt(progress * 100f)}%";
                    if (progress >= 1f)
                    {
                        m_Circling = false;
                        m_LabelTool.gameObject.SetActive(true);
                        SetStep(Step.Label, "LABEL: click to press the SILKEN TOFU label on when it's straight.");
                    }
                    break;
                }
                case Step.Label:
                {
                    var angle = PackingRules.WobbleAngle(Time.time - m_StepStart, s) / m_Practice;
                    m_LabelTool.localPosition = k_TofuBoxPos + new Vector3(0f, 0.1f, 0f);
                    m_LabelTool.localRotation = Quaternion.Euler(0f, angle, 0f);
                    if (pressed)
                    {
                        m_EggResult.LabelError = PackingRules.WobbleError(angle, s);
                        m_LabelTool.localPosition = k_TofuBoxPos + new Vector3(0f, 0.064f, 0f);
                        GameAudio.PlayLocal(SoundId.UiClick);
                        Send(PackingRules.EggScore(m_EggResult, s), false);
                    }
                    break;
                }
            }
        }

        void UpdateCloth(bool pressed, bool held, bool released, Transform hit)
        {
            if (pressed && m_Carried == null && hit == m_Cloth)
                Grab(m_Cloth);
            if (m_Carried != m_Cloth)
                return;
            m_Cloth.localPosition = Vector3.Lerp(m_Cloth.localPosition, BenchPoint(0.012f), Time.deltaTime * 25f);
            for (var i = m_Drips.Count - 1; i >= 0; i--)
            {
                var (drip, wiped) = m_Drips[i];
                var d = drip.localPosition - m_Cloth.localPosition;
                d.y = 0f;
                if (d.magnitude > 0.05f)
                    continue;
                wiped += Mathf.Min(m_Speed, 2f) * Time.deltaTime * 1.5f;
                drip.localScale = Vector3.Scale(drip.localScale, new Vector3(0.995f, 1f, 0.995f));
                if (wiped >= 1f)
                {
                    Destroy(drip.gameObject);
                    m_Drips.RemoveAt(i);
                    continue;
                }
                m_Drips[i] = (drip, wiped);
            }
            if (released)
            {
                m_Carried = null;
                m_Cloth.localPosition = m_ClothHome;
            }
        }

        void CrackEgg(Transform egg, Vector3 at, string message)
        {
            m_Carried = null;
            m_Eggs.Remove(egg);
            m_Pickable.Remove(egg.GetComponent<Collider>());
            Destroy(egg.gameObject);
            m_EggsLeft--;
            m_EggResult.Cracked++;
            var drip = Prop(PrimitiveType.Cylinder, "Yolk", null, at, new Vector3(0.035f, 0.001f, 0.03f), m_Yolk, false);
            m_Drips.Add((drip, 0f));
            GameAudio.PlayLocal(SoundId.DealFailed);
            Flash(message);
            if (PackingRules.IsRuined(m_EggResult.Cracked, m_Settings))
            {
                Send(1, true);
                return;
            }
            if (m_EggsLeft <= 0)
                AfterNest();
        }

        void AfterNest()
        {
            m_TofuSlab.gameObject.SetActive(true);
            if (m_StorePackaging)
                m_TofuSlab.localScale = new Vector3(0.14f, 0.012f, 0.19f); // the scooped-out tofu, pressed flat
            var what = m_StorePackaging ? "the scooped-out tofu" : "the silken tofu";
            SetStep(Step.Tofu, m_Drips.Count > 0
                ? $"TOFU: wipe the yolk with the cloth, then press {what} back over the eggs."
                : $"TOFU: press {what} back over the eggs, so a glance shows only tofu.");
        }


        /// <summary>Picks something up: only the hand's speed from now on counts (not the swoop to grab it).</summary>
        void Grab(Transform t)
        {
            m_Carried = t;
            m_Trail.Clear();
            m_Trail.Enqueue((Time.unscaledTime, m_Cursor));
            m_Speed = 0f;
        }
        bool IsPlaced(Transform egg) => egg.name == "PlacedEgg";

        int NearestFreeCup(Vector3 position, float radius)
        {
            var best = -1;
            var bestDistance = radius;
            for (var i = 0; i < m_Cups.Count; i++)
            {
                if (m_CupFull[i])
                    continue;
                var d = new Vector2(m_Cups[i].x - position.x, m_Cups[i].z - position.z).magnitude;
                if (d <= bestDistance)
                {
                    bestDistance = d;
                    best = i;
                }
            }
            return best;
        }

        // ================================================================ sending and results

        void Send(int score, bool ruined, float spilledGrams = 0f)
        {
            m_Phase = Phase.Sending;
            m_Carried = null;
            DisguiseDirector.Instance?.RequestPackUnit(m_Slot, m_CoverIndex, score, ruined, spilledGrams);
        }

        void ShowResult(int score, bool ruined)
        {
            m_Phase = Phase.Result;
            m_PhaseUntil = Time.unscaledTime + k_ResultSeconds;
            m_ResultBox.style.display = DisplayStyle.Flex;
            if (ruined)
            {
                m_ResultGrade.text = "RUINED";
                m_ResultLine.text = "Six cracked eggs. That dozen is an omelette now. The box is still good.";
                GameAudio.PlayLocal(SoundId.SearchCaught);
                return;
            }
            var grade = PackingRules.GradeFor(score, m_Settings);
            m_ResultGrade.text = $"{grade.Name.ToUpperInvariant()}  {score}/100";
            m_ResultLine.text = m_Cover.Style == PackStyle.Carton && !string.IsNullOrEmpty(grade.CartonLine) ? grade.CartonLine : grade.Line;
            var bonus = DisguiseDirector.Instance != null ? DisguiseDirector.Instance.StorePackBonus : 0;
            if (m_StorePackaging && bonus > 0)
                m_ResultLine.text += $"\nStore-bought packaging: +{bonus}.";
            GameAudio.PlayLocal(score >= 85 ? SoundId.SearchClean : SoundId.PackTape);
        }

        // ================================================================ per frame

        void Update()
        {
            if (m_Phase == Phase.Idle)
                return;
            if (m_Phase == Phase.Asking)
            {
                if (Time.unscaledTime > m_PhaseUntil)
                    m_Phase = Phase.Idle;
                return;
            }
            if (CancelPressed())
            {
                Leave(true);
                Toast(m_UnitsDone > 0 ? $"Stopped packing after {m_UnitsDone} {(m_UnitsDone == 1 ? "unit" : "units")}." : "Stopped packing.");
                return;
            }
            UpdateCursor();
            if (m_Phase == Phase.Result)
            {
                if (Time.unscaledTime >= m_PhaseUntil)
                    StartNextUnit();
                return;
            }
            if (m_Phase != Phase.Packing || m_Root == null)
                return;

            var pressed = PrimaryPressed();
            var held = PrimaryHeld();
            var released = PrimaryReleased();
            var hit = pressed || held ? PickUnderCursor() : null;
            if (m_Cover.Style == PackStyle.Carton)
                UpdateMilk(pressed, held, released, hit);
            else if (m_Cover.Style == PackStyle.Powder)
                UpdatePowder(pressed, held, released, hit);
            else
                UpdateEggs(pressed, held, released, hit);
        }

        void UpdateCursor()
        {
            var mouse = Mouse.current;
            var pad = Gamepad.current;
            // The mouse takes over whenever it moves (the stick moves a cursor of its own).
            var mousePosition = mouse != null ? mouse.position.ReadValue() : m_LastMouse;
            if (mouse != null && (mousePosition - m_LastMouse).sqrMagnitude > 0.25f)
            {
                m_Cursor = mousePosition;
                m_UsingPad = false;
            }
            m_LastMouse = mousePosition;
            if (pad != null)
            {
                var stick = pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > 0.02f)
                {
                    m_UsingPad = true;
                    m_Cursor += stick * (k_HandSpeed * Screen.height * Time.unscaledDeltaTime);
                }
            }
            m_Cursor.x = Mathf.Clamp(m_Cursor.x, 0f, Screen.width);
            m_Cursor.y = Mathf.Clamp(m_Cursor.y, 0f, Screen.height);

            // A jump (the pointer warped, or the mouse took over from the stick) is not a fast hand.
            if (m_Trail.Count > 0 && (m_Cursor - m_LastCursor).magnitude > Screen.height * 0.2f)
                m_Trail.Clear();
            m_LastCursor = m_Cursor;
            m_Trail.Enqueue((Time.unscaledTime, m_Cursor));
            while (m_Trail.Count > 1 && Time.unscaledTime - m_Trail.Peek().time > 0.1f)
                m_Trail.Dequeue();
            var first = m_Trail.Peek();
            var dt = Time.unscaledTime - first.time;
            m_Speed = dt > 0.001f ? (m_Cursor - first.pos).magnitude / Mathf.Max(1f, Screen.height) / dt : 0f;

            // The gamepad hand (a ring); with a mouse the normal cursor shows.
            m_Hand.style.display = m_UsingPad ? DisplayStyle.Flex : DisplayStyle.None;
            if (m_UsingPad && m_Panel.panel != null)
            {
                var p = RuntimePanelUtils.ScreenToPanel(m_Panel.panel, new Vector2(m_Cursor.x, Screen.height - m_Cursor.y));
                m_Hand.style.left = p.x - 14f;
                m_Hand.style.top = p.y - 14f;
            }
            UpdateStatus();
        }

        Transform PickUnderCursor()
        {
            if (m_Camera == null)
                return null;
            var ray = m_Camera.ScreenPointToRay(m_Cursor);
            var hits = Physics.RaycastAll(ray, 3f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits)
            {
                if (m_Pickable.TryGetValue(h.collider, out var t) && t != null && t != m_Carried)
                {
                    m_LastHit = h.point;
                    return t;
                }
            }
            return null;
        }

        Vector3 m_LastHit;
        Vector3 HitPoint() => m_LastHit;

        /// <summary>Where the hand points on a plane this high above the bench, in prop space.</summary>
        Vector3 BenchPoint(float height)
        {
            var ray = m_Camera.ScreenPointToRay(m_Cursor);
            var plane = new Plane(m_Root.up, m_Root.TransformPoint(new Vector3(0f, height, 0f)));
            if (!plane.Raycast(ray, out var distance))
                return new Vector3(0f, height, 0f);
            var local = m_Root.InverseTransformPoint(ray.GetPoint(distance));
            local.x = Mathf.Clamp(local.x, -0.3f, 0.3f);
            local.z = Mathf.Clamp(local.z, -0.22f, 0.22f);
            local.y = height;
            return local;
        }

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

        static bool SkipPressed() =>
            (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame);

        static float Share(bool[] flags)
        {
            var on = 0;
            foreach (var f in flags)
                if (f)
                    on++;
            return flags.Length == 0 ? 1f : on / (float)flags.Length;
        }

        // ================================================================ UI

        void BuildUi(VisualElement root)
        {
            m_Panel = new VisualElement { name = "packing", pickingMode = PickingMode.Ignore };
            m_Panel.style.position = Position.Absolute;
            m_Panel.style.left = m_Panel.style.right = m_Panel.style.top = m_Panel.style.bottom = 0;

            var banner = new VisualElement { pickingMode = PickingMode.Ignore };
            banner.style.position = Position.Absolute;
            banner.style.left = Length.Percent(20);
            banner.style.right = Length.Percent(20);
            banner.style.top = 12;
            banner.style.backgroundColor = new Color(0.12f, 0.1f, 0.16f, 0.86f);
            banner.style.paddingLeft = banner.style.paddingRight = 14;
            banner.style.paddingTop = banner.style.paddingBottom = 8;
            Round(banner, 6);
            m_Title = NewLabel(banner, 15, new Color(0.85f, 0.75f, 1f), true);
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
            m_Footer.text = "Mouse or left stick: hand   ·   click / A: grab   ·   RT: tilt   ·   Esc / B: stop packing";

            m_ResultBox = new VisualElement { pickingMode = PickingMode.Ignore };
            m_ResultBox.style.position = Position.Absolute;
            m_ResultBox.style.left = Length.Percent(25);
            m_ResultBox.style.right = Length.Percent(25);
            m_ResultBox.style.top = Length.Percent(38);
            m_ResultBox.style.backgroundColor = new Color(0.08f, 0.08f, 0.1f, 0.9f);
            m_ResultBox.style.paddingTop = m_ResultBox.style.paddingBottom = 14;
            m_ResultBox.style.alignItems = Align.Center;
            Round(m_ResultBox, 8);
            m_ResultGrade = NewLabel(m_ResultBox, 34, new Color(1f, 0.85f, 0.3f), true);
            m_ResultLine = NewLabel(m_ResultBox, 18, Color.white, false);
            m_ResultLine.style.whiteSpace = WhiteSpace.Normal;
            m_ResultLine.style.unityTextAlign = TextAnchor.MiddleCenter;
            m_ResultBox.style.display = DisplayStyle.None;
            m_Panel.Add(m_ResultBox);

            m_Hand = new VisualElement { pickingMode = PickingMode.Ignore };
            m_Hand.style.position = Position.Absolute;
            m_Hand.style.width = m_Hand.style.height = 28;
            m_Hand.style.borderTopWidth = m_Hand.style.borderBottomWidth = m_Hand.style.borderLeftWidth = m_Hand.style.borderRightWidth = 3;
            var ring = new Color(1f, 0.9f, 0.4f);
            m_Hand.style.borderTopColor = m_Hand.style.borderBottomColor = m_Hand.style.borderLeftColor = m_Hand.style.borderRightColor = ring;
            Round(m_Hand, 14);
            m_Hand.style.display = DisplayStyle.None;
            m_Panel.Add(m_Hand);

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

        static void Round(VisualElement e, float radius)
        {
            e.style.borderTopLeftRadius = e.style.borderTopRightRadius = radius;
            e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = radius;
        }

        float m_FlashUntil;
        string m_FlashText;

        void Flash(string text)
        {
            m_FlashText = text;
            m_FlashUntil = Time.unscaledTime + 2f;
        }

        void UpdateStatus()
        {
            if (m_Status == null || m_Cover == null)
                return;
            var practiced = PlayerPrefs.GetInt(k_PracticeKey + m_Cover.Id, 0);
            var practice = m_Settings != null && practiced >= m_Settings.PracticeUnits
                ? "practised: a little easier"
                : $"practice {practiced}/{(m_Settings != null ? m_Settings.PracticeUnits : 10)}";
            var extra = m_Cover.Style == PackStyle.Carton
                ? $"fill {Mathf.RoundToInt(m_Milk.Fill * 100f)}%{(m_Milk.Spilled > 0.005f ? $" · spilled {Mathf.RoundToInt(m_Milk.Spilled * 100f)}%" : string.Empty)}"
                : m_Cover.Style == PackStyle.Powder
                ? $"on the scale {Mathf.RoundToInt(m_ScaleGrams)} g{(m_PowderPack.Spilled > 0.5f ? $" · spilled {Mathf.RoundToInt(m_PowderPack.Spilled)} g" : string.Empty)}"
                : $"eggs left {m_EggsLeft} · cracked {m_EggResult.Cracked}{(m_Drips.Count > 0 ? $" · yolk drips {m_Drips.Count}" : string.Empty)}";
            var flash = Time.unscaledTime < m_FlashUntil ? $"   ·   {m_FlashText}" : string.Empty;
            m_Status.text = $"Packed this visit: {m_UnitsDone}   ·   {extra}   ·   {practice}{flash}";
        }

        static void Toast(string text)
        {
            var law = FindAnyObjectByType<LawHudController>();
            if (law != null)
                law.Push(text, false);
        }
    }
}
