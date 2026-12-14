using ProteinUnderground.Audio;
using ProteinUnderground.Economy;
using ProteinUnderground.Player;
using ProteinUnderground.Powder;
using ProteinUnderground.Sales;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// Making things by hand at the blender (powder 0.1.23; shakes and bars 0.1.24), local to the player there. First pick a recipe
    /// (left / right), then up to three steps: fill the jug to the line, hold the motor in the green zone until the mix is smooth
    /// (it's loud: let go when an officer is near), and, for powder and bars, take the tray from under the lamp when it's golden.
    /// The host takes the ingredients and the licence fee when the jug is full and hands out the batch at the end
    /// (<see cref="BlendDirector"/>). Esc / B leaves; whatever is already in the jug is wasted.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class BlendSession : MonoBehaviour
    {
        enum Phase { Idle, Asking, Choosing, Adding, Filling, SendingMilk, Blending, Drying, SendingResult, Result }

        static BlendSession s_Instance;

        public static bool IsOpen => s_Instance != null && s_Instance.m_Phase != Phase.Idle;
        /// <summary>How fast the local player has the motor spinning (0-1).</summary>
        public static float Speed => s_Instance != null ? s_Instance.m_Speed : 0f;
        public static bool Begin(BlenderStation station) => s_Instance != null && s_Instance.Ask(station);

        /// <summary>For automated playtests only: 1 plays the job well, 2 badly, 0 leaves it to the player.</summary>
        public static int DebugAuto;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Instance = null;
            DebugAuto = 0;
        }

        [Header("Materials (set by the setup)")]
        [SerializeField] Material m_MilkMaterial;
        [SerializeField] Material m_BottleMaterial;
        [SerializeField] Material m_PowderMaterial;

        Phase m_Phase;
        BlenderStation m_Station;
        Camera m_Camera, m_PlayerCamera;
        Transform m_Root, m_Milk, m_Bottle, m_Stream, m_Pile;
        MaterialPropertyBlock m_Block;
        static readonly int s_BaseColor = Shader.PropertyToID("_BaseColor");
        BlendSettings m_Settings;
        BlendRecipe m_Recipe;
        int m_RecipeIndex;
        int m_Option;
        readonly System.Collections.Generic.List<int> m_Options = new System.Collections.Generic.List<int>();
        BlendResult m_Result;
        float m_Held, m_Speed, m_Smooth, m_DryTime, m_PhaseAt, m_NextGlug;
        bool m_MotorSent, m_MilkIn;
        int m_BatchesDone;

        VisualElement m_Panel, m_Gauge, m_Zone, m_Value, m_ProgressBack, m_ProgressFill;
        Label m_Title, m_Instruction, m_Status, m_GaugeLabel, m_Footer;

        static readonly Color k_Pink = new Color(1f, 0.3f, 0.75f);
        Color MixColor => Tinted(m_Recipe.MixColor);
        Color DoneColor => Tinted(m_Recipe.DoneColor);
        Color Tinted(Color plain) => Extra > 0 ? Color.Lerp(plain, AdditiveRules.Get(Extra, m_Settings)?.Product.UiColor ?? plain, 0.3f) : Color.Lerp(plain, k_Pink, Dose * 0.35f);

        static readonly Color k_Good = new Color(0.45f, 0.85f, 0.4f);
        static readonly Color k_Bad = new Color(1f, 0.42f, 0.32f);
        static readonly Color k_Calm = new Color(0.8f, 0.8f, 0.75f);

        // ================================================================ life cycle

        void OnEnable()
        {
            s_Instance = this;
            m_Block = new MaterialPropertyBlock();
            BuildUi(GetComponent<UIDocument>().rootVisualElement);
            BlendDirector.Answered += OnAnswer;
        }

        void OnDisable()
        {
            BlendDirector.Answered -= OnAnswer;
            Close();
            if (s_Instance == this)
                s_Instance = null;
        }

        bool Ask(BlenderStation station)
        {
            var director = BlendDirector.Instance;
            if (m_Phase != Phase.Idle || station == null || director == null || director.Settings == null || PanelState.IsOpen)
                return false;
            m_Station = station;
            m_Settings = director.Settings;
            m_BatchesDone = 0;
            SetPhase(Phase.Asking);
            director.RequestStart();
            return true;
        }

        bool Open()
        {
            if (m_Station == null || !PanelState.TryOpen(this))
                return false;
            m_Root = new GameObject("BlendProps").transform;
            m_Root.SetParent(m_Station.transform, false);
            var camGo = new GameObject("BlendCamera");
            camGo.transform.SetParent(m_Root, false);
            m_Camera = camGo.AddComponent<Camera>();
            m_Camera.fieldOfView = 50f;
            m_Camera.nearClipPlane = 0.03f;
            m_Camera.depth = 5f;
            camGo.transform.localPosition = new Vector3(0.12f, 1.5f, 1.15f);
            camGo.transform.LookAt(m_Station.transform.TransformPoint(new Vector3(0.12f, 1.1f, 0f)));
            m_PlayerCamera = FirstPersonController.Local != null ? FirstPersonController.Local.GetComponentInChildren<Camera>() : null;
            if (m_PlayerCamera != null)
                m_PlayerCamera.enabled = false;

            m_Milk = Prop(PrimitiveType.Cylinder, "MilkLevel", BlenderLayout.JugBase, Vector3.one * 0.001f, m_MilkMaterial);
            m_Bottle = Prop(PrimitiveType.Cylinder, "Bottle", BlenderLayout.JugBase + new Vector3(-0.3f, 0.35f, 0f), new Vector3(0.09f, 0.12f, 0.09f), m_BottleMaterial);
            m_Stream = Prop(PrimitiveType.Cylinder, "Stream", BlenderLayout.JugBase, new Vector3(0.02f, 0.1f, 0.02f), m_MilkMaterial);
            m_Pile = Prop(PrimitiveType.Sphere, "Pile", BlenderLayout.Tray + new Vector3(0f, 0.015f, 0f), new Vector3(0.26f, 0.05f, 0.2f), m_PowderMaterial);
            m_Panel.style.display = DisplayStyle.Flex;
            Choose();
            return true;
        }

        void Close()
        {
            if (m_Root != null)
                Destroy(m_Root.gameObject);
            m_Root = null;
            m_Camera = null;
            if (m_PlayerCamera != null)
                m_PlayerCamera.enabled = true;
            m_PlayerCamera = null;
            m_Speed = 0f;
            m_MotorSent = false;
            m_MilkIn = false;
            if (m_Panel != null)
                m_Panel.style.display = DisplayStyle.None;
            m_Phase = Phase.Idle;
            PanelState.Close(this);
        }

        void Leave(string message)
        {
            BlendDirector.Instance?.RequestEnd();
            Close();
            if (!string.IsNullOrEmpty(message))
                Toast(message);
        }

        void SetPhase(Phase phase)
        {
            m_Phase = phase;
            m_PhaseAt = Time.unscaledTime;
        }

        /// <summary>Whether the local backpack holds everything for a batch of this recipe.</summary>
        static bool CanMake(BlendRecipe recipe)
        {
            var state = GameState.Instance;
            var backpack = InventoryContainer.LocalBackpack;
            return recipe != null && state != null && backpack != null && BlendRules.HasInputs(backpack.Snapshot(), recipe, state.Catalog, state.Now);
        }

        static string RecipeTitle(BlendRecipe recipe, BlendDirector director) =>
            director != null && recipe != null && recipe.Product == director.Powder ? director.Brand : recipe?.Name ?? "Powder";

        /// <summary>Pick what to make (the last recipe is picked already, when there's enough for it). With only one recipe there is
        /// nothing to pick.</summary>
        void Choose()
        {
            var director = BlendDirector.Instance;
            var recipes = director != null ? director.Recipes : new BlendRecipe[0];
            var pick = -1;
            for (var i = 0; i < recipes.Length && pick < 0; i++)
                if (CanMake(recipes[(m_RecipeIndex + i) % recipes.Length]))
                    pick = (m_RecipeIndex + i) % recipes.Length;
            if (pick < 0)
            {
                Leave(m_BatchesDone > 0 ? "Nothing left to blend. Pack the batch before you carry it anywhere." : "You don't have the goods for a batch.");
                return;
            }
            m_RecipeIndex = pick;
            m_Recipe = recipes[pick];
            if (recipes.Length == 1)
            {
                ChooseAdditive();
                return;
            }
            m_Pile.gameObject.SetActive(false);
            m_Bottle.gameObject.SetActive(false);
            m_Milk.gameObject.SetActive(false);
            m_Gauge.style.display = DisplayStyle.None;
            SetProgress(-1f);
            SetPhase(Phase.Choosing);
            ShowChoice();
        }

        void ShowChoice()
        {
            var director = BlendDirector.Instance;
            var recipes = director.Recipes;
            m_Title.text = "THE BLENDER  ·  WHAT ARE WE MAKING?";
            var lines = new System.Text.StringBuilder();
            for (var i = 0; i < recipes.Length; i++)
            {
                var r = recipes[i];
                var here = i == m_RecipeIndex;
                var can = CanMake(r);
                lines.Append(here ? "<b>> " : "   ")
                     .Append(can ? string.Empty : "<color=#9A9A9A>")
                     .Append(RecipeTitle(r, director).ToUpperInvariant())
                     .Append(": ").Append(BlendRules.Describe(r))
                     .Append($" = {r.Product.FormatQuantity(Mathf.Max(1, r.Yield))}")
                     .Append(can ? string.Empty : " (not enough)</color>")
                     .Append(here ? "</b>" : string.Empty);
                if (i < recipes.Length - 1)
                    lines.Append('\n');
            }
            m_Instruction.text = lines.ToString();
            var extra = m_Recipe.MadeInCover != null ? $"Comes out wrapped as {m_Recipe.MadeInCover.PluralName}: nothing to pack. " : string.Empty;
            var keeps = m_Recipe.Product.NeverSpoils ? "keeps forever" : m_Recipe.Product.ShelfLifeDays < 1.5f ? "spoils in a day, sell it fast" : $"keeps {m_Recipe.Product.ShelfLifeDays:0} days";
            m_Status.text = $"{extra}${m_Recipe.Product.BaseSellPrice} each, {keeps}.  ·  Left / right: pick  ·  Click: start";
        }

        void UpdateChoose()
        {
            var recipes = BlendDirector.Instance.Recipes;
            var step = StepPressed();
            if (step != 0 && recipes.Length > 1)
            {
                m_RecipeIndex = (m_RecipeIndex + step + recipes.Length) % recipes.Length;
                m_Recipe = recipes[m_RecipeIndex];
                GameAudio.PlayLocal(SoundId.UiClick);
                ShowChoice();
            }
            if (Time.unscaledTime - m_PhaseAt > 0.25f && (DebugAuto > 0 || PrimaryPressed()))
            {
                if (CanMake(m_Recipe))
                    ChooseAdditive();
                else
                {
                    m_Status.text = $"Not enough for {m_Recipe.Name.ToLowerInvariant()}: {BlendRules.Describe(m_Recipe)}.";
                    m_Status.style.color = k_Bad;
                    GameAudio.PlayLocal(SoundId.DealFailed);
                }
            }
        }

        // The additive step: 0 nothing, 1 and 2 a dose of Pump Dust, 3 and up the other additives.
        const int k_FirstExtra = DustRules.Scoop + 1;

        int Dose => m_Option <= DustRules.Scoop ? m_Option : 0;
        int Extra => m_Option >= k_FirstExtra ? m_Option - DustRules.Scoop : 0;

        /// <summary>Whether the local backpack holds what this choice takes.</summary>
        bool CanAdd(int option)
        {
            var state = GameState.Instance;
            var backpack = InventoryContainer.LocalBackpack;
            if (option == 0)
                return true;
            if (state == null || backpack == null)
                return false;
            return option < k_FirstExtra
                ? BlendRules.TryTakeDust(backpack.Snapshot(), option, state.Catalog, state.Now, m_Settings)
                : AdditiveRules.TryTake(backpack.Snapshot(), option - DustRules.Scoop, state.Catalog, state.Now, m_Settings);
        }

        /// <summary>One additive per batch (0.1.27 Pump Dust, 0.1.28 the rest). Without any in the backpack there's nothing to choose.</summary>
        void ChooseAdditive()
        {
            m_Options.Clear();
            m_Options.Add(0);
            if (CanAdd(DustRules.Pinch))
            {
                m_Options.Add(DustRules.Pinch);
                m_Options.Add(DustRules.Scoop);
            }
            for (var i = 0; i < m_Settings.Additives.Length; i++)
                if (CanAdd(k_FirstExtra + i))
                    m_Options.Add(k_FirstExtra + i);
            if (!m_Options.Contains(m_Option) || !CanAdd(m_Option))
                m_Option = 0;
            if (m_Options.Count == 1)
            {
                StartBatch();
                return;
            }
            m_Pile.gameObject.SetActive(false);
            m_Bottle.gameObject.SetActive(false);
            m_Milk.gameObject.SetActive(false);
            m_Gauge.style.display = DisplayStyle.None;
            SetProgress(-1f);
            SetPhase(Phase.Adding);
            ShowAdditives();
        }

        void ShowAdditives()
        {
            m_Title.text = "THE BLENDER  ·  ANYTHING EXTRA?";
            var lines = new System.Text.StringBuilder();
            foreach (var option in m_Options)
            {
                var here = option == m_Option;
                var can = CanAdd(option);
                var what = option == 0 ? "NOTHING" : option == DustRules.Pinch ? "PUMP DUST: A PINCH" : option == DustRules.Scoop ? "PUMP DUST: A SCOOP"
                    : AdditiveRules.Name(option - DustRules.Scoop, m_Settings).ToUpperInvariant();
                if (lines.Length > 0)
                    lines.Append('\n');
                lines.Append(here ? "<b>> " : "   ")
                     .Append(can ? string.Empty : "<color=#9A9A9A>")
                     .Append(what)
                     .Append(can ? string.Empty : " (not enough)</color>")
                     .Append(here ? "</b>" : string.Empty);
            }
            m_Instruction.text = lines.ToString();
            var about = m_Option == 0 ? "Just the goods." : Dose > 0 ? "Hooked customers order more and pay more, until you let them down."
                : AdditiveRules.Get(Extra, m_Settings)?.Line;
            m_Status.text = $"{about}\nLeft / right: pick  ·  Click: start";
        }

        void UpdateAdditive()
        {
            var step = StepPressed();
            if (step != 0)
            {
                m_Option = m_Options[(m_Options.IndexOf(m_Option) + step + m_Options.Count) % m_Options.Count];
                GameAudio.PlayLocal(SoundId.UiClick);
                ShowAdditives();
            }
            if (Time.unscaledTime - m_PhaseAt > 0.25f && (DebugAuto > 0 || PrimaryPressed()))
            {
                if (CanAdd(m_Option))
                    StartBatch();
                else
                    GameAudio.PlayLocal(SoundId.DealFailed);
            }
        }

        string StepTag(int step) => $"{step}/{BlendRules.Steps(m_Recipe)}";

        void StartBatch()
        {
            m_Result = default;
            m_Held = m_Speed = m_Smooth = m_DryTime = 0f;
            m_MilkIn = false;
            m_Title.text = $"THE BLENDER  ·  {RecipeTitle(m_Recipe, BlendDirector.Instance).ToUpperInvariant()}";
            m_Instruction.text = $"{StepTag(1)}  FILL: hold to pour {m_Recipe.FillWhat}. It comes faster the longer you hold. Let go at the green line.";
            m_Pile.gameObject.SetActive(false);
            m_Bottle.gameObject.SetActive(true);
            Tint(m_Milk, MixColor);
            Tint(m_Stream, MixColor);
            Tint(m_Bottle, Color.Lerp(MixColor, Color.white, 0.5f));
            SetPhase(Phase.Filling);
            ShowGauge(m_Recipe.FillLabel, m_Settings.FillTarget, Mathf.Max(0.015f, m_Settings.FillTolerance));
            SetProgress(-1f);
        }

        // ================================================================ every frame

        void Update()
        {
            if (m_Phase == Phase.Idle)
                return;
            var director = BlendDirector.Instance;
            if (director == null || !director.IsSpawned || m_Station == null || FirstPersonController.Local == null)
            {
                Close();
                return;
            }
            if (m_Phase == Phase.Asking)
            {
                if (Time.unscaledTime - m_PhaseAt > 4f)
                    Close();
                return;
            }
            if (CancelPressed())
            {
                Leave(m_MilkIn ? $"You walk away from the blender. The {m_Recipe?.FillWhat ?? "mix"} in the jug is wasted."
                    : m_BatchesDone > 0 ? "Blender off. Pack the batch before you carry it anywhere." : string.Empty);
                return;
            }
            m_Status.style.color = k_Calm;
            var dt = Time.deltaTime;
            switch (m_Phase)
            {
                case Phase.Choosing: UpdateChoose(); break;
                case Phase.Adding: UpdateAdditive(); break;
                case Phase.Filling: UpdateFill(dt); break;
                case Phase.Blending: UpdateBlend(director, dt); break;
                case Phase.Drying: UpdateDry(dt); break;
                case Phase.SendingMilk:
                case Phase.SendingResult:
                    if (Time.unscaledTime - m_PhaseAt > 5f)
                        Leave("The blender didn't answer. Try again.");
                    break;
                case Phase.Result:
                    if (Time.unscaledTime - m_PhaseAt > 0.8f && PrimaryPressed())
                        Choose();
                    break;
            }
        }

        void UpdateFill(float dt)
        {
            var s = m_Settings;
            var stopAt = DebugAuto == 1 ? s.FillTarget - 0.01f : s.FillTarget - 0.14f;
            var held = DebugAuto > 0 ? m_Result.Fill < stopAt : PrimaryHeld();
            if (held)
            {
                m_Held += dt;
                m_Result.Fill += BlendRules.FillStep(m_Held, dt, s);
                if (Time.unscaledTime >= m_NextGlug)
                {
                    GameAudio.PlayLocal(SoundId.Glug);
                    m_NextGlug = Time.unscaledTime + 0.45f;
                }
            }
            else
                m_Held = 0f;
            var level = Mathf.Clamp01(m_Result.Fill);
            DrawMilk(level);
            m_Bottle.localRotation = Quaternion.Slerp(m_Bottle.localRotation, Quaternion.Euler(0f, 0f, held ? -115f : 0f), dt * 10f);
            var mouth = BlenderLayout.JugBase + new Vector3(0f, BlenderLayout.JugHeight + 0.12f, 0f);
            m_Bottle.localPosition = Vector3.Lerp(m_Bottle.localPosition, held ? mouth + new Vector3(-0.1f, 0.03f, 0f) : mouth + new Vector3(-0.3f, -0.1f, 0f), dt * 10f);
            m_Stream.gameObject.SetActive(held);
            var surface = BlenderLayout.JugBase.y + level * BlenderLayout.JugHeight;
            m_Stream.localPosition = new Vector3(BlenderLayout.JugBase.x, (mouth.y + surface) * 0.5f, BlenderLayout.JugBase.z);
            m_Stream.localScale = new Vector3(0.018f, Mathf.Max(0.001f, (mouth.y - surface) * 0.5f), 0.018f);
            SetValue(level, Mathf.Abs(m_Result.Fill - s.FillTarget) <= s.FillTolerance ? k_Good : Color.white);

            var over = m_Result.Fill > s.FillTarget + s.FillTolerance;
            m_Status.text = m_Result.Fill < 0.3f ? $"A batch takes {BlendRules.Describe(m_Recipe)}" : over ? "Past the line! Runny in, runny out." : "Nearly there...";
            // Letting go well short of the line is just a pause; near it (or brimming over) the lid goes on.
            if (m_Result.Fill >= s.FillMax || (!held && m_Result.Fill >= s.FillTarget - 0.15f))
            {
                m_Stream.gameObject.SetActive(false);
                m_Bottle.gameObject.SetActive(false);
                m_Instruction.text = "Lid on...";
                SetPhase(Phase.SendingMilk);
                BlendDirector.Instance.RequestMilkIn(m_RecipeIndex, Dose, Extra);
            }
        }

        void UpdateBlend(BlendDirector director, float dt)
        {
            var s = m_Settings;
            var zone = BlendRules.ZoneAt(Time.unscaledTime - m_PhaseAt, s);
            var held = DebugAuto == 1 ? m_Speed < zone : DebugAuto == 2 ? m_Speed < zone + s.ZoneHalf * (m_Result.BurnSeconds < 4f ? 1.6f : 0f) : PrimaryHeld();
            m_Speed = BlendRules.SpeedStep(m_Speed, held, dt, s);
            var side = BlendRules.ZoneSide(m_Speed, zone, s);
            if (side == 0)
                m_Smooth += dt;
            else if (side > 0)
                m_Result.BurnSeconds += dt;
            SendMotor(m_Speed > s.AudibleSpeed);

            DrawMilk(Mathf.Clamp01(m_Result.Fill) * (1f + 0.05f * m_Speed * Mathf.Sin(Time.unscaledTime * 40f)));
            m_Milk.Rotate(0f, 1500f * m_Speed * dt, 0f, Space.Self);
            ShowGauge("SPEED", zone, s.ZoneHalf);
            SetValue(m_Speed, side == 0 ? k_Good : side > 0 ? k_Bad : Color.white);
            SetProgress(m_Smooth / s.BlendSeconds);

            if (director.Noise == BlendNoise.Officer)
            {
                m_Status.text = "AN OFFICER CAN HEAR THAT! Let go until they've walked on.";
                m_Status.style.color = k_Bad;
            }
            else if (director.Noise == BlendNoise.Neighbours)
            {
                m_Status.text = "It's after curfew. The neighbours are banging on the wall.";
                m_Status.style.color = k_Bad;
            }
            else
                m_Status.text = side > 0 ? "Too fast! You're cooking it." : side == 0 ? "That's the sound of gains." : "Faster...";

            if (m_Smooth >= s.BlendSeconds)
            {
                m_Speed = 0f;
                SendMotor(false);
                SetProgress(-1f);
                if (!m_Recipe.Dry)
                {
                    // Shakes are done when they're smooth: straight into the bottles.
                    m_Instruction.text = "Bottling...";
                    SetPhase(Phase.SendingResult);
                    BlendDirector.Instance.RequestFinish(BlendRules.Score(m_Result, s));
                    return;
                }
                m_Milk.gameObject.SetActive(false);
                m_Pile.gameObject.SetActive(true);
                TintPile(MixColor);
                m_Instruction.text = m_Recipe.DryText.StartsWith("3/3") ? m_Recipe.DryText : $"{StepTag(3)}  {m_Recipe.DryText}";
                SetPhase(Phase.Drying);
            }
        }

        void UpdateDry(float dt)
        {
            var s = m_Settings;
            m_DryTime += dt;
            var full = s.DrySeconds + s.DryBurnSeconds;
            ShowGauge(m_Recipe.DryLabel, s.DrySeconds / full, Mathf.Max(0.015f, s.DryTolerance / full));
            var off = m_DryTime - s.DrySeconds;
            SetValue(m_DryTime / full, Mathf.Abs(off) <= s.DryTolerance ? k_Good : off > 0f ? k_Bad : Color.white);
            var golden = DoneColor;
            TintPile(off <= 0f ? Color.Lerp(MixColor, golden, m_DryTime / s.DrySeconds) : Color.Lerp(golden, new Color(0.22f, 0.13f, 0.08f), off / s.DryBurnSeconds));
            m_Status.text = off < -s.DryTolerance ? "Still damp..." : off <= s.DryTolerance ? "GOLDEN!" : "It's burning!";
            var take = DebugAuto == 1 ? off >= 0f : DebugAuto == 2 ? off >= 1.5f : m_DryTime > 0.5f && PrimaryPressed();
            if (!take && off < s.DryBurnSeconds)
                return;
            m_Result.DryError = off;
            SetPhase(Phase.SendingResult);
            BlendDirector.Instance.RequestFinish(BlendRules.Score(m_Result, s));
        }

        void SendMotor(bool on)
        {
            if (on == m_MotorSent)
                return;
            m_MotorSent = on;
            BlendDirector.Instance?.RequestMotor(on);
        }

        // ================================================================ the host's answers

        void OnAnswer(BlendAnswer answer, int tubs, int grade)
        {
            if (m_Phase == Phase.Idle)
                return;
            switch (answer)
            {
                case BlendAnswer.Started:
                    if (m_Phase == Phase.Asking && !Open())
                    {
                        BlendDirector.Instance?.RequestEnd();
                        m_Phase = Phase.Idle;
                    }
                    break;
                case BlendAnswer.MilkIn:
                    if (m_Phase != Phase.SendingMilk)
                        break;
                    m_MilkIn = true;
                    m_Instruction.text = $"{StepTag(2)}  BLEND: hold for speed, let go to slow down. Stay in the green. It's loud: let go if an officer comes by.";
                    SetPhase(Phase.Blending);
                    break;
                case BlendAnswer.Made:
                    m_MilkIn = false;
                    m_BatchesDone++;
                    var name = BlendRules.GradeFor(grade, m_Settings).Name;
                    var wrapped = m_Recipe.MadeInCover != null ? $", wrapped as {m_Recipe.MadeInCover.PluralName}" : string.Empty;
                    m_Instruction.text = $"{name.ToUpperInvariant()} ({grade}/100): {m_Recipe.Product.FormatAmount(tubs)} in your backpack{wrapped}{(Dose > 0 ? $", with {DustRules.DoseName(Dose)} of Pump Dust" : Extra > 0 ? $", with {AdditiveRules.Name(Extra, m_Settings)}" : string.Empty)}.";
                    m_Status.text = "Click: another batch   ·   Esc: done";
                    m_Milk.gameObject.SetActive(false);
                    GameAudio.PlayLocal(grade >= 45 ? SoundId.SearchClean : SoundId.DealFailed);
                    m_Gauge.style.display = DisplayStyle.None;
                    SetPhase(Phase.Result);
                    break;
                case BlendAnswer.Ended:
                    var wasted = m_MilkIn;
                    Close();
                    Toast(wasted ? $"Blending interrupted. The {m_Recipe?.FillWhat ?? "mix"} in the jug is wasted." : "You left the blender.");
                    break;
                default:
                    var open = m_Phase != Phase.Asking;
                    var text = Explain(answer);
                    if (open)
                        Leave(text);
                    else
                    {
                        m_Phase = Phase.Idle;
                        Toast(text);
                    }
                    break;
            }
        }

        string Explain(BlendAnswer answer) => answer switch
        {
            BlendAnswer.InUse => "Someone is already blending. Keep watch for them.",
            BlendAnswer.Busy => "You're busy with something else.",
            BlendAnswer.TooFar => "Too far from the blender.",
            BlendAnswer.NeedMilk => m_Recipe != null ? $"A batch of {m_Recipe.Name.ToLowerInvariant()} takes {BlendRules.Describe(m_Recipe)}, fresh, from your backpack."
                : "Bring fresh milk, eggs or whey for a batch.",
            BlendAnswer.NeedDust => "You don't have enough of that additive in your backpack.",
            BlendAnswer.NoCash => "The crew can't pay the blender licence. Very funny, Chancellor.",
            BlendAnswer.NoRoom => "No room in your backpack for the batch.",
            _ => "That didn't work.",
        };

        // ================================================================ drawing

        void DrawMilk(float level)
        {
            m_Milk.gameObject.SetActive(level > 0.005f);
            var half = Mathf.Max(0.001f, level * BlenderLayout.JugHeight * 0.5f);
            m_Milk.localPosition = BlenderLayout.JugBase + new Vector3(0f, half, 0f);
            m_Milk.localScale = new Vector3(BlenderLayout.JugRadius * 1.8f, half, BlenderLayout.JugRadius * 1.8f);
        }

        void TintPile(Color color) => Tint(m_Pile, color);

        void Tint(Transform prop, Color color)
        {
            if (prop == null)
                return;
            m_Block.SetColor(s_BaseColor, color);
            prop.GetComponent<Renderer>().SetPropertyBlock(m_Block);
        }

        Transform Prop(PrimitiveType type, string name, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(m_Root, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            if (material != null)
                go.GetComponent<Renderer>().sharedMaterial = material;
            return go.transform;
        }

        void ShowGauge(string label, float centre, float half)
        {
            m_Gauge.style.display = DisplayStyle.Flex;
            m_GaugeLabel.text = label;
            m_Zone.style.bottom = Length.Percent(Mathf.Clamp01(centre - half) * 100f);
            m_Zone.style.height = Length.Percent(Mathf.Clamp01(half * 2f) * 100f);
        }

        void SetValue(float value, Color color)
        {
            m_Value.style.bottom = Length.Percent(Mathf.Clamp01(value) * 100f);
            m_Value.style.backgroundColor = color;
        }

        void SetProgress(float share)
        {
            m_ProgressBack.style.display = share < 0f ? DisplayStyle.None : DisplayStyle.Flex;
            m_ProgressFill.style.width = Length.Percent(Mathf.Clamp01(share) * 100f);
        }

        // ================================================================ input and UI

        static bool PrimaryPressed() =>
            (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
            (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);

        static bool PrimaryHeld() =>
            (Mouse.current != null && Mouse.current.leftButton.isPressed) ||
            (Keyboard.current != null && Keyboard.current.spaceKey.isPressed) ||
            (Gamepad.current != null && (Gamepad.current.buttonSouth.isPressed || Gamepad.current.rightTrigger.isPressed));

        /// <summary>-1 / +1 for left / right this frame (A/D, arrows, d-pad, shoulder buttons), else 0.</summary>
        static int StepPressed()
        {
            var k = Keyboard.current;
            var g = Gamepad.current;
            if ((k != null && (k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame))
                || (g != null && (g.dpad.left.wasPressedThisFrame || g.dpad.up.wasPressedThisFrame || g.leftShoulder.wasPressedThisFrame)))
                return -1;
            if ((k != null && (k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame))
                || (g != null && (g.dpad.right.wasPressedThisFrame || g.dpad.down.wasPressedThisFrame || g.rightShoulder.wasPressedThisFrame)))
                return 1;
            return 0;
        }

        static bool CancelPressed() =>
            (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);

        static void Toast(string text)
        {
            var law = FindAnyObjectByType<LawHudController>();
            if (law != null)
                law.Push(text, false);
        }

        void BuildUi(VisualElement root)
        {
            m_Panel = new VisualElement { name = "blend", pickingMode = PickingMode.Ignore };
            m_Panel.style.position = Position.Absolute;
            m_Panel.style.left = m_Panel.style.right = m_Panel.style.top = m_Panel.style.bottom = 0;

            var banner = new VisualElement { pickingMode = PickingMode.Ignore };
            banner.style.position = Position.Absolute;
            banner.style.left = Length.Percent(20);
            banner.style.right = Length.Percent(20);
            banner.style.top = 12;
            banner.style.backgroundColor = new Color(0.16f, 0.12f, 0.1f, 0.88f);
            banner.style.paddingLeft = banner.style.paddingRight = 14;
            banner.style.paddingTop = banner.style.paddingBottom = 8;
            Round(banner, 6);
            m_Title = NewLabel(banner, 15, new Color(1f, 0.82f, 0.45f), true);
            m_Instruction = NewLabel(banner, 19, Color.white, true);
            m_Instruction.style.whiteSpace = WhiteSpace.Normal;
            m_Status = NewLabel(banner, 15, k_Calm, true);
            m_Status.style.whiteSpace = WhiteSpace.Normal;
            m_ProgressBack = new VisualElement { pickingMode = PickingMode.Ignore };
            m_ProgressBack.style.height = 10;
            m_ProgressBack.style.marginTop = 6;
            m_ProgressBack.style.backgroundColor = new Color(0f, 0f, 0f, 0.5f);
            Round(m_ProgressBack, 5);
            m_ProgressFill = new VisualElement { pickingMode = PickingMode.Ignore };
            m_ProgressFill.style.height = Length.Percent(100);
            m_ProgressFill.style.backgroundColor = k_Good;
            Round(m_ProgressFill, 5);
            m_ProgressBack.Add(m_ProgressFill);
            banner.Add(m_ProgressBack);
            m_Panel.Add(banner);

            m_Gauge = new VisualElement { pickingMode = PickingMode.Ignore };
            m_Gauge.style.position = Position.Absolute;
            m_Gauge.style.right = Length.Percent(17);
            m_Gauge.style.top = Length.Percent(28);
            m_Gauge.style.height = Length.Percent(44);
            m_Gauge.style.width = 46;
            m_Gauge.style.backgroundColor = new Color(0.1f, 0.09f, 0.08f, 0.88f);
            Round(m_Gauge, 8);
            m_Zone = new VisualElement { pickingMode = PickingMode.Ignore };
            m_Zone.style.position = Position.Absolute;
            m_Zone.style.left = m_Zone.style.right = 4;
            m_Zone.style.backgroundColor = new Color(0.3f, 0.7f, 0.3f, 0.65f);
            m_Gauge.Add(m_Zone);
            m_Value = new VisualElement { pickingMode = PickingMode.Ignore };
            m_Value.style.position = Position.Absolute;
            m_Value.style.left = m_Value.style.right = -6;
            m_Value.style.height = 7;
            m_Value.style.marginBottom = -3;
            Round(m_Value, 3);
            m_Gauge.Add(m_Value);
            m_GaugeLabel = NewLabel(m_Gauge, 14, Color.white, true);
            m_GaugeLabel.style.position = Position.Absolute;
            m_GaugeLabel.style.left = m_GaugeLabel.style.right = -20;
            m_GaugeLabel.style.bottom = -26;
            m_GaugeLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            m_Panel.Add(m_Gauge);

            m_Footer = NewLabel(m_Panel, 14, new Color(1f, 1f, 1f, 0.85f), false);
            m_Footer.style.position = Position.Absolute;
            m_Footer.style.left = m_Footer.style.right = 0;
            m_Footer.style.bottom = 118;
            m_Footer.style.unityTextAlign = TextAnchor.MiddleCenter;
            m_Footer.text = "Hold click / Space / A   ·   Esc / B: leave (what's in the jug is wasted)";
            root.Add(m_Panel);
            m_Panel.style.display = DisplayStyle.None;
        }

        static void Round(VisualElement e, float r)
        {
            e.style.borderTopLeftRadius = e.style.borderTopRightRadius = r;
            e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r;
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
