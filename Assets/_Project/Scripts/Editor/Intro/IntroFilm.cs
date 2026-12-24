using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Media;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ProteinUnderground.Editor.Intro
{
    /// <summary>
    /// The first-launch intro, filmed with the game's own people in the Burrows. Every frame is worked out from its time alone,
    /// so any still can be drawn on its own. The scene is only opened in memory. Timing comes from Art/Source/Intro/timeline.json,
    /// whose sound already has the effects in place. Silent: the soundtrack and the captions are added afterwards.
    /// </summary>
    sealed partial class IntroFilm : IDisposable
    {
        const string Folder = "Art/Source/Intro/";
        const int Width = 1920, Height = 1080, Fps = 24, Total = 2379;

        [Serializable] sealed class Line { public string who, cap; public float s, e; public float[] mouth; }
        [Serializable] sealed class Act { public string id; public float start, dur; public Line[] lines; }
        [Serializable] sealed class Script { public Act[] acts; }

        [MenuItem("Protein Underground/Intro/Contact Sheet", priority = 200)]
        static void SheetMenu() => Run(film => film.Sheet(Folder + "film3d/sheet.jpg", Times(2), 6, 480, true));

        [MenuItem("Protein Underground/Intro/Render the Film", priority = 201)]
        static void FilmMenu() => Run(film => film.Encode(Folder + "film3d/intro-3d-silent.mp4", 0, Total));

        /// <summary>For batch mode (-executeMethod ProteinUnderground.Editor.Intro.IntroFilm.RenderBatch).</summary>
        public static void RenderBatch()
        {
            using var film = new IntroFilm();
            film.Encode(Folder + "film3d/intro-3d-silent.mp4", 0, Total);
            film.Sheet(Folder + "film3d/sheet.jpg", Times(2), 6, 480, true);
        }

        static float[] Times(float step)
        {
            var times = new List<float>();
            for (float t = 1; t < Total / (float)Fps; t += step) times.Add(t);
            return times.ToArray();
        }

        static void Run(Action<IntroFilm> job)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var before = EditorSceneManager.GetActiveScene().path;
            try
            {
                using var film = new IntroFilm();
                job(film);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                if (!string.IsNullOrEmpty(before)) EditorSceneManager.OpenScene(before);
            }
        }

        readonly IntroStage m_Stage;
        readonly IntroPaint m_Paint = new();
        readonly Sculptor m;
        readonly Act[] m_Acts;
        readonly List<Figure> m_Cast = new();
        readonly List<Place> m_Places = new();
        readonly Transform m_Hud;
        readonly Material m_Flat, m_Fade;
        readonly Transform m_FadeQuad;
        readonly ColorAdjustments m_Grade;
        readonly bool m_AsyncShaders;
        readonly RenderTexture m_Big, m_Small;

        IntroFilm()
        {
            // No placeholder shaders in a film.
            m_AsyncShaders = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            m_Acts = JsonUtility.FromJson<Script>("{\"acts\":" + File.ReadAllText(Folder + "timeline.json") + "}").acts;
            m_Stage = new IntroStage();
            m = new Sculptor(m_Paint);
            m_Flat = m_Paint.Keep(new Material(Shader.Find("Universal Render Pipeline/Unlit")));
            m_Flat.SetTexture("_BaseMap", m_Paint.Enamel.GetTexture("_BaseMap"));

            // Drawn twice as large and halved: smooth edges on every sign.
            m_Big = m_Paint.Keep(new RenderTexture(Width * 2, Height * 2, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { filterMode = FilterMode.Bilinear });
            m_Small = m_Paint.Keep(new RenderTexture(Width, Height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { filterMode = FilterMode.Bilinear });

            // Counters live on a pane in front of the lens: one unit is half the height of the picture.
            m_Hud = new GameObject("Lens") { hideFlags = HideFlags.DontSave }.transform;
            m_Hud.SetParent(m_Stage.Camera.transform, false);
            m_Hud.localRotation = Quaternion.Euler(0, 180, 0);
            m_Fade = m_Paint.Veil(Color.black);
            m_FadeQuad = m.Box(Vector3.zero, new(5, 3, .001f), 0xFFFFFF, 0).Batch("Fade", m_Hud, m_Fade);
            m_FadeQuad.Put(0, 0, .3f);
            m_FadeQuad.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            var volume = new GameObject("Film grade") { hideFlags = HideFlags.DontSave }.AddComponent<Volume>();
            volume.transform.SetParent(m_Stage.Root, false);
            volume.isGlobal = true;
            volume.priority = 100;
            volume.sharedProfile = m_Paint.Keep(ScriptableObject.CreateInstance<VolumeProfile>());
            m_Grade = volume.sharedProfile.Add<ColorAdjustments>();
            m_Grade.saturation.overrideState = m_Grade.postExposure.overrideState = m_Grade.contrast.overrideState = true;

            BuildCast();
            BuildSets();
            // The first picture of anybody can still have the wrong colours. Nobody sees these.
            foreach (float early in new[] { 3f, 14, 17, 40, 60, 78, 90 }) Draw(early);
        }

        public void Dispose()
        {
            foreach (var figure in m_Cast) if (figure is Person person) person.Release();
            RenderTexture.active = null;
            m_Stage.Dispose();
            m_Paint.Dispose();
            ShaderUtil.allowAsyncCompilation = m_AsyncShaders;
        }

        Place Set(string name, Vector3 origin, float yaw)
        {
            var place = new Place(m_Stage.Root, name, origin, yaw);
            m_Places.Add(place);
            return place;
        }

        // ---------------------------------------------------------------- one frame

        Act m_Act;
        float Talk(string who, float t)
        {
            foreach (var line in m_Act.lines)
                if (line.who == who && t >= line.s && t < line.e)
                    return line.mouth[Mathf.Clamp((int)((t - line.s) * Fps), 0, line.mouth.Length - 1)];
            return 0;
        }

        void Show(params Place[] places)
        {
            foreach (var place in m_Places) place.Shown = Array.IndexOf(places, place) >= 0;
        }

        void Fade(float amount, Color colour)
        {
            m_FadeQuad.Show(amount > .001f);
            colour.a = Mathf.Clamp01(amount);
            m_Fade.SetColor("_BaseColor", colour);
        }

        void Grade(float saturation = 6, float exposure = 0, float contrast = 6)
        {
            m_Grade.saturation.value = saturation;
            m_Grade.postExposure.value = exposure;
            m_Grade.contrast.value = contrast;
        }

        /// <summary>The sun, moved for a shot: the way its light travels.</summary>
        void Key(Vector3 way, float intensity, Color? colour = null)
        {
            m_Stage.Sun.transform.rotation = Quaternion.LookRotation(way);
            m_Stage.Sun.intensity = intensity;
            if (colour.HasValue) m_Stage.Sun.color = colour.Value;
        }

        void Aim(Place place, Vector3 from, Vector3 at, float fov, float roll = 0)
        {
            m_Stage.Aim(place.At(from.x, from.y, from.z), place.At(at.x, at.y, at.z), fov, roll);
            const float reach = .4f;
            m_Hud.localPosition = Vector3.forward * reach;
            m_Hud.localScale = Vector3.one * (reach * Mathf.Tan(fov * .5f * Mathf.Deg2Rad));
        }

        void Pose(float time)
        {
            m_Act = m_Acts[^1];
            foreach (var act in m_Acts)
                if (time >= act.start - .0005f && time < act.start + act.dur - .0005f) { m_Act = act; break; }
            float t = time - m_Act.start;
            foreach (var figure in m_Cast) figure.Hide();
            foreach (var prop in m_Loose) prop.Show(false);
            Fade(0, Color.black);
            Grade();
            switch (m_Act.id)
            {
                case "town": Town(t, m_Act.lines); break;
                case "campaign": Campaign(t, m_Act.lines); break;
                case "vote": Vote(t, m_Act.lines); break;
                case "cheat": Cheat(t, m_Act.lines); break;
                case "result": Result(t, m_Act.lines); break;
                case "takeover": Takeover(t, m_Act.lines); break;
                case "job": Job(t, m_Act.lines); break;
            }
            m_Paint.Flush();
        }

        void Draw(float time)
        {
            Pose(time);
            m_Stage.Camera.aspect = (float)Width / Height;
            m_Stage.Camera.targetTexture = m_Big;
            m_Stage.Camera.Render();
            Graphics.Blit(m_Big, m_Small);
        }

        // ---------------------------------------------------------------- output

        void Encode(string path, int from, int to)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var h264 = new H264EncoderAttributes { gopSize = Fps * 5, numConsecutiveBFrames = 2, profile = VideoEncodingProfile.H264High };
            var track = new VideoTrackEncoderAttributes(h264)
                { frameRate = new MediaRational(Fps), width = Width, height = Height, includeAlpha = false, targetBitRate = 5_000_000 };
            var frame = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            using (var encoder = new MediaEncoder(path, track))
                for (int i = from; i < to; i++)
                {
                    Draw(i / (float)Fps);
                    RenderTexture.active = m_Small;
                    frame.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
                    frame.Apply(false);
                    if (!encoder.AddFrame(frame)) throw new IOException($"The encoder refused frame {i}.");
                    if (i % 48 != 0) continue;
                    Debug.Log($"[intro] frame {i} of {to}");
                    if (!Application.isBatchMode && EditorUtility.DisplayCancelableProgressBar("Filming the intro", $"Frame {i} of {to}", (i - from) / (float)(to - from)))
                        break;
                }
            UnityEngine.Object.DestroyImmediate(frame);
        }

        void Sheet(string path, float[] times, int columns, int width, bool stamp)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            int height = width * 9 / 16, rows = (times.Length + columns - 1) / columns;
            var sheet = new Texture2D(width * columns, height * rows, TextureFormat.RGB24, false);
            var small = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var label = m_Paint.Text(m_Hud, "0", new(-1.7f, -.9f, .05f), .09f, 0xFFF45A, 0, TextAnchor.MiddleLeft);
            for (int i = 0; i < times.Length; i++)
            {
                label.gameObject.SetActive(stamp);
                label.text = times[i].ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
                Draw(Mathf.Round(times[i] * Fps) / Fps);
                var half = RenderTexture.GetTemporary(Width / 2, Height / 2, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(m_Small, half);
                Graphics.Blit(half, small);
                RenderTexture.ReleaseTemporary(half);
                RenderTexture.active = small;
                sheet.ReadPixels(new Rect(0, 0, width, height), i % columns * width, (rows - 1 - i / columns) * height);
            }
            File.WriteAllBytes(path, sheet.EncodeToJPG(90));
            UnityEngine.Object.DestroyImmediate(label.gameObject);
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(small);
            UnityEngine.Object.DestroyImmediate(sheet);
        }
    }
}
