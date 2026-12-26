using ProteinUnderground.Audio;
using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Powder
{
    /// <summary>
    /// The blender in the garage (0.1.23; shakes and bars too since 0.1.24): a piece of furniture you buy. Using it asks the host for it, then the local
    /// <see cref="UI.BlendSession"/> opens. The shaking, the swirl and the racket are presentation on every machine, from the
    /// host's synced motor state.
    /// </summary>
    public class BlenderStation : MonoBehaviour, IInteractable
    {
        [Tooltip("Shakes while the motor runs.")]
        [SerializeField] Transform m_Jug;
        [Tooltip("The milk in the jug: shown and spun while the motor runs.")]
        [SerializeField] Transform m_Swirl;
        [SerializeField] Renderer[] m_Labels = new Renderer[0];

        Base.Furniture m_Furniture;
        AudioSource m_Loop;
        Vector3 m_JugHome;
        MaterialPropertyBlock m_Block;
        static readonly int s_BaseColor = Shader.PropertyToID("_BaseColor");

        void Awake()
        {
            m_Furniture = GetComponentInParent<Base.Furniture>(true);
            if (m_Jug != null)
                m_JugHome = m_Jug.localPosition;
            m_Block = new MaterialPropertyBlock();
        }

        void OnEnable() => BlendDirector.Changed += Relabel;
        void OnDisable() => BlendDirector.Changed -= Relabel;
        void Start() => Relabel();

        /// <summary>Bought and put up.</summary>
        public bool Usable => m_Furniture != null && Base.FurnitureDirector.Instance != null
                              && Base.FurnitureDirector.Owned(m_Furniture.RequiresUpgrade) && Base.FurnitureDirector.Instance.IsPlaced(m_Furniture.Id);

        public bool CanInteract => Usable && BlendDirector.Instance != null && BlendDirector.Instance.IsSpawned
                                   && InventoryContainer.LocalBackpack != null && !UI.BlendSession.IsOpen;

        public string InteractionText
        {
            get
            {
                var director = BlendDirector.Instance;
                var state = GameState.Instance;
                var backpack = InventoryContainer.LocalBackpack;
                if (director == null || state == null || backpack == null || director.Settings == null)
                    return string.Empty;
                // With the Ministry on its way there's one thing to do here (0.1.30).
                if (Raids.RaidDirector.IsActive && !director.User.HasValue)
                    return director.IsDirty && !Raids.RaidDirector.IsSearching ? "Wipe the blender down. It's EVIDENCE!" : "Blender: not now, the Ministry is coming";
                if (director.User.HasValue)
                    return "Someone is blending";
                var slots = backpack.Snapshot();
                var can = new System.Collections.Generic.List<string>();
                foreach (var recipe in director.Recipes)
                {
                    if (BlendRules.HasInputs(slots, recipe, state.Catalog, state.Now))
                        can.Add(recipe.Name.ToLowerInvariant());
                }
                if (can.Count == 0)
                    return "Blender: nothing to blend";
                var licence = director.Licence;
                return $"Use the blender{(licence > 0 ? $" (licence ${licence} a batch)" : string.Empty)}";
            }
        }

        public void Interact()
        {
            if (!Raids.RaidDirector.IsActive)
            {
                var tooAngry = Gains.PlayerMuscle.LocalDelicateBlock();
                if (tooAngry != null)
                {
                    UI.PhoneController.Toast("Too angry", tooAngry, true);
                    return;
                }
                UI.BlendSession.Begin(this);
            }
            else if (BlendDirector.Instance.IsDirty)
                BlendDirector.Instance.RequestWipe();
        }

        Renderer m_Print;
        Transform m_Body;
        GameObject m_Lid;

        /// <summary>The modelled jug, milk, lid and tub labels take over from the plain ones; the collider stays on the old jug.</summary>
        internal void Dress(Renderer print, Transform body, Transform milk, GameObject lid)
        {
            // While editing the scene the saved references stay what they are.
            if (!Application.isPlaying)
                return;
            m_Print = print;
            m_Body = body;
            m_Lid = lid;
            if (m_Swirl != null)
                m_Swirl.gameObject.SetActive(false);
            m_Swirl = milk;
            Relabel();
        }

        void Relabel()
        {
            var flavour = BlendDirector.Instance != null ? BlendDirector.Instance.Flavour : null;
            if (flavour == null || m_Block == null)
                return;
            m_Block.SetColor(s_BaseColor, flavour.Color);
            foreach (var label in m_Labels)
                if (label != null)
                    label.SetPropertyBlock(m_Block);
            if (m_Print != null)
                m_Print.SetPropertyBlock(m_Block);
        }

        void Update()
        {
            var director = BlendDirector.Instance;
            var running = director != null && director.IsSpawned && director.MotorRunning;
            // Whoever is at the blender sees their own milk level instead (BlendSession).
            var swirl = running && !UI.BlendSession.IsOpen;
            if (m_Swirl != null && m_Swirl.gameObject.activeSelf != swirl)
                m_Swirl.gameObject.SetActive(swirl);
            if (m_Jug != null)
                m_Jug.localPosition = running
                    ? m_JugHome + new Vector3(Mathf.Sin(Time.time * 71f), Mathf.Abs(Mathf.Sin(Time.time * 53f)), Mathf.Cos(Time.time * 67f)) * 0.004f
                    : m_JugHome;
            if (m_Body != null && m_Jug != null)
                m_Body.localPosition = m_Jug.localPosition - m_JugHome;
            // The lid is off while you pour.
            if (m_Lid != null && m_Lid.activeSelf == UI.BlendSession.IsOpen)
                m_Lid.SetActive(!UI.BlendSession.IsOpen);
            if (running && m_Swirl != null)
                m_Swirl.Rotate(0f, 900f * Time.deltaTime, 0f, Space.Self);
            UpdateSound(running);
        }

        void UpdateSound(bool running)
        {
            if (!running)
            {
                if (m_Loop != null && m_Loop.isPlaying)
                    m_Loop.Stop();
                return;
            }
            if (m_Loop == null)
            {
                m_Loop = gameObject.AddComponent<AudioSource>();
                m_Loop.playOnAwake = false;
                m_Loop.loop = true;
                m_Loop.spatialBlend = 1f;
                m_Loop.rolloffMode = AudioRolloffMode.Linear;
                m_Loop.dopplerLevel = 0f;
            }
            if (!m_Loop.isPlaying)
                GameAudio.Instance?.PlayLoopOn(m_Loop, SoundId.BlenderLoop);
            // Your own hand on the button changes the pitch.
            m_Loop.pitch = UI.BlendSession.IsOpen ? 0.7f + 0.6f * UI.BlendSession.Speed : 1f;
        }
    }
}

namespace ProteinUnderground.Powder
{
    /// <summary>Where things stand on the blender table, in its own space (the player on +z): shared by the setup and the hands-on view.</summary>
    public static class BlenderLayout
    {
        public const float TableHeight = 0.86f;
        public const float JugRadius = 0.12f;
        public const float JugHeight = 0.36f;
        public static readonly Vector3 JugBase = new Vector3(-0.12f, 1.06f, 0f);
        public static readonly Vector3 Tray = new Vector3(0.42f, TableHeight + 0.02f, 0.04f);
    }
}
