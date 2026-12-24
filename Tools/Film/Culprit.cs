// The second player in the bystander shots. Copy into Assets/_Project/Scripts/Editor/ while filming; never commit it there.
// It only acts in a Multiplayer Play Mode virtual player, and reads one command at a time from Library/film-command.txt:
//   <number>|join|<code>        or        <number>|perform|<officer>|<metres>|<rage>
// It presses the emote and turns the view. Everything the officer does is the host's normal game.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ProteinUnderground.Gains;
using ProteinUnderground.Law;
using ProteinUnderground.Networking;
using ProteinUnderground.Player;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
static class Culprit
{
    const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly string s_Shared;
    static string s_Last = "";
    static double s_Next;

    static Culprit()
    {
        if (!Environment.GetCommandLineArgs().Contains("--virtual-project-clone")) return;
        // <project>/Library/VP/<id> -> <project>/Library
        s_Shared = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", ".."));
        Say("0 ready");
        EditorApplication.update += Poll;
    }

    static void Say(string text) => File.WriteAllText(Path.Combine(s_Shared, "film-answer.txt"), text);

    static async void Poll()
    {
        if (!Application.isPlaying || EditorApplication.timeSinceStartup < s_Next) return;
        s_Next = EditorApplication.timeSinceStartup + .2;
        var file = Path.Combine(s_Shared, "film-command.txt");
        if (!File.Exists(file)) return;
        var parts = File.ReadAllText(file).Trim().Split('|');
        if (parts.Length < 2 || parts[0] == s_Last) return;
        s_Last = parts[0];
        try
        {
            if (!Application.persistentDataPath.EndsWith("Protein Underground Film")) throw new Exception("wrong save folder");
            Say(parts[0] + " " + (parts[1] == "join" ? await Join(parts[2])
                : await Perform(parts[2], float.Parse(parts[3], System.Globalization.CultureInfo.InvariantCulture), parts[4] == "true")));
        }
        catch (Exception e) { Say(parts[0] + " ERROR " + e); }
    }

    static async Task<string> Join(string code)
    {
        // Its own sign-in, or it would be the same person as the host.
        typeof(LaunchOptions).GetField("s_Current", All).SetValue(null, new LaunchOptions(false, "", "Supplier", "culprit"));
        typeof(PlayerHeat).Assembly.GetType("ProteinUnderground.PlayerProfile").GetProperty("LocalName", All).SetValue(null, "Supplier");
        await SessionService.Instance.JoinAsync(code);
        for (int i = 0; i < 1500 && !FirstPersonController.Local; i++) await Task.Yield();
        return SessionService.Instance.Phase + " " + SessionService.Instance.Status + " player=" + (FirstPersonController.Local ? "yes" : "none");
    }

    static async Task<string> Perform(string cop, float at, bool rage)
    {
        var me = FirstPersonController.Local;
        var o = OfficerNpc.All.First(x => x.DisplayName == cop);
        PlayerMuscle.Local.RequestDevAnger(rage ? 100 : 0, true);
        float ready = Time.time + (rage ? 8 : 1), quit = Time.time + 40, done = quit;
        bool gave = false;
        while (Time.time < Mathf.Min(quit, done))
        {
            float gap = Vector3.ProjectOnPlane(o.transform.position - me.transform.position, Vector3.up).magnitude;
            if (!gave && Time.time > ready && gap <= at && o.Mode == OfficerMode.Patrol)
            {
                gave = true;
                done = Time.time + 9;
                typeof(FirstPersonController).GetMethod("PlayEmote", All).Invoke(me, new[] { Enum.ToObject(typeof(PlayerHeat).Assembly.GetType("ProteinUnderground.Player.FlexPose"), 5) });
            }
            if (!me.KnockedDown && gap < 14)
                me.FaceTowards(o.transform.position + Vector3.up * (o.Mode == OfficerMode.Down ? .35f : 1.35f), 1 - Mathf.Exp(-5 * Time.deltaTime));
            await Task.Yield();
        }
        return gave ? "finger given" : "no officer came";
    }
}
