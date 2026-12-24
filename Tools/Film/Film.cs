// Films real gameplay for the trailer. Run inside the editor with:  unity command script run --file Tools/Film/Film.cs --entry Film.<Method>
// It stages a scene (clock, positions, muscle), presses the player's emote and turns the camera. Chase, tackle, fall and
// knockdown always come from the game. Needs com.unity.recorder (not in the manifest) and its own productName: see README.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using ProteinUnderground.Economy;
using ProteinUnderground.Gains;
using ProteinUnderground.Law;
using ProteinUnderground.Networking;
using ProteinUnderground.Player;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UIElements;

public static class Film
{
    const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static object Get(object o, string f) => o.GetType().GetField(f, All).GetValue(o);
    static void Set(object o, string f, object v) => o.GetType().GetField(f, All).SetValue(o, v);
    static object Net(object o, string f) { var n = Get(o, f); return n.GetType().GetProperty("Value").GetValue(n); }
    static Type Game(string name) => typeof(OfficerNpc).Assembly.GetType("ProteinUnderground." + name);
    static double ServerNow => Unity.Netcode.NetworkManager.Singleton.ServerTime.Time;
    static FirstPersonController Me => FirstPersonController.Local;

    /// Refuses to touch anything while the copy would share the real game's save.
    static void Guard()
    {
        if (!Application.persistentDataPath.EndsWith("Protein Underground Film"))
            throw new Exception("Wrong save folder: " + Application.persistentDataPath);
    }

    public static string Prepare()
    {
        Guard();
        Game("UI.IntroPlayer").GetProperty("Seen", All).SetValue(null, true);
        Game("Progress.StoryMission").GetProperty("Skipped", All).SetValue(null, true);
        PlayerPrefs.Save();
        return "ready " + Application.persistentDataPath;
    }

    public static async Task<string> Host()
    {
        Guard();
        Game("PlayerProfile").GetProperty("LocalName", All).SetValue(null, "Supplier");
        await SessionService.Instance.HostAsync();
        for (int i = 0; i < 1500 && (!Me || GameState.Instance == null || !GameState.Instance.IsSpawned); i++) await Task.Yield();
        return SessionService.Instance.Phase + " " + SessionService.Instance.Status + " player=" + (Me ? Me.transform.position.ToString() : "none");
    }

    public static string Info()
    {
        var b = new StringBuilder();
        b.AppendLine($"now={GameState.Instance.Now:F3} hour={GameState.Instance.Now % 1 * 24:F2} fps={1 / Time.smoothDeltaTime:F0} me={Me.transform.position} rot={Me.transform.eulerAngles.y:F0}");
        foreach (var o in OfficerNpc.All) b.AppendLine($"{o.DisplayName} {o.Mode} {o.transform.position} yaw={o.transform.eulerAngles.y:F0} wp={Get(o, "m_Waypoint")}");
        int near = UnityEngine.Object.FindObjectsByType<ProteinUnderground.World.ModularNpc>().Count(n => Vector3.Distance(n.transform.position, Me.transform.position) < 25);
        b.AppendLine($"people within 25 m: {near}");
        return b.ToString();
    }

    /// The join code and the cursor never belong in the picture. The rest of the HUD stays.
    static void CleanHud()
    {
        foreach (var d in UnityEngine.Object.FindObjectsByType<UIDocument>())
            foreach (var n in new[] { "hudCodeLabel", "hudPlayersLabel" })
            {
                var label = d.rootVisualElement?.Q(n);
                if (label != null) label.parent.style.visibility = Visibility.Hidden;
            }
        FirstPersonController.SetCursorLocked(true);
    }

    public static OfficerNpc Cop(string name) => OfficerNpc.All.First(o => o.DisplayName == name);

    /// A text message is on the screen.
    static bool PhoneBusy() => UnityEngine.Object.FindObjectsByType<UIDocument>().Any(d => d.rootVisualElement?.Q("notification") is { } n && n.resolvedStyle.display != DisplayStyle.None);

    static void Forget(OfficerNpc o) => ((System.Collections.IDictionary)Get(o, "m_Suspicion")).Clear();

    static void PlaceCop(OfficerNpc o, Vector3 at)
    {
        Forget(o);
        var agent = o.GetComponent<NavMeshAgent>();
        NavMesh.SamplePosition(at, out var hit, 4, NavMesh.AllAreas);
        agent.Warp(hit.position);
        o.transform.rotation = Quaternion.LookRotation(Vector3.forward);
        Set(o, "m_NextCoffee", Time.time + 60);
        agent.ResetPath();
    }

    /// Puts the player and an officer on their marks. Waypoint is the leg of his own route he walks next.
    public static string Stage(double hour, float px, float pz, float yaw, string cop, float ox, float oz, int waypoint, float muscle)
    {
        Guard();
        GameState.Instance.ServerLoad(hour / 24.0, 100, 0);
        PlayerHeat.Local.ServerSetHeat(0);
        HeatDirector.Instance.ServerDebugSetDistrictHeat(0);
        var pm = PlayerMuscle.Local;
        pm.RequestDevAnger(0, true);
        pm.ServerLoad(muscle, muscle >= 50);
        Bag();
        Me.TeleportTo(new Vector3(px, .1f, pz), yaw);
        var o = Cop(cop);
        PlaceCop(o, new Vector3(ox, 0, oz));
        Set(o, "m_Waypoint", waypoint);
        CleanHud();
        return Info();
    }

    // ---------------------------------------------------------------- recording

    static RecorderController Record(string file, float fps)
    {
        var all = ScriptableObject.CreateInstance<RecorderControllerSettings>();
        var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
        movie.name = "Film";
        movie.Enabled = true;
        movie.EncoderSettings = new CoreEncoderSettings { Codec = CoreEncoderSettings.OutputCodec.MP4, EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.Custom, TargetBitRate = 40, EncodingProfile = CoreEncoderSettings.H264EncodingProfile.High, GopSize = 30 };
        movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = 1920, OutputHeight = 1080 };
        movie.CaptureAudio = true;
        movie.OutputFile = Path.Combine(Directory.GetCurrentDirectory(), "Recordings", file);
        all.AddRecorderSettings(movie);
        all.SetRecordModeToManual();
        all.FrameRatePlayback = FrameRatePlayback.Constant;
        all.FrameRate = fps;
        all.CapFrameRate = true;
        var c = new RecorderController(all);
        c.PrepareRecording();
        if (!c.StartRecording()) throw new Exception("Recorder did not start");
        return c;
    }

    /// One take. The finger goes up when the officer is `at` metres away; then nobody touches anything but the view.
    public static async Task<string> Take(string file, string cop, float at, float after, bool rage, float fps, float aside)
    {
        Guard();
        var o = Cop(cop);
        var log = new StringBuilder();
        if (!rage) { var mark = o.transform.position; await Quiet(12.5); PlaceCop(o, mark); Set(o, "m_Waypoint", 1); }
        if (rage)
        {
            // Officers notice a raging player by themselves. Keep this one down the street until the ROID RAGE message is gone.
            var start = o.transform.position;
            PlaceCop(o, new Vector3(start.x, 0, -48));
            PlayerMuscle.Local.RequestDevAnger(100, true);
            for (float t = Time.time + 8; Time.time < t;) await Task.Yield();
            await Quiet(11);
            PlaceCop(o, new Vector3(start.x, 0, Me.transform.position.z - at - 3));
        }
        float quit = Time.time + 45;
        float Gap() => Vector3.ProjectOnPlane(o.transform.position - Me.transform.position, Vector3.up).magnitude;
        // The rage message needs a few seconds to leave the screen.
        float ready = Time.time;
        while ((Gap() > at + 1.75f || Time.time < ready || PhoneBusy()) && Time.time < quit) { Forget(o); await Task.Yield(); }
        if (Time.time >= quit) return "Officer never came close: " + Gap();

        CleanHud();
        var c = Record(file, fps);
        while (!c.IsRecording()) await Task.Yield();
        float t0 = Time.time; double s0 = ServerNow; float r0 = Time.realtimeSinceStartup; float t1 = t0, r1 = r0; double s1 = s0, drift = 0; int f1 = 0;
        void Note(string what) => log.AppendLine($"{Time.time - t0:F2}s {what} (gap {Gap():F1} m)");
        bool gave = false, fell = false; string mode = "", tackle = ""; float end = t0 + 16; float worst = 0;
        while (Time.time < end)
        {
            // The recorder's own start costs one long frame. Count from half a second in.
            if (Time.time - t0 < .5f) { t1 = Time.time; s1 = ServerNow; r1 = Time.realtimeSinceStartup; f1 = Time.frameCount; }
            else { worst = Mathf.Max(worst, Time.unscaledDeltaTime); drift = Math.Max(drift, Math.Abs(ServerNow - s1 - (Time.time - t1))); }
            if (!gave) Forget(o); // the finger sets him off, not the muscles he would notice a moment sooner
            if (!gave && Time.time - t0 > 1f && Gap() <= at)
            {
                gave = true;
                Me.GetType().GetMethod("PlayEmote", All).Invoke(Me, new[] { Enum.ToObject(Game("Player.FlexPose"), 5) });
                Note("FINGER");
            }
            var m = o.Mode.ToString(); var k = Net(o, "m_Tackle").ToString();
            if (m != mode) Note("officer " + (mode = m));
            if (k != tackle) Note("tackle " + (tackle = k));
            if (Me.KnockedDown && !fell) { fell = true; Note("PLAYER FALLS"); end = Time.time + after; }
            if (o.Mode == OfficerMode.Down && !fell) { fell = true; Note("OFFICER DOWN"); end = Time.time + after; }
            // A person's eyes follow him, a little late.
            if (!Me.KnockedDown)
            {
                // Slightly past him, so his face and the raised hand both have room. In the air he is lower, and the eyes go with him.
                bool down = o.Mode == OfficerMode.Down;
                var to = Quaternion.Euler(0, down ? aside + 7 : o.Tackling ? aside * .6f : aside, 0) * (o.transform.position - Me.transform.position);
                Me.FaceTowards(Me.transform.position + to + Vector3.up * (down ? .35f : o.Tackling ? .95f : 1.35f), 1 - Mathf.Exp((o.Tackling ? -10 : -5) * Time.deltaTime));
            }
            await Task.Yield();
        }
        Note("CUT");
        log.AppendLine($"clock check: game {Time.time - t1:F3}s, server {ServerNow - s1:F3}s, real {Time.realtimeSinceStartup - r1:F3}s, frames {Time.frameCount - f1}, longest frame {worst * 1000:F0} ms, largest server/game difference {drift * 1000:F0} ms");
        c.StopRecording();
        File.WriteAllText(Path.Combine("Recordings", file + ".txt"), log.ToString());
        return log.ToString();
    }

    // ---------------------------------------------------------------- the same thing, seen by a second player

    public static string Code() => SessionService.Instance.JoinCode;

    /// Run in the host: his player stands at (cx, cz) and films the other one at (px, pz). Culprit.cs performs in the other game.
    public static async Task<string> TakeOutside(string file, string cop, float px, float pz, float cx, float cz, float at, float muscle, float after, float fps)
    {
        Guard();
        var o = Cop(cop);
        var other = PlayerHeat.All.First(p => p != PlayerHeat.Local);
        bool rage = muscle > 100;
        GameState.Instance.ServerLoad(11 / 24.0, 100, 0);
        HeatDirector.Instance.ServerDebugSetDistrictHeat(0);
        PlayerHeat.Local.ServerSetHeat(0);
        other.ServerSetHeat(0);
        PlaceCop(o, new Vector3(-2, 0, -48));
        Set(o, "m_Waypoint", 1);
        other.GetComponent<PlayerMuscle>().ServerLoad(muscle, muscle >= 50);
        other.TeleportRpc(new Vector3(px, .1f, pz), 180);
        PlayerMuscle.Local.ServerLoad(0, false);
        var mid = new Vector3(px, 1.1f, pz - 1.6f);
        Me.TeleportTo(new Vector3(cx, .1f, cz), Quaternion.LookRotation(Vector3.ProjectOnPlane(mid - new Vector3(cx, 0, cz), Vector3.up)).eulerAngles.y);
        for (float t = Time.time + (rage ? 10 : 3); Time.time < t;) await Task.Yield();
        PlaceCop(o, new Vector3(px, 0, pz - at - 3));
        float Gap() => Vector3.ProjectOnPlane(o.transform.position - other.transform.position, Vector3.up).magnitude;
        bool Finger() => Net(other.GetComponent<PlayerIdentity>(), "m_Pose").ToString() == "FlipOff";
        while (Gap() > at + 2.2f) { Forget(o); Me.FaceTowards(mid, 1); await Task.Yield(); }

        CleanHud();
        var log = new StringBuilder();
        var c = Record(file, fps);
        while (!c.IsRecording()) await Task.Yield();
        float t0 = Time.time, t1 = t0, worst = 0; double s1 = ServerNow, drift = 0;
        void Note(string what) => log.AppendLine($"{Time.time - t0:F2}s {what} (gap {Gap():F1} m)");
        bool gave = false, fell = false; string mode = "", tackle = ""; float end = t0 + 14;
        while (Time.time < end)
        {
            if (Time.time - t0 < .5f) { t1 = Time.time; s1 = ServerNow; }
            else { worst = Mathf.Max(worst, Time.unscaledDeltaTime); drift = Math.Max(drift, Math.Abs(ServerNow - s1 - (Time.time - t1))); }
            if (!gave && Finger()) { gave = true; Note("FINGER"); }
            if (!gave) Forget(o);
            var m = o.Mode.ToString(); var k = Net(o, "m_Tackle").ToString();
            if (m != mode) Note("officer " + (mode = m));
            if (k != tackle) Note("tackle " + (tackle = k));
            if (!fell && other.GetComponent<FirstPersonController>().KnockedDown) { fell = true; Note("PLAYER FALLS"); end = Time.time + after; }
            if (!fell && o.Mode == OfficerMode.Down) { fell = true; Note("OFFICER DOWN"); end = Time.time + after; }
            // A bystander looks between the two of them, then down at whoever is on the ground.
            var look = Vector3.Lerp(other.transform.position, o.transform.position, Mathf.Clamp(2 / Mathf.Max(Gap(), .1f), .25f, .5f)) + Vector3.up * (fell ? .8f : 1.15f);
            if (o.Mode == OfficerMode.Down) look = o.transform.position + Vector3.up * .75f; // looking right at him also shows the OOF
            Me.FaceTowards(look, 1 - Mathf.Exp(-3.5f * Time.deltaTime));
            await Task.Yield();
        }
        Note("CUT");
        log.AppendLine($"clock check after 0.5 s: longest frame {worst * 1000:F0} ms, largest server/game difference {drift * 1000:F0} ms");
        c.StopRecording();
        File.WriteAllText(Path.Combine("Recordings", file + ".txt"), log.ToString());
        return log.ToString();
    }

    // ---------------------------------------------------------------- an extra camera in the host's own game

    /// Films the host's player from outside, in his own running game: every position is exact. The game hides your own body from
    /// your own eyes, so it is drawn the way the garage mirror draws it. `hud` false hides every panel.
    sealed class Outside : IDisposable
    {
        public readonly Camera Cam;
        readonly Camera m_Eyes;
        readonly AudioListener m_Ears;
        readonly List<UIDocument> m_Hidden = new();
        readonly bool m_Body;
        public Action BeforeDraw;

        public Outside(float fov, bool hud = false, bool body = true)
        {
            m_Body = body;
            m_Eyes = (Camera)Get(Me, "m_Camera");
            m_Ears = m_Eyes.GetComponentInChildren<AudioListener>(true) ?? Me.GetComponentInChildren<AudioListener>(true);
            var go = new GameObject("Film camera");
            Cam = go.AddComponent<Camera>();
            Cam.CopyFrom(m_Eyes);
            var data = m_Eyes.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (data) EditorUtility.CopySerialized(data, go.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>());
            Cam.fieldOfView = fov;
            Cam.nearClipPlane = .08f;
            m_Eyes.enabled = false;
            m_Eyes.tag = "Untagged";
            go.tag = "MainCamera";
            if (m_Ears) { m_Ears.enabled = false; go.AddComponent<AudioListener>(); }
            if (!hud)
                foreach (var d in UnityEngine.Object.FindObjectsByType<UIDocument>())
                    if (d.rootVisualElement != null) { d.rootVisualElement.style.opacity = 0; m_Hidden.Add(d); }
            Application.onBeforeRender += Draw;
        }

        void Draw()
        {
            BeforeDraw?.Invoke();
            var model = Me ? Me.GetComponent<PlayerIdentity>().Model() : null;
            if (m_Body && model && model.gameObject.activeSelf) Mirror(model, true);
        }

        static void Mirror(object model, bool on) => model.GetType().GetMethod("ShowInMirror", All).Invoke(model, new object[] { on });

        public void Look(Vector3 from, Vector3 at) => Cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));

        public void Dispose()
        {
            Application.onBeforeRender -= Draw;
            foreach (var d in m_Hidden) if (d && d.rootVisualElement != null) d.rootVisualElement.style.opacity = StyleKeyword.Null;
            if (m_Eyes) { m_Eyes.enabled = true; m_Eyes.tag = "MainCamera"; }
            if (m_Ears) m_Ears.enabled = true;
            var model = Me ? Me.GetComponent<PlayerIdentity>().Model() : null;
            if (model) Mirror(model, false);
            UnityEngine.Object.Destroy(Cam.gameObject);
        }
    }

    static CharacterModel Model(this PlayerIdentity p) => (CharacterModel)typeof(PlayerIdentity).GetProperty("Model", All).GetValue(p);
    static object Call(object o, string method, params object[] args) => o.GetType().GetMethod(method, All).Invoke(o, args);
    static void Emote(int pose) => Call(Me, "PlayEmote", Enum.ToObject(Game("Player.FlexPose"), pose));
    static float Flat(Vector3 a, Vector3 b) => Vector3.ProjectOnPlane(a - b, Vector3.up).magnitude;
    static async Task Wait(float seconds, Action each = null) { for (float t = Time.time + seconds; Time.time < t;) { each?.Invoke(); await Task.Yield(); } }

    /// Records while `step` (called every frame with the time in the clip) says so.
    static async Task<string> Roll(string file, float max, Func<float, Action<string>, bool> step)
    {
        FirstPersonController.SetCursorLocked(true);
        var log = new StringBuilder();
        var c = Record(file, 60);
        while (!c.IsRecording()) await Task.Yield();
        float t0 = Time.time, worst = 0;
        void Note(string what) => log.AppendLine($"{Time.time - t0:F2}s {what}");
        try
        {
            while (Time.time - t0 < max)
            {
                if (Time.time - t0 > .5f) worst = Mathf.Max(worst, Time.unscaledDeltaTime);
                if (!step(Time.time - t0, Note)) break;
                await Task.Yield();
            }
            Note($"CUT (longest frame {worst * 1000:F0} ms)");
        }
        finally { c.StopRecording(); Settle(); File.WriteAllText(Path.Combine("Recordings", file + ".txt"), log.ToString()); }
        return log.ToString();
    }

    /// 1B and 10B: side-on. The finger goes up when the officer is `at` metres away; side is the x the camera stands at.
    public static async Task<string> Side(string file, float px, float pz, float side, float fov, float at, bool rage, float after)
    {
        Guard();
        const string cop = "Officer Kale";
        var o = Cop(cop);
        Stage(11, px, pz, 180, cop, px, -48, 1, rage ? 150 : 0);
        await Wait(1);
        if (rage) { PlayerMuscle.Local.RequestDevAnger(100, true); await Wait(5); }
        await Quiet(12);
        PlaceCop(o, new Vector3(px, 0, pz - at - 4.5f));
        Set(o, "m_Waypoint", 1);
        using var film = new Outside(fov);
        var model = Me.GetComponent<PlayerIdentity>().Model();
        float Gap() => Flat(o.transform.position, Me.transform.position);
        Vector3 aim = default; float back = 0; bool first = true;
        void Frame()
        {
            // Both of them in the picture, closer as they get closer.
            float gap = Mathf.Min(Gap(), at + 1);
            var want = Vector3.Lerp(Me.transform.position, o.transform.position, gap < .1f ? .5f : gap / 2 / Mathf.Max(Gap(), .1f));
            float far = Mathf.Max(4.5f, (gap + 1.7f) / (2 * Mathf.Tan(fov * Mathf.Deg2Rad / 2) * 16 / 9f));
            float s = first ? 1 : 1 - Mathf.Exp(-6 * Time.deltaTime);
            first = false;
            aim = Vector3.Lerp(aim, want, s); back = Mathf.Lerp(back, far, s);
            float y = Mathf.Lerp(1.5f, 1.6f, (back - 4.5f) / 2);
            film.Look(new Vector3(px + side * back, y, aim.z), new Vector3(px, y, aim.z));
        }
        while (Gap() > at + 1.6f) { Forget(o); Me.FaceTowards(o.transform.position + Vector3.up * 1.5f, 1); Frame(); await Task.Yield(); }
        bool gave = false, fell = false; string mode = "", tackle = ""; float end = 14, closest = 99;
        return await Roll(file, 14, (t, Note) =>
        {
            if (!gave) Forget(o);
            if (!gave && t > 1f && Gap() <= at) { gave = true; Emote(5); Note($"FINGER gap {Gap():F1}"); }
            var m = o.Mode.ToString(); var k = Net(o, "m_Tackle").ToString();
            if (m != mode) Note($"officer {mode = m} gap {Gap():F2}");
            if (k != tackle) Note($"tackle {tackle = k} gap {Gap():F2}");
            if (!fell && (Me.KnockedDown || o.Mode == OfficerMode.Down)) { fell = true; Note($"DOWN, closest before {closest:F2}"); end = t + after; }
            if (!fell) closest = Mathf.Min(closest, Gap());
            if (!Me.KnockedDown) Me.FaceTowards(o.transform.position + Vector3.up * 1.5f, 1 - Mathf.Exp(-6 * Time.deltaTime));
            Frame();
            return t < end;
        });
    }

    /// 6F and 6G: he runs away, turns round, and steps aside `react` seconds after the officer has thrown himself. Outside: from the side.
    public static async Task<string> Dodge(string file, bool seen, float px, float pz, float gap, float run, float react, float step, float after, float dist, float fov)
    {
        Calm(11, 0);
        var stand = new Vector3(px, .1f, pz);
        NoSnitches(px, pz);
        Me.TeleportTo(stand, 0);
        Bag(("eggs", 2));
        typeof(FirstPersonController).GetProperty("HeldSlot", All).SetValue(Me, -1);
        var o = Cop("Officer Kale");
        OfficersAway(stand, o);
        Set(o, "m_WiseUntil", Time.time + 60);
        PlaceCop(o, stand + Vector3.back * 30);
        await Wait(3, () => { Forget(o); Turn(Me.transform.position + Vector3.forward * 8 + Vector3.up * 1.5f, 20); });
        CleanHud();
        while (PhoneBusy()) await Task.Yield();
        await Quiet(7);
        Chase(o, stand + Vector3.back * gap);
        o.transform.rotation = Quaternion.identity;
        var w = UnityEngine.InputSystem.Key.W; var d = UnityEngine.InputSystem.Key.D; var fast = UnityEngine.InputSystem.Key.LeftShift;
        var watch = Watch(o);
        float leapt = -1, down = -1, end = 12, closest = 99; string tackle = "None"; bool first = true;
        Vector3 aim = default; float back = dist;
        Outside rig = seen ? new Outside(fov) : null;
        void Frame()
        {
            if (rig == null) return;
            // Between the two of them, and with him once he has flown past.
            var want = Vector3.Lerp(Me.transform.position, o.transform.position, down >= 0 ? .65f : leapt >= 0 ? .5f : .3f);
            float far = Mathf.Max(dist, (Flat(o.transform.position, Me.transform.position) + 3.4f) / (2 * Mathf.Tan(fov * Mathf.Deg2Rad / 2) * 16 / 9f));
            float s = first ? 1 : 1 - Mathf.Exp(-7 * Time.deltaTime);
            aim = Vector3.Lerp(aim, want, s); back = Mathf.Lerp(back, far, s);
            first = false;
            rig.Look(new Vector3(px + back, 1.6f, aim.z + back * .2f), new Vector3(px, 1.33f, aim.z));
        }
        try
        {
            return await Roll(file, 12, (t, Note) =>
            {
                var k = Net(o, "m_Tackle").ToString();
                if (k != tackle)
                {
                    tackle = k; Note($"tackle {k} gap {Flat(o.transform.position, Me.transform.position):F2}");
                    if (k == "Lunge" && leapt < 0) leapt = t;
                    if (k == "Stumble" && down < 0) { down = t; end = t + after; Note($"MISSED, closest {closest:F2}"); }
                    if (down < 0 && (k == "Landed" || k == "Rebuffed")) end = t + 1;
                }
                if (leapt >= 0 && down < 0) closest = Mathf.Min(closest, Flat(o.transform.position, Me.transform.position));
                bool aside = leapt >= 0 && t >= leapt + react && t < leapt + react + step;
                if (t < run) { Keys(w, fast); Turn(Me.transform.position + Vector3.forward * 8 + Vector3.up * 1.5f, 8); }
                else
                {
                    if (aside) Keys(d, fast); else Keys();
                    var to = o.transform.position + Vector3.up * (down >= 0 ? .3f : leapt >= 0 ? .95f : 1.35f);
                    float left = Vector3.Angle(Vector3.ProjectOnPlane(to - Me.transform.position, Vector3.up), Me.transform.forward);
                    // Round by the right at first; later a head can only follow him so fast.
                    if (leapt < 0 && left > 100) Turn(Me.transform.position + Quaternion.Euler(0, 80, 0) * Me.transform.forward * 5 + Vector3.up * 1.5f, 11);
                    else Turn(to, leapt < 0 ? 10 : t < leapt + react ? 9 : 17);
                }
                watch(Note);
                Frame();
                return t < end;
            });
        }
        finally { Keys(); rig?.Dispose(); }
    }

    public static string Boards()
    {
        var b = new StringBuilder();
        var list = ProteinUnderground.World.PropagandaDisplay.Billboards;
        foreach (var d in UnityEngine.Object.FindObjectsByType<ProteinUnderground.World.PropagandaDisplay>())
            b.AppendLine($"{list.ToList().IndexOf(d)} {d.name} {d.transform.position} fwd={d.transform.forward} centre={d.GetType().GetProperty("ScreenCentre", All).GetValue(d)} parent={d.transform.parent?.name}");
        return b.ToString();
    }

    /// One frame of the game view, for finding camera positions.
    public static async Task<string> Peek(string file, float x, float y, float z, float tx, float ty, float tz, float fov)
    {
        using var film = new Outside(fov);
        film.Look(new Vector3(x, y, z), new Vector3(tx, ty, tz));
        for (int i = 0; i < 4; i++) await Task.Yield();
        ScreenCapture.CaptureScreenshot("Recordings/" + file + ".png");
        for (int i = 0; i < 4; i++) await Task.Yield();
        return "ok";
    }

    /// Changes the evening's programme, so this film is on in a few seconds. Returns the server time at which it starts.
    static double OnTelevision(string film, double soonest)
    {
        var tv = Resources.FindObjectsOfTypeAll<ProteinUnderground.World.PropagandaBroadcast>().First(p => p.gameObject.scene.IsValid());
        var films = (UnityEngine.Video.VideoClip[])Get(tv, "m_Films");
        var lengths = (double[])Get(tv, "m_Lengths");
        int index = Array.FindIndex(films, f => f.name == film); double now = ServerNow;
        for (double late = soonest; late < soonest + 20; late += .4) for (int seed = 1; seed < 3000; seed++)
        {
            var schedule = new ProteinUnderground.Regime.BroadcastSchedule(lengths, 14, seed);
            var slot = schedule.SlotAt(now + late);
            if (slot.Film != index || slot.At > .5) continue;
            var net = Get(GameState.Instance, "m_ProgrammeSeed");
            net.GetType().GetProperty("Value").SetValue(net, seed);
            return now + late - slot.At;
        }
        throw new Exception("no programme found");
    }

    /// Shot 2. The camera moves from one point to another while the film runs from `from` to `to` seconds.
    public static async Task<string> Television(string file, string film, float from, float to, float x0, float y0, float z0, float x1, float y1, float z1, float fov)
    {
        Guard();
        GameState.Instance.ServerLoad(11.0 / 24, 100, 0);
        HeatDirector.Instance.ServerDebugSetDistrictHeat(0);
        PlayerHeat.Local.ServerSetHeat(0);
        PlayerMuscle.Local.ServerLoad(0, false);
        Me.TeleportTo(new Vector3(x0, .1f, z0 - 4), 0);
        using var rig = new Outside(fov, false, false);
        Vector3 a = new(x0, y0, z0), b = new(x1, y1, z1), tv = new(0, 5.6f, 25);
        rig.Look(a, tv);
        double starts = OnTelevision(film, Math.Max(3, 7 - from));
        while (ServerNow < starts + from) await Task.Yield();
        return await Roll(file, to - from, (t, Note) =>
        {
            float k = Mathf.SmoothStep(0, 1, t / (to - from));
            rig.Look(Vector3.Lerp(a, b, k), tv);
            if (t == 0) Note($"film at {ServerNow - starts:F2}, on air {ProteinUnderground.World.PropagandaBroadcast.OnAir}");
            return true;
        });
    }

    public static string TvState()
    {
        var tv = Resources.FindObjectsOfTypeAll<ProteinUnderground.World.PropagandaBroadcast>().First(p => p.gameObject.scene.IsValid());
        var p = (UnityEngine.Video.VideoPlayer)Get(tv, "m_Player");
        return $"showing={Get(tv, "m_Showing")} started={Get(tv, "m_Started")} broken={Get(tv, "m_Broken")} nearest={Get(tv, "m_Nearest")} clip={p.clip} prepared={p.isPrepared} playing={p.isPlaying} time={p.time} frame={p.frame} enabled={tv.enabled} listener={Get(tv, "m_Listener")} films={string.Join(",", ((UnityEngine.Video.VideoClip[])Get(tv, "m_Films")).Select(f => f.name))}";
    }

    public static async Task<string> TvTest()
    {
        Me.TeleportTo(new Vector3(1, .1f, 8), 0);
        var b = new StringBuilder();
        using var rig = new Outside(50, false, false);
        rig.Look(new Vector3(1, 1.7f, 9), new Vector3(0, 5.6f, 25));
        double s = OnTelevision("1_gary", 1);
        while (ServerNow < s + 5) { await Wait(1); b.Append($"[{ServerNow - s:F1} {TvState()}] "); }
        return b.ToString();
    }

    /// Holds these keys down, as if on the keyboard. None lets go.
    static void Keys(params UnityEngine.InputSystem.Key[] down) =>
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current, new UnityEngine.InputSystem.LowLevel.KeyboardState(down));

    static async Task Press(UnityEngine.InputSystem.Key key) { Keys(key); await Task.Yield(); await Task.Yield(); await Task.Yield(); Keys(); }

    public static async Task<string> KeyTest()
    {
        var a = Me.transform.position;
        for (float t = Time.time + 1; Time.time < t;) { Keys(UnityEngine.InputSystem.Key.W, UnityEngine.InputSystem.Key.LeftShift); await Task.Yield(); }
        Keys();
        return $"{a} -> {Me.transform.position} blocked={FirstPersonController.InputBlocked} bg={UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior} editor={UnityEngine.InputSystem.InputSystem.settings.editorInputBehaviorInPlayMode} focused={Application.isFocused}";
    }

    static void OfficersAway(Vector3 from, params OfficerNpc[] except)
    {
        foreach (var o in OfficerNpc.All)
            if (o.Mode == OfficerMode.Patrol && !except.Contains(o) )
                PlaceCop(o, from.z > 0 ? new Vector3(-2, 0, -48) : new Vector3(-2, 0, 58));
    }

    /// Shot 11. Billboard 1 on Main Street, in the pause between two Ministry films, while it says STAY WEAK. STAY COMPLIANT.
    public static async Task<string> Poster(string file, bool outside, float px, float pz, float cx, float cy, float cz, float fov)
    {
        Guard();
        var regime = ProteinUnderground.Regime.RegimeDirector.Instance;
        var board = ProteinUnderground.World.PropagandaDisplay.Billboards[1];
        var posters = Get(regime, "m_CrewPosters");
        posters.GetType().GetProperty("Value").SetValue(posters, Convert.ChangeType(0, posters.GetType().GetProperty("Value").PropertyType));
        await Quiet(11.5);
        double hour = 10.5;
        string Slogan(double h) { GameState.Instance.ServerLoad(h / 24, 200, 0); return regime.SloganFor(board.Slot); }
        while (hour < 13 && Slogan(hour).StartsWith("STAY WEAK")) hour += 1 / 60.0;
        while (hour < 13 && !Slogan(hour).StartsWith("STAY WEAK")) hour += 1 / 60.0;
        HeatDirector.Instance.ServerDebugSetDistrictHeat(0);
        PlayerHeat.Local.ServerSetHeat(0);
        PlayerMuscle.Local.ServerLoad(0, false);
        var stand = new Vector3(px, .1f, pz);
        OfficersAway(stand);
        var high = board.transform.position + Vector3.up * 3.7f;
        Me.TeleportTo(stand, Quaternion.LookRotation(Vector3.ProjectOnPlane(high - stand, Vector3.up)).eulerAngles.y);
        CleanHud();
        Outside rig = outside ? new Outside(fov) : null;
        try
        {
            void Aim(float s) { Me.FaceTowards(Vector3.Lerp(board.transform.position + Vector3.up * 2.6f, high, s), 1); rig?.Look(new Vector3(cx, cy, cz), new Vector3(-5.4f, 2.5f, -11.6f)); }
            await Wait(2.2f, () => Aim(1));
            bool pasted = false; string shown = "";
            return await Roll(file, 6.5f, (t, Note) =>
            {
                Aim(1);
                if (board.Shown != shown) Note("board: " + (shown = board.Shown).Replace('\n', ' '));
                if (!pasted && t > 2.4f) { pasted = true; if (outside) board.Interact(); else _ = Press(UnityEngine.InputSystem.Key.E); Note("paste"); }
                if (t < .05f) Note("prompt: " + ProteinUnderground.Interaction.PlayerInteractor.CurrentPrompt.Replace('\n', ' '));
                return true;
            });
        }
        finally { rig?.Dispose(); }
    }

    /// Changes the evening's programme so that no film starts for this long: the billboards show their slogans.
    static async Task Quiet(double seconds) { for (float t = Time.time + 40; Time.time < t && !NothingOnTelevision(seconds, false);) await Wait(.4f); }

    static bool NothingOnTelevision(double seconds, bool must = true)
    {
        var tv = Resources.FindObjectsOfTypeAll<ProteinUnderground.World.PropagandaBroadcast>().First(p => p.gameObject.scene.IsValid());
        double now = ServerNow;
        for (int seed = 1; seed < (must ? 100000 : 1500); seed++)
        {
            var schedule = new ProteinUnderground.Regime.BroadcastSchedule((double[])Get(tv, "m_Lengths"), 14, seed);
            bool quiet = true;
            for (double t = 0; t <= seconds && quiet; t += .5) quiet = schedule.SlotAt(now + t).Film < 0;
            if (!quiet) continue;
            var net = Get(GameState.Instance, "m_ProgrammeSeed");
            net.GetType().GetProperty("Value").SetValue(net, seed);
            return true;
        }
        if (must) throw new Exception("no quiet programme found");
        return false;
    }

    // ---------------------------------------------------------------- customers, snitches and officers with moustaches

    static int Product(string id)
    {
        var c = GameState.Instance.Catalog;
        for (int i = 0; i < c.Count; i++) if (c.Get(i) != null && c.Get(i).Id == id) return i;
        throw new Exception("no product " + id);
    }

    /// Fills the backpack and takes the first thing in the hand.
    static void Bag(params (string id, int n)[] goods)
    {
        var bag = InventoryContainer.LocalBackpack;
        var slots = bag.Snapshot();
        for (int i = 0; i < slots.Length; i++) slots[i] = i < goods.Length ? ItemStack.Create(Product(goods[i].id), goods[i].n, GameState.Instance.Now + 5) : ItemStack.Empty;
        bag.ServerApply(slots);
        typeof(FirstPersonController).GetProperty("HeldSlot", All).SetValue(Me, goods.Length > 0 ? 0 : -1);
    }

    /// Between takes: nobody is after you, nobody is searching you, and you are not in a cell.
    static void Settle()
    {
        ((System.Collections.IList)Get(HeatDirector.Instance, "m_Searches")).Clear();
        var me = PlayerHeat.Local;
        if (me.IsHidden) Call(me, "ServerHide", -1);
        if (me.IsJailed) Call(me, "ServerRelease");
        else if (me.IsBusy) Call(me, "ServerEndSearch");
        foreach (var o in OfficerNpc.All)
        {
            if (o.Mode == OfficerMode.Chase) Call(o, "StopChase");
            if (o.Mode == OfficerMode.Search) Call(o, "ServerEndSearch", false);
            Forget(o);
        }
        me.ServerSetHeat(0);
        var heist = ProteinUnderground.Heist.HeistDirector.Instance;
        if (heist) { var crates = Get(heist, "m_Crates"); crates.GetType().GetMethod("Clear").Invoke(crates, null); ((System.Collections.IDictionary)Get(heist, "m_Contents")).Clear(); }
    }

    static void Calm(double hour, float muscle)
    {
        Guard();
        Settle();
        GameState.Instance.ServerLoad(hour / 24, 100, 0);
        HeatDirector.Instance.ServerDebugSetDistrictHeat(0);
        PlayerHeat.Local.ServerSetHeat(0);
        PlayerMuscle.Local.RequestDevAnger(0, true);
        PlayerMuscle.Local.ServerLoad(muscle, muscle >= 50);
        foreach (var o in OfficerNpc.All) Forget(o);
    }

    static ProteinUnderground.Sales.CitizenNpc Citizen(int index) => ProteinUnderground.Sales.CitizenNpc.All.First(c => c && c.CitizenIndex == index);
    static object Panel() => Resources.FindObjectsOfTypeAll(Game("UI.OfferPanel")).First(p => ((Component)p).gameObject.scene.IsValid());
    static bool HandoverOpen(out object view) { view = Get(Panel(), "m_Handover"); return (bool)view.GetType().GetProperty("IsOpen").GetValue(view); }
    static void Turn(Vector3 at, float speed) => Me.FaceTowards(at, 1 - Mathf.Exp(-speed * Time.deltaTime));

    /// Shot 3. The whole sale through the game's own panels. `last` is the reaction the game must not repeat, to steer which one comes.
    public static async Task<string> Sale(string file, int citizen, string mood, float px, float pz, float yaw, float seconds, int seed)
    {
        Calm(11, 0);
        NoSnitches(px, pz);
        var stand = new Vector3(px, .1f, pz);
        Me.TeleportTo(stand, yaw);
        OfficersAway(stand);
        Bag(("eggs", 3), ("whey", 2));
        await Wait(.5f);
        var npc = Citizen(citizen);
        var spot = stand + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 1.9f;
        // They may be indoors. They come out again by themselves.
        float patience = Time.time + 40;
        while (!(bool)Call(npc, "ServerDebugBring", spot, stand)) { if (Time.time > patience) return "not free: " + npc.OfferName; await Wait(.5f); }
        CleanHud();
        var body = npc.GetComponent<ProteinUnderground.World.ModularNpc>();
        var sales = ProteinUnderground.Sales.SalesDirector.Instance;
        for (float t = Time.time + 3.5f; Time.time < t;) { Turn(npc.transform.position + Vector3.up * 1.35f, 20); Call(npc, "ServerPause", stand, 6f); await Task.Yield(); }
        int step = 0; float next = .7f; string seen = "";
        return await Roll(file, seconds, (t, Note) =>
        {
            Turn(npc.transform.position + Vector3.up * 1.35f, 5);
            Call(npc, "ServerPause", stand, 6f);
            if (t >= next && step == 0) { step++; next = t + 1.1f; Note("prompt: " + ProteinUnderground.Interaction.PlayerInteractor.CurrentPrompt.Replace('\n', ' ')); npc.Interact(); Set(Panel(), "m_Product", Product("eggs")); Set(Panel(), "m_Amount", 1); Call(Panel(), "Rebuild"); }
            else if (t >= next && step == 1) { step++; next = t + .9f; Call(Panel(), "Send"); Note("offer sent"); }
            else if (t >= next && step == 2 && HandoverOpen(out var view))
            {
                // The game draws a reaction at random. Take the draw that gives this one.
                step++;
                for (; seed < 5000; seed++)
                {
                    UnityEngine.Random.InitState(seed);
                    if (UnityEngine.Random.value < .3f) break;
                }
                UnityEngine.Random.InitState(seed);
                Note("seed " + seed);
                Set(sales, "m_LastMood", Enum.Parse(Game("Sales.DealMood"), mood == "Sniff" ? "Stash" : "Sniff"));
                Call(view, "GiveFrom", 0, 1); Note("eggs handed over");
            }
            var now = Get(body, "mood").ToString();
            if (now != seen) Note("reaction " + (seen = now) + " \"" + Get(body, "moodLine") + "\"");
            return true;
        });
    }
    static void NoSnitches(float x, float z)
    {
        var sales = ProteinUnderground.Sales.SalesDirector.Instance;
        ((System.Collections.IDictionary)Get(sales, "m_LastOfferAt")).Clear();
        foreach (var c in ProteinUnderground.Sales.CitizenNpc.All)
            if (c && c.AlwaysSnitches) { var far = z > 0 ? new Vector3(-2, 0, -48) : new Vector3(-30, 0, 30); Call(c, "ServerDebugBring", far, far); ((UnityEngine.AI.NavMeshAgent)Get(c, "m_Agent")).ResetPath(); Call(c, "ServerPause", far, 40f); }
    }

    /// Shot 4. The player walks along with whey in the hand and turns round: a true believer has noticed, all by themselves.
    public static async Task<string> Snitch(string file, float px, float pz, float yaw, float gap, float turnAt, float seconds)
    {
        Calm(11, 0);
        var stand = new Vector3(px, .1f, pz);
        NoSnitches(px, pz);
        Me.TeleportTo(stand, yaw);
        OfficersAway(stand);
        Bag(("eggs", 2));
        typeof(FirstPersonController).GetProperty("HeldSlot", All).SetValue(Me, -1);
        var ahead = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        foreach (var memo in new[] { "m_NextTipAt", "m_NextLook" }) ((System.Collections.IDictionary)Get(ProteinUnderground.Sales.SalesDirector.Instance, memo)).Clear();
        await Wait(4, () => Turn(Me.transform.position + ahead * 8 + Vector3.up * 1.5f, 20));
        Bag(("whey", 2), ("eggs", 2));
        CleanHud();
        var npc = Citizen(16);
        bool brought = false, turned = false; string prompt = "", shot = "";
        return await Roll(file, seconds, (t, Note) =>
        {
            var behind = Me.transform.position - ahead * gap;
            if (!brought && t > turnAt - .2f) { brought = true; Note("brought " + Call(npc, "ServerDebugBring", behind, Me.transform.position)); }
            if (t < turnAt) { Keys(UnityEngine.InputSystem.Key.W); Turn(Me.transform.position + ahead * 8 + Vector3.up * 1.5f, 8); }
            else
            {
                if (!turned) { turned = true; Keys(); Note("turns round"); }
                // The way round is decided by a first nudge to the right.
                var to = npc.transform.position + Vector3.up * 1.45f;
                float left = Vector3.Angle(Vector3.ProjectOnPlane(to - Me.transform.position, Vector3.up), Me.transform.forward);
                Turn(left > 100 ? Me.transform.position + Quaternion.Euler(0, 80, 0) * Me.transform.forward * 5 + Vector3.up * 1.5f : to, left > 100 ? 11 : 10);
            }
            var now = "filming " + Net(npc, "m_FilmTarget");
            if (now != shot) Note(shot = now);
            var said = ProteinUnderground.Interaction.PlayerInteractor.CurrentPrompt.Replace('\n', ' ');
            if (said != prompt) Note("prompt: " + (prompt = said));
            return true;
        });
    }

    /// Shot 5. The dev menu's undercover visit, drawn again until he has the moustache and this opening line.
    public static async Task<string> Undercover(string file, float px, float pz, float yaw, string line, string gotcha, float read, float after)
    {
        Calm(11, 0);
        var stand = new Vector3(px, .1f, pz);
        NoSnitches(px, pz);
        Me.TeleportTo(stand, yaw);
        OfficersAway(stand);
        Bag(("eggs", 2));
        var s = ProteinUnderground.Sales.StrangerNpc.Instance;
        var home = OfficerNpc.All.First(o => (bool)Get(o, "m_Undercover"));
        for (float t = Time.time + 15; Time.time < t && home.Mode != OfficerMode.OffDuty;) await Task.Yield();
        home.GetComponent<NavMeshAgent>().Warp((Vector3)Get(home, "m_Station"));
        await Wait(1);
        bool found = false;
        for (int i = 0; i < 400 && !found; i++)
        {
            if (!(bool)Call(s, "ServerVisit", PlayerHeat.Local, true)) return $"no visit: {s.Phase} undercover {OfficerNpc.All.Count(o => (bool)Get(o, "m_Undercover"))}";
            // With a moustache, out of a door up the street, so that he walks straight at the camera.
            found = s.Visit.Clues.HasFlag(Clue.Moustache)
                && Vector3.Angle((Vector3)Get(s, "m_StepFrom") - stand, Quaternion.Euler(0, yaw, 0) * Vector3.forward) < 25;
            if (!found) Call(s, "ServerGone");
            if (i % 10 == 9) await Task.Yield();
        }
        // The face and the lines follow from one drawn number. Draw on until they are the wanted ones: grey hair, no hat and
        // round glasses, because the black false moustache shows best on him.
        if (found)
        {
            var visit = s.Visit; found = false;
            for (int seed = UnityEngine.Random.Range(1, 1000000), i = 0; i < 400000 && !found; i++, seed++)
            {
                if (!UndercoverLines.Opening(seed, visit.Clues).Contains(line) || !UndercoverLines.Gotcha(seed).Contains(gotcha)) continue;
                var look = ProteinUnderground.Sales.StrangerNpc.Look(seed, visit.Clues, out _);
                if (look.hat.ToString() != "None" || look.glasses.ToString() != "RoundGlasses" || look.hairColour.b < .6f || look.hair.ToString() == "Bald" || look.skin.ToString() == "Espresso") continue;
                visit.Seed = seed; found = true;
            }
            var net = Get(s, "m_Visit");
            net.GetType().GetProperty("Value").SetValue(net, visit);
        }
        if (!found) return "line not drawn";
        for (float t = Time.time + 60; Time.time < t && Flat(s.transform.position, Me.transform.position) > 6.5f;) { Turn(s.transform.position + Vector3.up * 1.3f, 4); await Task.Yield(); }
        CleanHud();
        int step = 0; float next = 99, end = 25; string phase = "";
        var view = Get(Panel(), "m_Stranger");
        return await Roll(file, 25, (t, Note) =>
        {
            if (s.Phase.ToString() != phase) { Note("stranger " + (phase = s.Phase.ToString())); if (phase == "Waiting" && step == 0) next = t + .9f; }
            if (s.Phase != ProteinUnderground.Sales.StrangerPhase.Away && !(bool)view.GetType().GetProperty("IsOpen").GetValue(view)) Turn(s.transform.position + Vector3.up * 1.4f, 5);
            if (t >= next && step == 0) { step++; next = t + read; Note("talk"); s.Interact(); }
            else if (t >= next && step == 1) { step++; next = t + .8f; Note("sell"); Call(view, "Sell"); }
            else if (t >= next && step == 2 && HandoverOpen(out var h)) { step++; Call(h, "GiveFrom", 0, 5); Note("handed over"); end = t + after; }
            var cop = OfficerNpc.All.First(o => (bool)Get(o, "m_Undercover"));
            if (step == 3 && s.Phase == ProteinUnderground.Sales.StrangerPhase.Away) Turn(cop.transform.position + Vector3.up * 1.3f, 5);
            return t < end;
        });
    }

    public static string Hideouts()
    {
        var b = new StringBuilder();
        var pond = Resources.FindObjectsOfTypeAll<ProteinUnderground.World.WillowPond>().First(p => p.gameObject.scene.IsValid());
        b.AppendLine($"pond {pond.transform.position} yaw {pond.transform.eulerAngles.y}");
        foreach (var h in HidingSpot.All) b.AppendLine($"{h.Id} {h.Kind} {h.transform.position} yaw {h.Yaw} exit {h.Exit}");
        for (int d = 0; d < 7; d++) foreach (int s in new[] { 9, 10, 11, 12, 13, 15, 16, 17, 18 }) if (YogaRules.IsOn(d + (s + .4) / 24)) b.Append($"day {d} at {s}; ");
        return b.ToString();
    }

    /// The clock only, for test frames.
    public static string Clock(double days) { Guard(); GameState.Instance.ServerLoad(days, 100, 0); return Info(); }

    // ---------------------------------------------------------------- chases

    /// The dev menu's "chase me now", with this officer from this spot.
    static void Chase(OfficerNpc o, Vector3 from) { PlaceCop(o, from); Call(o, "ServerDebugChase", PlayerHeat.Local); }

    static Action<Action<string>> Watch(OfficerNpc o)
    {
        string mode = "";
        return note =>
        {
            var now = $"{o.Mode} {Net(o, "m_Tackle")} {((bool)Net(o, "m_WritingUp") ? "writing" : "")} {(o.LookingForPlayer ? "looking" : "")} hidden={PlayerHeat.Local.Hiding}";
            if (now != mode) note($"{o.DisplayName}: {mode = now} gap {Flat(o.transform.position, Me.transform.position):F1}");
        };
    }

    /// Shot 6A. Eggs on the road; he has to write them up.
    public static async Task<string> Eggs(string file, float px, float pz, float yaw, float gap, float throwAt, float aim, float seconds)
    {
        Calm(11, 0);
        var stand = new Vector3(px, .1f, pz);
        NoSnitches(px, pz);
        var ahead = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        Me.TeleportTo(stand, yaw);
        var o = Cop("Officer Kale");
        OfficersAway(stand, o);
        Set(o, "m_WiseUntil", 0f);
        PlaceCop(o, stand + ahead * 45);
        Bag(("eggs", 4));
        await Wait(3.5f, () => Forget(o));
        CleanHud();
        Chase(o, stand + ahead * (gap + 7));
        var watch = Watch(o);
        bool thrown = false; float walk = 0;
        while (Flat(o.transform.position, Me.transform.position) > gap) { Turn(o.transform.position + Vector3.up * 1.3f, 15); await Task.Yield(); }
        return await Roll(file, seconds, (t, Note) =>
        {
            float d = Flat(o.transform.position, Me.transform.position);
            bool writing = (bool)Net(o, "m_WritingUp");
            if (!thrown && d < throwAt + 2) Turn(Me.transform.position + ahead * aim, 14); else Turn(o.transform.position + Vector3.up * (writing ? .9f : 1.3f), 7);
            if (!thrown && d < throwAt) { thrown = true; Note("throws"); _ = Press(UnityEngine.InputSystem.Key.G); }
            if (writing) { if (walk == 0) walk = t + .3f; if (t > walk) Keys(d > 2.5f ? new[] { UnityEngine.InputSystem.Key.W } : new UnityEngine.InputSystem.Key[0]); }
            watch(Note);
            return true;
        });
    }

    /// Shot 6B. In a compost bin while he looks for you right outside.
    public static async Task<string> Bin(string file, int bin, float ox, float oz, float seconds)
    {
        Calm(11, 0);
        var spot = HidingSpot.Find(bin);
        NoSnitches(spot.Exit.x, spot.Exit.z);
        Me.TeleportTo(spot.Exit, spot.Yaw);
        Bag(("eggs", 2));
        var o = Cop("Officer Kale");
        OfficersAway(spot.Exit, o);
        PlaceCop(o, new Vector3(ox, 0, oz));
        await Wait(1, () => Forget(o));
        HeatDirector.Instance.RequestHide(bin);
        await Wait(3, () => Forget(o));
        CleanHud();
        Chase(o, new Vector3(ox, 0, oz));
        var watch = Watch(o);
        return await Roll(file, seconds, (t, Note) => { Turn(o.transform.position + Vector3.up * 1.4f, 3.5f); watch(Note); return true; });
    }

    /// Shot 6C. Under the duck. He was last seen at (ax, az) on the bank.
    public static async Task<string> Duck(string file, float dx, float dz, float ax, float az, float ox, float oz, float cx, float cy, float cz, float tx, float ty, float tz, float fov, float wait, float seconds)
    {
        Calm(35 + 24, 0); // Wednesday 11:00: no rain
        var bank = new Vector3(ax, .1f, az);
        Me.TeleportTo(bank, 90);
        Bag();
        var o = Cop("Officer Quinoa");
        OfficersAway(new Vector3(0, 0, 1), o);
        PlaceCop(o, new Vector3(ox, 0, oz));
        await Wait(1, () => Forget(o));
        using var rig = new Outside(fov);
        rig.Look(new Vector3(cx, cy, cz), new Vector3(tx, ty, tz));
        var show = Me.GetType().GetMethod("ShowDecoy", All);
        rig.BeforeDraw = () => show.Invoke(Me, new object[] { PlayerHeat.Local.Hiding == HideKind.Pond }); // what every other player sees
        Chase(o, new Vector3(ox, 0, oz));
        Me.TeleportTo(new Vector3(dx, .1f, dz), 90);
        var watch = Watch(o);
        try
        {
            await Wait(wait, () => Keys(UnityEngine.InputSystem.Key.LeftCtrl));
            return await Roll(file, seconds, (t, Note) => { Keys(UnityEngine.InputSystem.Key.LeftCtrl); watch(Note); return true; });
        }
        finally { Keys(); }
    }

    /// Shot 6D. In the Mandatory Mindfulness class, in step, while he looks for you.
    public static async Task<string> Yoga(string file, int mat, int pose, float ox, float oz, float sx, float sz, float lead, float cx, float cy, float cz, float tx, float ty, float tz, float fov, float seconds)
    {
        Calm(48 + 10.3, 0); // Wednesday, class from 10 to 11
        var spot = HidingSpot.Find(mat);
        Me.TeleportTo(spot.Exit, 270);
        Bag();
        var o = Cop("Officer Quinoa");
        OfficersAway(new Vector3(0, 0, 1), o);
        PlaceCop(o, new Vector3(ox, 0, oz));
        await Wait(1.5f, () => Forget(o));
        var law = HeatDirector.Instance;
        law.RequestHide(mat);
        await Wait(.5f);
        if (PlayerHeat.Local.Hiding != HideKind.Yoga) return "not on the mat: " + PlayerHeat.Local.Hiding;
        using var rig = new Outside(fov);
        rig.Look(new Vector3(cx, cy, cz), new Vector3(tx, ty, tz));
        long posed = HeatDirector.YogaBeat;
        void Pose() { if (HeatDirector.YogaBeat != posed && HideRules.SincePose(ServerNow) > .25f) { posed = HeatDirector.YogaBeat; law.RequestPose(); } }
        while (HideRules.PoseOf(HeatDirector.YogaBeat + 1) != pose || HideRules.PoseSeconds - HideRules.SincePose(ServerNow) > lead) { Pose(); Forget(o); await Task.Yield(); }
        Chase(o, new Vector3(ox, 0, oz));
        Set(o, "m_LastSeen", new Vector3(sx, .05f, sz)); // lost sight of you a step from the mat, not on it
        while (HideRules.PoseOf(HeatDirector.YogaBeat) != pose && HideRules.PoseSeconds - HideRules.SincePose(ServerNow) > .4f) { Pose(); await Task.Yield(); }
        var watch = Watch(o);
        return await Roll(file, seconds, (t, Note) => { Pose(); watch(Note); return true; });
    }

    /// Shot 6C, the whole joke: a wanted player stands in the pond at (px, pz), goes under, and the duck swims off. He finds only ducks.
    public static async Task<string> BecomeDuck(string file, float px, float pz, float swimYaw, float ox, float oz, float cx, float cy, float cz, float tx, float ty, float tz, float fov, float under, float swim, float seconds)
    {
        Calm(35 + 24, 0); // Wednesday 11:00: no rain
        var spot = new Vector3(px, .1f, pz);
        Me.TeleportTo(spot, swimYaw);
        Bag();
        var o = Cop("Officer Quinoa");
        OfficersAway(new Vector3(0, 0, 1), o);
        PlaceCop(o, new Vector3(ox, 0, oz));
        await Wait(1.5f, () => Forget(o));
        using var rig = new Outside(fov);
        rig.Look(new Vector3(cx, cy, cz), new Vector3(tx, ty, tz));
        var show = Me.GetType().GetMethod("ShowDecoy", All);
        rig.BeforeDraw = () => show.Invoke(Me, new object[] { PlayerHeat.Local.Hiding == HideKind.Pond });
        var watch = Watch(o);
        bool on = false, gone = false;
        try
        {
            return await Roll(file, seconds, (t, Note) =>
            {
                if (!on && t > .15f) { on = true; Chase(o, new Vector3(ox, 0, oz)); }
                if (!on) Forget(o);
                if (t > under) Keys(t < under + swim ? new[] { UnityEngine.InputSystem.Key.LeftCtrl, UnityEngine.InputSystem.Key.W } : new[] { UnityEngine.InputSystem.Key.LeftCtrl });
                if (!gone && t > under + swim) { gone = true; Note($"duck at {Me.transform.position}"); }
                watch(Note);
                return true;
            });
        }
        finally { Keys(); }
    }

    /// Shot 6E. Sprint, look back at the two behind you, look ahead again.
    public static async Task<string> Run(string file, float px, float pz, float yaw, float gap, float back, float look, float seconds)
    {
        Calm(11, 0);
        var stand = new Vector3(px, .1f, pz);
        NoSnitches(px, pz);
        var ahead = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var right = Quaternion.Euler(0, yaw, 0) * Vector3.right;
        Me.TeleportTo(stand, yaw);
        Bag(("eggs", 4));
        var a = Cop("Officer Kale"); var b = Cop("Officer Quinoa");
        OfficersAway(stand, a, b);
        foreach (var o in new[] { a, b }) { Set(o, "m_WiseUntil", Time.time + 60); PlaceCop(o, stand - ahead * 30); }
        await Wait(3.5f, () => { Forget(a); Forget(b); });
        CleanHud();
        Chase(a, stand - ahead * gap - right * 1.6f);
        Chase(b, stand - ahead * (gap + .3f) + right * 1.6f);
        var w1 = Watch(a); var w2 = Watch(b);
        var go = UnityEngine.InputSystem.Key.W; var fast = UnityEngine.InputSystem.Key.LeftShift; var s = UnityEngine.InputSystem.Key.S;
        try
        {
            return await Roll(file, seconds, (t, Note) =>
            {
                bool behind = t > back && t < back + look;
                Turn(Me.transform.position + (behind ? -ahead : ahead) * 8 + Vector3.up * 1.2f, 12);
                // Running on while looking over the shoulder: which key is "onwards" depends on where the eyes are.
                float dot = Vector3.Dot(Me.transform.forward, ahead), side = Vector3.Dot(Me.transform.right, ahead);
                var key = Mathf.Abs(dot) > .7f ? (dot > 0 ? go : s) : side > 0 ? UnityEngine.InputSystem.Key.D : UnityEngine.InputSystem.Key.A;
                Keys(key, fast);
                w1(Note); w2(Note);
                return true;
            });
        }
        finally { Keys(); }
    }

    public static string Rooms()
    {
        var b = new StringBuilder();
        for (int i = 0; i < 6; i++) { var a = ProteinUnderground.Base.FurnitureDirector.Instance.GetArea(i); if (a != null) b.AppendLine($"{i} {a.Name} room {a.Room} doors {string.Join(" ", a.Doors.Select(d => d.ToString()))}"); }
        foreach (var c in UnityEngine.Object.FindObjectsByType<InventoryContainer>()) if (c.Kind != ContainerKind.Backpack) b.AppendLine($"{c.name} {c.Kind} {c.transform.position}");
        foreach (var m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>().Where(x => x.GetType().Name == "GarageMirror")) b.AppendLine($"mirror {m.transform.position} yaw {m.transform.eulerAngles.y}");
        b.AppendLine("home " + ProteinUnderground.Base.FurnitureDirector.Instance.HomeCentre);
        return b.ToString();
    }

    // ---------------------------------------------------------------- the raid, the mirror

    /// Shot 7. Minister Thyme inspects the lock-up while the player does the pose he asks for. seen: from a corner, with the HUD on.
    public static async Task<string> Raid(string file, bool seen, float px, float pz, float cx, float cy, float cz, float tx, float ty, float tz, float fov, float muscle, float from, float seconds)
    {
        Calm(11, muscle);
        var raid = ProteinUnderground.Raids.RaidDirector.Instance;
        if (raid.Phase != ProteinUnderground.Raids.RaidPhase.None) Call(raid, "ServerReset");
        Me.TeleportTo(new Vector3(px, .1f, pz), 270);
        Bag();
        await Wait(1);
        for (int i = 0; i < 50 && (raid.Phase == ProteinUnderground.Raids.RaidPhase.None || raid.Place != 0); i++) { Call(raid, "ServerReset"); raid.ServerStartRaid(); }
        if (raid.Place != 0) return "raid went to " + raid.PlaceName;
        void Net2(string n, object v) { var f = Get(raid, n); f.GetType().GetProperty("Value").SetValue(f, v); }
        Net2("m_Pattern", 4); // double biceps, lat spread, archer
        Net2("m_PhaseEndsAt", ServerNow + 5);
        var thyme = ((Transform[])Get(UnityEngine.Object.FindFirstObjectByType<ProteinUnderground.Raids.RaidSquad>(), "m_Members"))[0];
        await Wait(4.8f, () => Turn(new Vector3(8.4f, 1.5f, -15), 6));
        while (raid.Phase != ProteinUnderground.Raids.RaidPhase.Search || raid.SecondsLeft > raid.Settings.SearchSeconds - from) await Task.Yield();
        CleanHud();
        Outside rig = null;
        int posed = -1, answers = -1;
        try
        {
            if (seen) { rig = new Outside(fov, true); rig.Look(new Vector3(cx, cy, cz), new Vector3(tx, ty, tz)); }
            return await Roll(file, seconds, (t, Note) =>
            {
                Turn(thyme.position + Vector3.up * 1.5f, 5);
                if (raid.Phase == ProteinUnderground.Raids.RaidPhase.Search && raid.Stage != posed && t > 1.2f && raid.Stage < 3)
                {
                    posed = raid.Stage;
                    var pose = Call(raid, "RequestedPose", posed);
                    Note($"check {posed + 1}: poses {pose}");
                    Call(Me, "PlayEmote", pose);
                }
                if (raid.Answers != answers) Note("answers " + (answers = raid.Answers));
                return true;
            });
        }
        finally { rig?.Dispose(); }
    }

    /// Shot 9. The mirror in the lock-up, always from the same spot.
    public static async Task<string> Mirror(string file, float muscle, float dist, float pitchTo, float seconds)
    {
        Calm(11, muscle);
        Me.TeleportTo(new Vector3(15.9f, .1f, -6.54f + dist), 180);
        OfficersAway(new Vector3(15.9f, 0, -5));
        Bag();
        typeof(FirstPersonController).GetProperty("HeldSlot", All).SetValue(Me, -1);
        Call(Me.GetComponent<PlayerIdentity>(), "SetPose", Enum.ToObject(Game("Player.FlexPose"), 0));
        var mirror = UnityEngine.Object.FindObjectsByType<MonoBehaviour>().First(x => x.GetType().Name == "GarageMirror" && x.transform.position.z > -10);
        var at = mirror.transform.position; at.y = pitchTo;
        await Wait(3.5f, () => Turn(at, 20));
        CleanHud();
        var screens = UnityEngine.Object.FindObjectsByType<UnityEngine.UIElements.UIDocument>().Where(d => d.rootVisualElement != null).ToArray();
        foreach (var d in screens) d.rootVisualElement.style.opacity = 0;
        bool posed = false;
        try {
        return await Roll(file, seconds, (t, Note) =>
        {
            Turn(at, 20);
            if (!posed && t > .6f) { posed = true; Call(mirror, "Interact"); Note($"pose at muscle {muscle}"); }
            return true;
        });
        } finally { foreach (var d in screens) d.rootVisualElement.style.opacity = 1; }
    }

    /// Shot 8. Two full crates, out through the quiet door, at curfew. The way is walked with the real keys.
    public static async Task<string> Heist(string file, bool seen, float x0, float z0, float x1, float z1, float lx, float lz, float cx, float cy, float cz, float tx, float ty, float tz, float fov, float muscle, float full, float seconds)
    {
        Calm(23, muscle);
        var heist = ProteinUnderground.Heist.HeistDirector.Instance;
        for (int i = 0; i < 4; i++) { heist.RequestPutDown(); await Wait(.1f); }
        Bag();
        await Wait(.5f, () => { foreach (var o in OfficerNpc.All) Forget(o); });
        heist.ServerDebugOpen();
        // Out of earshot, all of them: a groan carries 45 m. Nobody in the room is made to look away.
        foreach (var o in OfficerNpc.All) if (o.Mode != OfficerMode.OffDuty) PlaceCop(o, new Vector3(-2 + UnityEngine.Random.Range(-2f, 2f), 0, -48));
        void Quiet() { foreach (var o in OfficerNpc.All) { if (o.Mode == OfficerMode.Chase) Call(o, "StopChase"); Forget(o); } }
        Me.TeleportTo(new Vector3(-51.2f, .1f, 36), 90);
        await Wait(.6f, Quiet);
        heist.RequestDoor(ProteinUnderground.Heist.HeistDoorKind.Quiet);
        ulong me = Me.OwnerClientId;
        var log = "";
        for (int c = 0; c < 2; c++) { heist.RequestEmptyCrate(); await Wait(.3f, Quiet); }
        log += $"crates {Call(heist, "CratesHeldBy", me)}";
        float limit = 24 + .56f * muscle;
        for (int turn = 0; turn < 60 && (float)Call(heist, "KgHeldBy", me) < limit * full; turn++)
        {
            int spot = turn % 12;
            var p = ProteinUnderground.Heist.EvidenceRoom.SpotPoint(spot);
            Me.TeleportTo(new Vector3(Mathf.Clamp(p.x, -54.6f, -50.5f), .1f, Mathf.Clamp(p.z, 34.4f, 41.7f)), 90);
            await Wait(.12f, Quiet);
            heist.RequestGrab(spot);
            await Wait(.1f, Quiet);
        }
        log += $" kg {Call(heist, "KgHeldBy", me)} of {limit} pace {Call(heist, "PaceOf", me)}";
        Me.TeleportTo(new Vector3(x0, .1f, z0), Quaternion.LookRotation(new Vector3(x1 - x0, 0, z1 - z0)).eulerAngles.y);
        var goal = new Vector3(x1, .1f, z1); var last = new Vector3(lx, .1f, lz);
        void Aim() { var to = Flat(Me.transform.position, goal) > .5f ? goal : last; Turn(to + (to - Me.transform.position).normalized * 3 + Vector3.up * 1.1f, 5); }
        await Wait(3.5f, () => { Quiet(); Aim(); });
        CleanHud();
        Outside rig = null;
        try
        {
            if (seen) { rig = new Outside(fov); rig.Look(new Vector3(cx, cy, cz), new Vector3(tx, ty, tz)); }
            Set(heist, "m_NextGroan", Time.time + 1.2f);
            bool first = true;
            return await Roll(file, seconds, (t, Note) =>
            {
                if (first) { first = false; Note(log); }
                Quiet();
                if (Flat(Me.transform.position, goal) < .5f) goal = last;
                Turn(goal + (goal - Me.transform.position).normalized * 3 + Vector3.up * 1.1f, 3);
                Keys(UnityEngine.InputSystem.Key.W);
                return true;
            });
        }
        finally { Keys(); rig?.Dispose(); }
    }

    /// Shot 9 again: the double biceps emote from the front, close. Everything the same but the muscle: spot, camera, clock, passers-by sent off.
    public static async Task<string> Grow(string file, float muscle, float px, float pz, float yaw, float dist, float eye, float look, float fov, float poseAt, float seconds)
    {
        Calm(11, muscle);
        var stand = new Vector3(px, .1f, pz);
        NoSnitches(px, pz);
        Me.TeleportTo(stand, yaw);
        Bag();
        typeof(FirstPersonController).GetProperty("HeldSlot", All).SetValue(Me, -1);
        OfficersAway(stand);
        Call(Me.GetComponent<PlayerIdentity>(), "SetPose", Enum.ToObject(Game("Player.FlexPose"), 0));
        var ahead = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        await Wait(3, () => Turn(Me.transform.position + ahead * 8 + Vector3.up * 1.6f, 20));
        GameState.Instance.ServerLoad(11 / 24.0, 100, 0); // the same light in every size
        using var rig = new Outside(fov);
        var from = new Vector3(px, Me.transform.position.y, pz);
        rig.Look(from + ahead * dist + Vector3.up * eye, from + Vector3.up * look);
        await Wait(.5f);
        bool posed = false;
        return await Roll(file, seconds, (t, Note) =>
        {
            if (!posed && t >= poseAt) { posed = true; Emote(1); Note($"pose at muscle {muscle}, stands {Me.transform.position}"); }
            return true;
        });
    }
}
