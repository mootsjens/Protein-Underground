using System;
using System.Threading;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProteinUnderground.Networking
{
    public enum SessionPhase
    {
        Idle,
        Busy,
        InSession,
    }

    /// <summary>
    /// Signs the player in anonymously and hosts, joins or leaves a co-op game by join code.
    /// The Multiplayer Services default network handler starts and stops the NetworkManager
    /// (host or client) over Relay, so nothing else may call StartHost or StartClient. The one exception is
    /// <see cref="StartOffline"/>, when the online services don't answer: there is no session then, so no handler owns the
    /// NetworkManager. Solo play is hosting alone.
    /// </summary>
    public class SessionService : MonoBehaviour
    {
        public const int MaxPlayers = 4;
        const float k_StopSeconds = 5f;
        /// <summary>How long closing the window waits for the online service to hear that we left.</summary>
        const float k_QuitSeconds = 3f;

        // Why the last game ended: shown on the menu of the freshly loaded scene.
        static string s_LeaveReason = string.Empty;
        // The online game broke down after its world had started: the freshly loaded scene hosts on this PC, with this save (null: a new game).
        static bool s_HostOffline;
        static Days.SaveData s_OfflineLoad;
        // Signing in goes on after a game has gone ahead without it, and can't be asked for twice at once.
        static Task s_SignIn;

        /// <summary>Development builds only: what the online services pretend to do, and how long a new game waits for them.</summary>
        public static TestServices Services { get; set; } = LaunchOptions.Current.Services;
        public static float Patience { get; set; } = LaunchOptions.Current.Patience;

        public static SessionService Instance { get; private set; }

        public ISession Session { get; private set; }
        public SessionPhase Phase { get; private set; } = SessionPhase.Idle;
        public string Status { get; private set; } = string.Empty;

        /// <summary>Hosting on this PC only: there is no session, so nobody can join.</summary>
        public bool IsOffline { get; private set; }

        public string JoinCode => IsOffline ? HostRules.OfflineCode : Session?.Code ?? string.Empty;
        public bool IsHost => IsOffline || (Session?.IsHost ?? false);
        public int PlayerCount => IsOffline ? 1 : Session?.PlayerCount ?? 0;

        /// <summary>Our anonymous account with the online services: the same after a restart. Empty when not signed in.</summary>
        public static string AccountId => UnityServices.State == ServicesInitializationState.Initialized
            && AuthenticationService.Instance.IsSignedIn ? AuthenticationService.Instance.PlayerId ?? string.Empty : string.Empty;

        /// <summary>Raised whenever the phase, status, session or its player list changes.</summary>
        public event Action Changed;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Application.wantsToQuit += OnWantsToQuit;
            Status = s_LeaveReason;
            s_LeaveReason = string.Empty;
            if (s_HostOffline)
                SetPhase(SessionPhase.Busy, "Starting offline...");
        }

        void Start()
        {
            if (!s_HostOffline || Instance != this)
                return;
            s_HostOffline = false;
            Days.SaveFile.PendingLoad = s_OfflineLoad;
            s_OfflineLoad = null;
            StartOffline();
        }

        void OnDestroy()
        {
            Application.wantsToQuit -= OnWantsToQuit;
            if (Instance == this)
                Instance = null;
            Detach();
        }

        bool m_Quitting;

        /// <summary>
        /// The window is closing. First the game is saved, or the player is asked. Then the online service hears that we left:
        /// if the program just stops, it counts us as inside for minutes, and refuses us when we come back.
        /// </summary>
        bool OnWantsToQuit()
        {
            if (m_Quitting)
                return true; // closing it again doesn't wait
            if (Days.DayDirector.Instance != null && !Days.DayDirector.Instance.ServerMayQuit())
                return false;
            if (Session == null || Application.isEditor)
                return true;
            m_Quitting = true;
            LeaveAndQuit();
            return false;
        }

        async void LeaveAndQuit()
        {
            var session = Session;
            Detach();
            SetPhase(SessionPhase.Busy, "Leaving...");
            try
            {
                var leave = session.LeaveAsync();
                var giveUpAt = Time.realtimeSinceStartup + k_QuitSeconds;
                while (!leave.IsCompleted && Time.realtimeSinceStartup < giveUpAt)
                    await Task.Yield();
                if (leave.IsFaulted)
                    Debug.LogWarning($"[SessionService] Leaving before quitting: {leave.Exception?.GetBaseException().Message}");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SessionService] Leaving before quitting: {e.Message}");
            }
            finally
            {
                Application.Quit();
            }
        }

        // When the program stops without asking first.
        async void OnApplicationQuit()
        {
            if (Session == null)
                return;
            var session = Session;
            Detach();
            try { await session.LeaveAsync(); }
            catch (Exception) { /* quitting anyway */ }
        }

        /// <summary>
        /// Hosts a game friends can join. When the online services refuse, or take longer than <see cref="HostRules.PatienceSeconds"/>,
        /// the game goes ahead on this PC only.
        /// </summary>
        public async Task<bool> HostAsync()
        {
            if (Phase != SessionPhase.Idle)
                return false;

            var load = Days.SaveFile.PendingLoad; // the world takes it as soon as it starts, also when the online game then breaks down
            var cancel = new CancellationTokenSource();
            var from = Time.realtimeSinceStartup;
            var started = false;
            SetPhase(SessionPhase.Busy, "Signing in...");
            var online = CreateOnlineAsync(cancel.Token);
            HostStep step;
            while (true)
            {
                started |= NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
                step = HostRules.Next(online.IsCompleted, online.IsCompletedSuccessfully, started, Time.realtimeSinceStartup - from,
                    Debug.isDebugBuild ? Patience : HostRules.PatienceSeconds);
                if (step != HostStep.Wait)
                    break;
                await Task.Yield();
                if (this == null)
                {
                    GiveUp(online, cancel);
                    return false; // the application (or play mode) ended meanwhile
                }
            }

            if (step == HostStep.Online)
            {
                Attach(online.Result);
                return true;
            }

            Debug.LogWarning($"[SessionService] No online game ({(online.IsCompleted ? "refused" : "no answer in time")}): playing offline.");
            GiveUp(online, cancel);
            if (step == HostStep.Offline)
                return StartOffline();

            SetPhase(SessionPhase.Busy, "Starting offline...");
            s_HostOffline = true;
            s_OfflineLoad = load;
            await StopNetworkAsync();
            if (this != null)
                ReloadScene(string.Empty);
            return true;
        }

        async Task<ISession> CreateOnlineAsync(CancellationToken cancel)
        {
            await EnsureSignedInAsync();
            cancel.ThrowIfCancellationRequested();

            SetPhase(SessionPhase.Busy, "Creating game...");
            var options = new SessionOptions
            {
                MaxPlayers = MaxPlayers,
                IsPrivate = true, // reachable by join code only
            }.WithRelayNetwork();
            return await MultiplayerService.Instance.CreateSessionAsync(options, cancel);
        }

        /// <summary>
        /// Lets go of an online game that came too late. Cancelled, the services delete the session as soon as they have it, and never
        /// touch the NetworkManager. One that was ready just before that is left here.
        /// </summary>
        static async void GiveUp(Task<ISession> online, CancellationTokenSource cancel)
        {
            cancel.Cancel();
            try
            {
                var session = await online;
                await session.LeaveAsync();
                Debug.Log("[SessionService] Left the online game that came too late.");
            }
            catch (OperationCanceledException) { }
            catch (Exception e)
            {
                Debug.LogWarning($"[SessionService] The online game is off: {e}");
            }
        }

        /// <summary>
        /// Hosts on this PC only, without a session: the NetworkManager listens on a free port nobody else can reach. Everything
        /// else runs as in an online game.
        /// </summary>
        bool StartOffline()
        {
            var manager = NetworkManager.Singleton;
            var transport = manager != null ? manager.NetworkConfig.NetworkTransport as UnityTransport : null;
            if (transport != null)
                transport.SetConnectionData(true, "127.0.0.1", 0, "127.0.0.1");
            if (transport == null || !manager.StartHost())
            {
                SetPhase(SessionPhase.Idle, "Could not start the game on this PC. Restart Protein Underground and try again.");
                return false;
            }
            IsOffline = true;
            manager.OnClientStopped += OnNetworkStopped;
            SetPhase(SessionPhase.InSession, string.Empty);
            Debug.Log("[SessionService] In an offline game.");
            return true;
        }

        public async Task<bool> JoinAsync(string joinCode)
        {
            if (Phase != SessionPhase.Idle)
                return false;

            var code = (joinCode ?? string.Empty).Trim().ToUpperInvariant();
            if (code.Length == 0)
            {
                SetPhase(SessionPhase.Idle, "Enter a join code first.");
                return false;
            }

            SetPhase(SessionPhase.Busy, "Signing in...");
            var signIn = EnsureSignedInAsync();
            var giveUpAt = Time.realtimeSinceStartup + (Debug.isDebugBuild ? Patience : HostRules.PatienceSeconds);
            while (!signIn.IsCompleted && Time.realtimeSinceStartup < giveUpAt)
                await Task.Yield();
            if (this == null)
                return false;
            if (!signIn.IsCompletedSuccessfully)
            {
                if (signIn.IsFaulted)
                    Debug.LogWarning($"[SessionService] Could not sign in: {signIn.Exception?.GetBaseException()}");
                SetPhase(SessionPhase.Idle, HostRules.JoinNeedsInternet);
                return false;
            }

            try
            {
                SetPhase(SessionPhase.Busy, $"Joining {code}...");
                ISession session;
                try
                {
                    session = await MultiplayerService.Instance.JoinSessionByCodeAsync(code);
                }
                catch (SessionException e) when (e.Error == SessionError.SessionConflict)
                {
                    session = await ComeBackAsync(code) ?? throw e;
                }
                Attach(session);
                return true;
            }
            catch (Exception e)
            {
                Fail("Could not join", e);
                // Coming back can fail after the network has started. Only a fresh scene can join another game then.
                var manager = NetworkManager.Singleton;
                if (manager != null && manager.IsListening)
                {
                    var reason = Status;
                    SetPhase(SessionPhase.Busy, reason);
                    await StopNetworkAsync();
                    if (this != null)
                        ReloadScene(reason);
                }
                return false;
            }
        }

        /// <summary>
        /// After a crash or a power cut the session still counts us as inside, and refuses us as new. So we take our own place
        /// again. Null when none of our places is in the game with this code.
        /// </summary>
        async Task<ISession> ComeBackAsync(string code)
        {
            SetPhase(SessionPhase.Busy, "You were still in this game. Coming back...");
            var hosted = false;
            foreach (var id in await MultiplayerService.Instance.GetJoinedSessionIdsAsync())
            {
                ISession session;
                try
                {
                    session = await MultiplayerService.Instance.ReconnectToSessionAsync(id, new ReconnectSessionOptions());
                }
                catch (SessionException e)
                {
                    Debug.LogWarning($"[SessionService] Could not come back to a game: {e.Error} {e.Message}");
                    continue;
                }
                // A host who crashed has no world to come back to: Continue loads their save.
                hosted |= session.Code == code && session.IsHost;
                if (session.Code == code && !session.IsHost)
                {
                    Debug.Log("[SessionService] Took our own place in the game again.");
                    return session;
                }
                await session.LeaveAsync();
            }
            if (hosted)
                throw new InvalidOperationException(HostRules.YouHosted);
            return null;
        }

        /// <summary>Leaves the game and loads the scene again, so the next game starts with nothing left over from this one.</summary>
        public async Task LeaveAsync(string reason = "")
        {
            if (Session == null && !IsOffline)
                return;

            Player.Rumble.Stop();
            // The host saves before the game shuts down (does nothing on a client).
            if (Days.DayDirector.Instance != null && !Days.DayDirector.Instance.ServerSaveOnLeave())
                reason = $"{reason} The last part of the game couldn't be saved.".TrimStart();
            var session = Session;
            Detach();
            SetPhase(SessionPhase.Busy, "Leaving...");
            try
            {
                if (session != null)
                    await session.LeaveAsync();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SessionService] Leave reported a problem: {e.Message}");
            }

            await StopNetworkAsync();
            if (this == null)
                return; // the application (or play mode) ended meanwhile
            ReloadScene(reason);
        }

        /// <summary>Stops the NetworkManager and removes it, ready for the scene to load again.</summary>
        static async Task StopNetworkAsync()
        {
            var networkManager = NetworkManager.Singleton;
            if (networkManager != null && networkManager.IsListening && !networkManager.ShutdownInProgress)
                networkManager.Shutdown();

            // Everything despawns first; destroying the NetworkManager below stops it if this takes too long.
            var giveUpAt = Time.realtimeSinceStartup + k_StopSeconds;
            while (networkManager != null && (networkManager.IsListening || networkManager.ShutdownInProgress)
                   && Time.realtimeSinceStartup < giveUpAt)
                await Task.Yield();

            // It outlives scene loads, and there may be only one. It has to be gone before the scene loads: the new one doesn't
            // register itself while the old one is still there, and without a NetworkManager no game can start.
            if (networkManager != null)
                Destroy(networkManager.gameObject);
            while (networkManager != null)
                await Task.Yield();
        }

        /// <summary>
        /// The town and its directors are part of the scene and keep their state when a game ends: reputation, upgrades, stashes,
        /// runners, decrees. Loading the scene again is what resets them. The phase stays Busy until then, so the menu can't
        /// start a game in the old scene; the new scene brings its own SessionService and NetworkManager.
        /// </summary>
        static void ReloadScene(string reason)
        {
            s_LeaveReason = reason ?? string.Empty;
            UI.PanelState.Forget();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>Signs in, or waits for the attempt that is still going.</summary>
        static async Task EnsureSignedInAsync()
        {
            if (Debug.isDebugBuild && Services == TestServices.Fail)
                throw new RequestFailedException(CommonErrorCodes.TransportError, "No internet (-services fail).");
            while (Debug.isDebugBuild && Services == TestServices.Hang)
                await Task.Yield();
            if (s_SignIn == null || s_SignIn.IsCompleted)
                s_SignIn = SignInAsync();
            await s_SignIn;
        }

        static async Task SignInAsync()
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                var options = new InitializationOptions();
                var profile = LaunchOptions.Current.Profile;
                if (profile.Length > 0)
                    options.SetProfile(profile); // a second copy on the same PC signs in as another player
                await UnityServices.InitializeAsync(options);
            }
            while (UnityServices.State == ServicesInitializationState.Initializing)
                await Task.Yield();

            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        void Attach(ISession session)
        {
            Session = session;
            session.PlayerJoined += OnPlayerListChanged;
            session.PlayerHasLeft += OnPlayerListChanged;
            session.Changed += RaiseChanged;
            session.RemovedFromSession += OnRemovedFromSession;
            session.Deleted += OnSessionDeleted;

            if (NetworkManager.Singleton != null)
                NetworkManager.Singleton.OnClientStopped += OnNetworkStopped;

            SetPhase(SessionPhase.InSession, string.Empty);
            Debug.Log($"[SessionService] In game {session.Code} as {(session.IsHost ? "host" : "client")}, {session.PlayerCount} player(s).");
        }

        void Detach()
        {
            if (NetworkManager.Singleton != null)
                NetworkManager.Singleton.OnClientStopped -= OnNetworkStopped;
            IsOffline = false;

            if (Session == null)
                return;
            Session.PlayerJoined -= OnPlayerListChanged;
            Session.PlayerHasLeft -= OnPlayerListChanged;
            Session.Changed -= RaiseChanged;
            Session.RemovedFromSession -= OnRemovedFromSession;
            Session.Deleted -= OnSessionDeleted;
            Session = null;
        }

        void OnPlayerListChanged(string playerId) => RaiseChanged();

        void OnRemovedFromSession() => _ = LeaveAsync("You were removed from the game.");

        void OnSessionDeleted() => _ = LeaveAsync("The host ended the game.");

        void OnNetworkStopped(bool wasHost)
        {
            if (Phase == SessionPhase.InSession)
                _ = LeaveAsync(wasHost ? "The game stopped." : "Lost connection to the host.");
        }

        void Fail(string what, Exception e)
        {
            Debug.LogWarning($"[SessionService] {what}: {e}");
            var message = e switch
            {
                // Signed in earlier, but the internet has gone since.
                _ when Application.internetReachability == NetworkReachability.NotReachable => HostRules.JoinNeedsInternet,
                ServicesInitializationException => $"{what}: online services are not set up. Link the project to Unity Cloud (see docs/NETWORKING.md).",
                // After a crash the session keeps their place for a few minutes, and refuses them until it has let go.
                SessionException { Error: SessionError.SessionConflict } => $"{what}: this game still counts you as inside. Try again in two or three minutes.",
                SessionException sessionException => $"{what}: {sessionException.Error} {sessionException.Message}",
                _ => $"{what}: {e.Message}",
            };
            SetPhase(SessionPhase.Idle, message);
        }

        void SetPhase(SessionPhase phase, string status)
        {
            Phase = phase;
            Status = status ?? string.Empty;
            RaiseChanged();
        }

        void RaiseChanged() => Changed?.Invoke();
    }
}
