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
        if (rage)
        {
            // Officers notice a raging player by themselves. Keep this one down the street until the ROID RAGE message is gone.
            var start = o.transform.position;
            PlaceCop(o, new Vector3(start.x, 0, -48));
            PlayerMuscle.Local.RequestDevAnger(100, true);
            for (float t = Time.time + 8; Time.time < t;) await Task.Yield();
            PlaceCop(o, new Vector3(start.x, 0, Me.transform.position.z - at - 3));
        }
        float quit = Time.time + 45;
        float Gap() => Vector3.ProjectOnPlane(o.transform.position - Me.transform.position, Vector3.up).magnitude;
        // The rage message needs a few seconds to leave the screen.
        float ready = Time.time;
        while ((Gap() > at + 1.6f || Time.time < ready) && Time.time < quit) { if (rage) Forget(o); await Task.Yield(); }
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
            if (rage && !gave) Forget(o); // the finger sets him off, not the muscles he would notice a moment sooner
            if (!gave && Time.time - t0 > .9f && Gap() <= at)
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
                // Slightly past him, so his face and the raised hand both have room.
                var to = Quaternion.Euler(0, o.Mode == OfficerMode.Down ? aside + 7 : aside, 0) * (o.transform.position - Me.transform.position);
                Me.FaceTowards(Me.transform.position + to + Vector3.up * (o.Mode == OfficerMode.Down ? .35f : 1.35f), 1 - Mathf.Exp(-5 * Time.deltaTime));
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
}
