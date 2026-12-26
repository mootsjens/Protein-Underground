using ProteinUnderground.Gains;
using ProteinUnderground.Sales;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// The development menu: F9 opens it, in the editor and development builds only. It tests anger (add some, calm
    /// down, or jump straight to losing control) and, for the host, gym workouts and inspections. Changes go through the host like everything else.
    /// </summary>
    public class DevMenu : MonoBehaviour
    {
        const float k_Width = 280f;

        static DevMenu s_Instance;
        bool m_Open;
        Vector2 m_Scroll;
        GUIStyle m_Title;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (!Debug.isDebugBuild || s_Instance != null)
                return;
            var go = new GameObject("DevMenu");
            DontDestroyOnLoad(go);
            s_Instance = go.AddComponent<DevMenu>();
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.f9Key.wasPressedThisFrame)
                return;
            if (m_Open)
                Close();
            else if (PanelState.TryOpen(this))
                m_Open = true;
        }

        void Close()
        {
            m_Open = false;
            PanelState.Close(this);
        }

        static void Send(StrangerNpc stranger, bool officer)
        {
            if (!stranger.ServerVisit(Law.PlayerHeat.Local, officer))
                PhoneController.Toast("NOBODY CAME", "Carry something banned, stand in the street, and wait until the last one is back.", true);
        }

        void OnDisable()
        {
            if (m_Open)
                Close();
        }

        void OnGUI()
        {
            if (!m_Open)
                return;
            m_Title ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 15 };
            // Longer than most screens by now, so it scrolls.
            GUILayout.BeginArea(new Rect(16f, 16f, k_Width + 48f, Mathf.Min(Screen.height - 32f, 1000f)), GUI.skin.box);
            m_Scroll = GUILayout.BeginScrollView(m_Scroll, false, false);
            GUILayout.Label("DEVELOPMENT MENU  (F9 to close)", m_Title);

            var muscle = PlayerMuscle.Local;
            if (muscle == null)
            {
                GUILayout.Label("Join a game first.");
                GUILayout.EndScrollView();
                GUILayout.EndArea();
                return;
            }

            GUILayout.Space(6f);
            GUILayout.Label("ANGER", m_Title);
            GUILayout.Label($"Anger: {muscle.Anger:0} / 100   ({muscle.AngerLevel})");
            GUILayout.Label(muscle.IsOutOfControl ? "LOST CONTROL" : muscle.IsShaking ? "Shaking" : "Steady");
            GUILayout.Label("Over 50: no delicate work.  Over 60: only angry buyers.\nOver 75: shaking, noticed faster.  100: lose control.");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+10"))
                muscle.RequestDevAnger(10f, false);
            if (GUILayout.Button("+25"))
                muscle.RequestDevAnger(25f, false);
            if (GUILayout.Button("+50"))
                muscle.RequestDevAnger(50f, false);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Set 55"))
                muscle.RequestDevAnger(55f, true);
            if (GUILayout.Button("Set 65"))
                muscle.RequestDevAnger(65f, true);
            if (GUILayout.Button("Set 80"))
                muscle.RequestDevAnger(80f, true);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Calm (0)"))
                muscle.RequestDevAnger(0f, true);
            if (GUILayout.Button("Lose control (100)"))
                muscle.RequestDevAnger(100f, true);
            GUILayout.EndHorizontal();

            var sales = SalesDirector.Instance;
            if (sales != null && sales.IsServer)
            {
                GUILayout.Space(6f);
                GUILayout.Label("GYMS (host)", m_Title);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Members train now"))
                    sales.ServerTestWorkouts();
                if (GUILayout.Button("Inspect gym now"))
                    sales.ServerTestInspection();
                GUILayout.EndHorizontal();
            }
            if (sales != null && sales.IsServer)
            {
                GUILayout.Space(6f);
                GUILayout.Label("SNITCHING (host)", m_Title);
                if (GUILayout.Button("Someone reports me now"))
                    sales.ServerTestFriendTip();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Passer-by films me"))
                    sales.ServerTestPhoto();
                if (GUILayout.Button("Bring a vegan"))
                    sales.ServerTestBeliever();
                GUILayout.EndHorizontal();
                var stranger = StrangerNpc.Instance;
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Undercover cop") && stranger != null)
                    Send(stranger, true);
                if (GUILayout.Button("Real stranger") && stranger != null)
                    Send(stranger, false);
                GUILayout.EndHorizontal();
            }
            if (sales != null && sales.IsServer)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Street chatter"))
                    sales.ServerTestChatter(false);
                if (GUILayout.Button("...about muscle"))
                    sales.ServerTestChatter(true);
                GUILayout.EndHorizontal();
                if (GUILayout.Button("Next deal reaction"))
                    sales.ServerTestReaction();
            }
            var progress = Progress.ProgressDirector.Instance;
            if (progress != null && progress.IsSpawned && progress.IsServer && GUILayout.Button("Rank-up moment (close this menu)"))
                progress.ServerTestRankUp();
            if (progress != null && progress.IsSpawned && progress.IsServer)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Next rank: reputation"))
                    progress.ServerDebugNextReputation();
                if (GUILayout.Button("Next rank: job"))
                    progress.ServerDebugNextJob();
                GUILayout.EndHorizontal();
            }
            var law = Law.HeatDirector.Instance;
            if (law != null && law.IsSpawned && law.IsServer)
            {
                GUILayout.Space(6f);
                GUILayout.Label("POLICE (host)", m_Title);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Chase me now"))
                    law.ServerDebugChase(Law.PlayerHeat.Local);
                if (GUILayout.Button("Heat 60"))
                    law.ServerDebugSetHeat(Law.HeatDirector.Instance.NetworkManager.LocalClientId, 60f);
                GUILayout.EndHorizontal();
                if (GUILayout.Button(law.DebugDogs > 0 ? "Police dogs: on" : "Police dogs: off"))
                    law.DebugDogs = law.DebugDogs > 0 ? 0 : Law.DogRules.MaxDogs;
                var clock = Economy.GameState.Instance;
                if (GUILayout.Button("Next yoga class") && clock != null)
                {
                    // A little before it starts, to see everybody walk in.
                    var skip = Law.YogaRules.NextStart(clock.Now) - Law.YogaRules.Walking / 24.0 - clock.Now;
                    if (skip > 0)
                        clock.AdvanceTime(skip);
                }
            }
            var crew = Runners.RunnerDirector.Instance;
            if (crew != null && crew.IsServer)
            {
                GUILayout.Space(6f);
                GUILayout.Label("DEALER (host)", m_Title);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("A customer offers now"))
                    crew.ServerDebugDealerOffer();
                if (GUILayout.Button("Customers buy now"))
                    crew.ServerDebugClientsDue();
                GUILayout.EndHorizontal();
            }

            var diner = Economy.DinerDirector.Instance;
            if (diner != null && diner.IsSpawned && diner.IsServer)
            {
                GUILayout.Space(6f);
                GUILayout.Label("MAIN STREET (host)", m_Title);
                if (GUILayout.Button(Economy.DinerRules.ExpectsInspector(diner.State, Economy.GameState.Instance.Now)
                        ? "Dot's inspector sits down now" : "Inspector books a table at Dot's"))
                    diner.ServerDebugInspector();
                if (Heist.HeistDirector.Instance != null && GUILayout.Button("Delivery at the depot tonight"))
                    Heist.HeistDirector.Instance.ServerDebugDelivery();
            }

            var heist = Heist.HeistDirector.Instance;
            var state = Economy.GameState.Instance;
            var days = Days.DayDirector.Instance;
            if (heist != null && heist.IsSpawned && heist.IsServer && state != null && days != null)
            {
                GUILayout.Space(6f);
                GUILayout.Label("EVIDENCE ROOM (host)", m_Title);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Full shelves now"))
                    heist.ServerDebugOpen();
                if (GUILayout.Button("Skip to curfew") && !days.IsCurfewNow)
                    state.AdvanceTime((days.CurfewHour - Days.DayRules.HourOfDay(state.Now)) / 24.0);
                GUILayout.EndHorizontal();
                GUILayout.Label("HARBOUR (host)", m_Title);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Captain texts, or boat docks"))
                    heist.ServerDebugBoat();
                GUILayout.EndHorizontal();
                var sewers = World.SewerDirector.Instance;
                if (sewers != null && sewers.IsSpawned)
                {
                    GUILayout.Label("SEWERS (host)", m_Title);
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Go down"))
                        sewers.ServerDebugGoDown(Law.PlayerHeat.Local);
                    if (GUILayout.Button("Open every grate"))
                        sewers.ServerDebugOpenAll();
                    if (GUILayout.Button("Flood now"))
                        sewers.ServerDebugFlood();
                    GUILayout.EndHorizontal();
                }
                var ministry = World.MinistryDirector.Instance;
                if (ministry != null && ministry.IsSpawned)
                {
                    GUILayout.Label("MINISTRY (host)", m_Title);
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Open, all jobs ready"))
                        ministry.ServerDebugReset();
                    if (GUILayout.Button("Have the key"))
                        ministry.ServerDebugKey();
                    if (GUILayout.Button("Go there"))
                        ministry.ServerDebugGo(Law.PlayerHeat.Local, World.Ministry.GatePoint, -90f);
                    GUILayout.EndHorizontal();
                }
                var march = World.LiberationDirector.Instance;
                if (march != null && march.IsSpawned)
                {
                    GUILayout.Label($"LIBERATION DAY (host): {World.LiberationDirector.Stage}", m_Title);
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Three goals done"))
                        march.ServerDebugGoals();
                    if (GUILayout.Button("It's noon on the day"))
                        march.ServerDebugBegin();
                    GUILayout.EndHorizontal();
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Everybody out"))
                        march.ServerDebugEverybody(Law.PlayerHeat.Local);
                    if (GUILayout.Button("Next officer"))
                        march.ServerDebugNextOfficer();
                    if (GUILayout.Button("Go to the table") && ministry != null)
                        ministry.ServerDebugGo(Law.PlayerHeat.Local, World.LiberationTable.Place + Vector3.back * 2.2f, 0f);
                    GUILayout.EndHorizontal();
                }
                GUILayout.BeginHorizontal();
                GUILayout.Label("My muscle:");
                foreach (var size in new[] { 0f, 50f, 100f, 150f })
                    if (GUILayout.Button($"{size:0}"))
                        muscle.ServerLoad(size, MuscleStage.Noodle);
                GUILayout.EndHorizontal();
                if (GUILayout.Button("Trained and fed for today"))
                    muscle.ServerLoad(muscle.Muscle, muscle.Stage, 16f, 16f);
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
