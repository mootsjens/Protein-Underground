using System.Collections.Generic;
using ProteinUnderground.Player;
using ProteinUnderground.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// Speech bubbles over the heads of people in the street. Drawn on this machine only, under the rest of the HUD. A bubble fades with
    /// distance and hides behind walls, so you only read what you could overhear.
    /// </summary>
    public sealed class SpeechBubbles : MonoBehaviour
    {
        const float k_FadeFrom = 13f, k_FadeTo = 18f;
        const float k_FullSize = 5f;     // metres: bigger than this never
        const float k_PopSeconds = .16f;
        const float k_LookSeconds = .12f;
        const int k_Most = 5;

        sealed class Bubble
        {
            public ModularNpc Speaker;
            public VisualElement Root;
            public Label Text;
            public float Born, Until, NextLook, Alpha;
            public bool Seen;
        }

        static readonly Color s_Paper = new(1f, .97f, .88f), s_Ink = new(.13f, .15f, .2f);
        static SpeechBubbles s_Instance;

        readonly List<Bubble> m_Bubbles = new();
        VisualElement m_Layer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Instance = null;

        /// <summary>Show a line over somebody's head. Replaces whatever they were saying.</summary>
        public static void Say(ModularNpc speaker, string line, float seconds)
        {
            if (!speaker || string.IsNullOrEmpty(line) || !Ready())
                return;
            s_Instance.Add(speaker, line, seconds);
            Audio.GameAudio.Mumble(speaker, line);
        }

        public static bool IsSpeaking(ModularNpc npc)
        {
            if (!s_Instance)
                return false;
            foreach (var bubble in s_Instance.m_Bubbles)
                if (bubble.Speaker == npc && Time.time < bubble.Until)
                    return true;
            return false;
        }

        static bool Ready()
        {
            if (s_Instance && s_Instance.m_Layer != null)
                return true;
            // Same scaling and theme as the rest of the HUD, whichever document that comes from.
            UIDocument hud = null;
            foreach (var document in FindObjectsByType<UIDocument>())
                if (document.panelSettings && document.isActiveAndEnabled) hud = document;
            if (!hud)
                return false;
            if (!s_Instance)
                s_Instance = new GameObject("Speech bubbles").AddComponent<SpeechBubbles>();
            var ui = s_Instance.TryGetComponent<UIDocument>(out var own) ? own : s_Instance.gameObject.AddComponent<UIDocument>();
            ui.panelSettings = hud.panelSettings;
            ui.sortingOrder = -50;
            var root = ui.rootVisualElement;
            if (root == null)
                return false;
            root.pickingMode = PickingMode.Ignore;
            Fill(root);
            var layer = new VisualElement { name = "speechBubbles", pickingMode = PickingMode.Ignore };
            Fill(layer);
            root.Add(layer);
            s_Instance.m_Layer = layer;
            return true;
        }

        static void Fill(VisualElement e)
        {
            e.style.position = Position.Absolute;
            e.style.left = e.style.top = e.style.right = e.style.bottom = 0f;
        }

        void Add(ModularNpc speaker, string line, float seconds)
        {
            var bubble = m_Bubbles.Find(b => b.Speaker == speaker);
            if (bubble == null)
            {
                if (m_Bubbles.Count >= k_Most)
                    Remove(0);
                bubble = new Bubble { Speaker = speaker };
                Build(bubble);
                m_Layer.Add(bubble.Root);
                m_Bubbles.Add(bubble);
            }
            bubble.Text.text = line;
            bubble.Born = Time.time;
            bubble.Until = Time.time + seconds;
            bubble.NextLook = 0f;
        }

        static void Build(Bubble bubble)
        {
            var root = new VisualElement { pickingMode = PickingMode.Ignore };
            root.style.position = Position.Absolute;
            root.style.left = root.style.top = 0f;
            root.style.alignItems = Align.Center;
            root.style.opacity = 0f;
            // Grows out of the tip of the tail.
            root.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(100), 0);

            var text = new Label { pickingMode = PickingMode.Ignore, enableRichText = false };
            text.style.whiteSpace = WhiteSpace.Normal;
            text.style.maxWidth = 330f;
            text.style.fontSize = 22f;
            text.style.unityFontStyleAndWeight = FontStyle.Bold;
            text.style.unityTextAlign = TextAnchor.MiddleCenter;
            text.style.color = s_Ink;
            text.style.backgroundColor = s_Paper;
            text.style.paddingLeft = text.style.paddingRight = 16f;
            text.style.paddingTop = text.style.paddingBottom = 9f;
            text.style.marginLeft = text.style.marginRight = text.style.marginTop = text.style.marginBottom = 0f;
            Border(text.style, 3f);
            text.style.borderTopLeftRadius = text.style.borderTopRightRadius = 18f;
            text.style.borderBottomLeftRadius = text.style.borderBottomRightRadius = 18f;
            root.Add(text);

            // A square on its corner. Its upper half covers the border it hangs from.
            var tail = new VisualElement { pickingMode = PickingMode.Ignore };
            tail.style.width = tail.style.height = 18f;
            tail.style.marginTop = -11f;
            tail.style.marginBottom = 4f;
            tail.style.backgroundColor = s_Paper;
            tail.style.rotate = new Rotate(new Angle(45f, AngleUnit.Degree));
            Border(tail.style, 3f);
            tail.style.borderTopWidth = tail.style.borderLeftWidth = 0f;
            root.Add(tail);

            bubble.Root = root;
            bubble.Text = text;
        }

        static void Border(IStyle style, float width)
        {
            style.borderTopWidth = style.borderRightWidth = style.borderBottomWidth = style.borderLeftWidth = width;
            style.borderTopColor = style.borderRightColor = style.borderBottomColor = style.borderLeftColor = s_Ink;
        }

        void Remove(int index)
        {
            m_Bubbles[index].Root.RemoveFromHierarchy();
            m_Bubbles.RemoveAt(index);
        }

        void LateUpdate()
        {
            var camera = Camera.main;
            for (var i = m_Bubbles.Count - 1; i >= 0; i--)
            {
                var bubble = m_Bubbles[i];
                if (!bubble.Speaker || !bubble.Speaker.isActiveAndEnabled || Time.time >= bubble.Until && bubble.Alpha <= 0f)
                {
                    Remove(i);
                    continue;
                }
                Place(bubble, camera);
            }
        }

        void Place(Bubble bubble, Camera camera)
        {
            var head = bubble.Speaker.SpeechPoint;
            var distance = 0f;
            var visible = camera && m_Layer.panel != null;
            if (visible)
            {
                var to = head - camera.transform.position;
                distance = to.magnitude;
                visible = distance < k_FadeTo && Vector3.Dot(to, camera.transform.forward) > .3f;
            }
            if (visible && Time.time >= bubble.NextLook)
            {
                bubble.NextLook = Time.time + k_LookSeconds;
                bubble.Seen = Clear(camera.transform.position, head - Vector3.up * .3f, bubble.Speaker.transform);
            }
            var wanted = visible && bubble.Seen && Time.time < bubble.Until ? Mathf.InverseLerp(k_FadeTo, k_FadeFrom, distance) : 0f;
            bubble.Alpha = Mathf.MoveTowards(bubble.Alpha, wanted, Time.deltaTime * 6f);
            bubble.Root.style.opacity = bubble.Alpha;
            if (!visible)
            {
                bubble.Alpha = 0f;
                bubble.Root.style.opacity = 0f;
                return;
            }
            if (float.IsNaN(bubble.Root.layout.width))
            {
                bubble.Root.style.opacity = 0f; // not measured yet
                return;
            }
            var at = RuntimePanelUtils.CameraTransformWorldToPanel(m_Layer.panel, head, camera);
            var pop = Mathf.Clamp01((Time.time - bubble.Born) / k_PopSeconds);
            var size = Mathf.Clamp(k_FullSize / Mathf.Max(distance, .1f), .55f, 1f) * (.7f + .3f * pop + .12f * Mathf.Sin(pop * Mathf.PI));
            bubble.Root.style.translate = new Translate(new Length(at.x - bubble.Root.layout.width * .5f), new Length(at.y - bubble.Root.layout.height));
            bubble.Root.style.scale = new Scale(new Vector3(size, size, 1f));
        }

        /// <summary>The clerk of the ration depot is always behind something solid, but there is a hole in it.</summary>
        static bool AtTheWindow(Vector3 eye, Transform speaker)
        {
            var depot = ModularBuilding.Find(ModularBuilding.Site.RationDepot);
            return depot && speaker.IsChildOf(depot.transform) && depot.InDepot(eye);
        }

        // People don't block the view of a bubble, walls do.
        static bool Clear(Vector3 eye, Vector3 head, Transform speaker)
        {
            if (!Physics.Linecast(eye, head, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(speaker))
                return true;
            var me = FirstPersonController.Local;
            return me && hit.transform.IsChildOf(me.transform) || hit.transform.GetComponentInParent<ModularNpc>() || AtTheWindow(eye, speaker);
        }
    }
}
