using System.Collections.Generic;
using ProteinUnderground.Interaction;
using ProteinUnderground.Regime;
using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>
    /// A billboard or screen whose slogan follows the regime's mood (active decrees, arrests, district heat).
    /// Every peer works the text out from synced state, so all players read the same slogan. While a Ministry film
    /// is on (<see cref="PropagandaBroadcast"/>) the film covers the slogan, unless the crew's poster is up. Presentation only.
    /// </summary>
    public class PropagandaDisplay : MonoBehaviour, IInteractable
    {
        static readonly Color k_CrewColour = new Color(1f, 0.62f, 0.2f);
        static readonly List<PropagandaDisplay> s_All = new List<PropagandaDisplay>();
        static List<PropagandaDisplay> s_Billboards;

        [SerializeField] TextMesh[] m_Texts;
        [Tooltip("Which slogan in the rotation this display shows; neighbours with different slots show different slogans.")]
        [SerializeField] int m_Slot;
        [SerializeField] string m_Fallback = "STAY WEAK.\nSTAY COMPLIANT.";

        float m_NextUpdate;
        string m_Shown;
        Color[] m_Colours;
        MeshRenderer[] m_Lettering;
        GameObject[] m_Screens;
        bool m_ShowsFilm, m_Ours;

        public int Slot => m_Slot;
        public string Shown => m_Shown;

        /// <summary>For a generated model: a screen of the Ministry's own, with one slogan.</summary>
        internal static void Add(GameObject on, TextMesh text, int slot)
        {
            var display = on.AddComponent<PropagandaDisplay>();
            display.m_Texts = new[] { text };
            display.m_Slot = slot;
        }

        void OnEnable()
        {
            s_All.Add(this);
            s_Billboards = null;
        }

        void OnDisable()
        {
            s_All.Remove(this);
            s_Billboards = null;
        }

        /// <summary>The billboards the crew can paste over (not the Ministry TV), in the same order on every machine: by position.</summary>
        public static IReadOnlyList<PropagandaDisplay> Billboards
        {
            get
            {
                if (s_Billboards != null)
                    return s_Billboards;
                s_Billboards = s_All.FindAll(d => d != null && d.IsBillboard);
                s_Billboards.Sort((a, b) =>
                {
                    var pa = a.transform.position;
                    var pb = b.transform.position;
                    return pa.x != pb.x ? pa.x.CompareTo(pb.x) : pa.z.CompareTo(pb.z);
                });
                return s_Billboards;
            }
        }

        /// <summary>A street billboard (the greybox names them Billboard_...): the crew can paste a poster over it.</summary>
        public bool IsBillboard => name.StartsWith("Billboard_");

        public int BillboardIndex => IsBillboard ? IndexOf(this) : -1;

        static int IndexOf(PropagandaDisplay display)
        {
            var boards = Billboards;
            for (var i = 0; i < boards.Count; i++)
                if (boards[i] == display)
                    return i;
            return -1;
        }

        /// <summary>"the MEAT IS DEFEAT! billboard", for the painters' texts.</summary>
        public string PlaceName => IsBillboard ? $"the {name.Substring("Billboard_".Length)} billboard" : name;

        /// <summary>Distance on the ground, so the high panel doesn't count against reach.</summary>
        public float DistanceTo(Vector3 point)
        {
            var p = transform.position;
            return Vector2.Distance(new Vector2(p.x, p.z), new Vector2(point.x, point.z));
        }

        // The films are 2:1. The Ministry TV's screen is exactly that; on a billboard the film leaves a green edge.
        Vector2 ScreenSize => IsBillboard ? new Vector2(5f, 2.5f) : new Vector2(4.8f, 2.4f);
        float ScreenHeight => IsBillboard && m_Texts != null && m_Texts.Length > 0 && m_Texts[0] != null ? m_Texts[0].transform.localPosition.y : 6.1f;

        public Vector3 ScreenCentre => transform.position + Vector3.up * ScreenHeight;

        /// <summary>The closest display that shows the Ministry's films (no crew poster over it), or null when none is in range.</summary>
        public static PropagandaDisplay NearestScreen(Vector3 point, float range)
        {
            PropagandaDisplay nearest = null;
            var best = range * range;
            foreach (var display in s_All)
            {
                var distance = (display.ScreenCentre - point).sqrMagnitude;
                if (distance >= best || display.IsCrew)
                    continue;
                nearest = display;
                best = distance;
            }
            return nearest;
        }

        bool IsCrew => IsBillboard && RegimeDirector.IsCrewPoster(BillboardIndex);

        public string InteractionText
        {
            get
            {
                var cost = RegimeDirector.Instance != null && RegimeDirector.Instance.Settings != null ? RegimeDirector.Instance.Settings.PosterCost : 0;
                return $"Paste a crew poster over it (${cost})";
            }
        }

        public bool CanInteract => IsBillboard && RegimeDirector.Instance != null && RegimeDirector.Instance.IsSpawned && !IsCrew;

        public void Interact()
        {
            if (CanInteract)
                RegimeDirector.Instance.RequestPaste(BillboardIndex);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ListenForAnswers()
        {
            RegimeDirector.PasteAnswered -= OnPasteAnswered;
            RegimeDirector.PasteAnswered += OnPasteAnswered;
        }

        static void OnPasteAnswered(PasteResult result, int billboard)
        {
            var settings = RegimeDirector.Instance != null ? RegimeDirector.Instance.Settings : null;
            switch (result)
            {
                case PasteResult.Ok:
                    UI.PhoneController.Toast("POSTER UP", $"{PosterRules.CrewSlogan(billboard, settings).Replace('\n', ' ')} The street noticed. So will the Ministry.", false);
                    Audio.GameAudio.PlayLocal(Audio.SoundId.CashOut);
                    break;
                case PasteResult.NotEnoughMoney:
                    UI.PhoneController.Toast("NO POSTER", $"Printing costs ${(settings != null ? settings.PosterCost : 0)}. The crew pot is short.", true);
                    break;
                case PasteResult.TooFar:
                    UI.PhoneController.Toast("NO POSTER", "Get right up to the billboard.", true);
                    break;
                case PasteResult.AlreadyOurs:
                    UI.PhoneController.Toast("NO POSTER", "That one's already ours.", false);
                    break;
                default:
                    UI.PhoneController.Toast("NO POSTER", "Not now.", true);
                    break;
            }
        }

        void Awake()
        {
            // Before a game starts, a billboard keeps whatever it was built with.
            if (m_Texts != null && m_Texts.Length > 0 && m_Texts[0] != null && !string.IsNullOrEmpty(m_Texts[0].text))
                m_Fallback = m_Texts[0].text;
            PropagandaBroadcast.Ensure();
        }

        void ShowFilm(bool show)
        {
            if (show == m_ShowsFilm || m_Texts == null)
                return;
            m_ShowsFilm = show;
            if (m_Screens == null)
            {
                m_Screens = new GameObject[m_Texts.Length];
                m_Lettering = System.Array.ConvertAll(GetComponentsInChildren<TextMesh>(), text => text.GetComponent<MeshRenderer>());
                for (var i = 0; i < m_Texts.Length; i++)
                    if (m_Texts[i] != null)
                        m_Screens[i] = BuildScreen(m_Texts[i].transform);
            }
            foreach (var lettering in m_Lettering)
                if (lettering != null)
                    lettering.enabled = !show;
            foreach (var screen in m_Screens)
                if (screen != null)
                    screen.SetActive(show);
        }

        /// <summary>A flat screen in the plane of the slogan, facing the same way.</summary>
        GameObject BuildScreen(Transform slogan)
        {
            var screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
            screen.name = "Film";
            Destroy(screen.GetComponent<Collider>());
            screen.transform.SetParent(slogan.parent, false);
            screen.transform.localPosition = new Vector3(slogan.localPosition.x, ScreenHeight, slogan.localPosition.z);
            screen.transform.localRotation = slogan.localRotation;
            screen.transform.localScale = new Vector3(ScreenSize.x, ScreenSize.y, 1f);
            var renderer = screen.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = PropagandaBroadcast.Picture;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return screen;
        }

        void Update()
        {
            ShowFilm(PropagandaBroadcast.OnAir && !IsCrew);
            if (Time.unscaledTime < m_NextUpdate)
                return;
            m_NextUpdate = Time.unscaledTime + 1f;
            var regime = RegimeDirector.Instance;
            var crew = IsCrew;
            var ours = crew || MinistryDirector.ScreensTaken;
            var text = crew ? PosterRules.CrewSlogan(BillboardIndex, regime.Settings)
                : regime != null && regime.IsSpawned ? regime.SloganFor(m_Slot) : string.Empty;
            if (string.IsNullOrEmpty(text))
                text = m_Fallback;
            if (text == m_Shown && ours == m_Ours)
                return;
            m_Shown = text;
            m_Ours = ours;
            if (m_Texts == null)
                return;
            if (m_Colours == null)
            {
                m_Colours = new Color[m_Texts.Length];
                for (var i = 0; i < m_Texts.Length; i++)
                    m_Colours[i] = m_Texts[i] != null ? m_Texts[i].color : Color.white;
            }
            for (var i = 0; i < m_Texts.Length; i++)
            {
                if (m_Texts[i] == null)
                    continue;
                m_Texts[i].text = text;
                m_Texts[i].color = ours ? k_CrewColour : m_Colours[i];
            }
        }
    }
}
