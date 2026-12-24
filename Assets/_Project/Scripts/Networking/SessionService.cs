using System;
using System.Threading.Tasks;
using Unity.Netcode;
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
    /// (host or client) over Relay, so nothing else may call StartHost or StartClient.
    /// Solo play is hosting alone.
    /// </summary>
    public class SessionService : MonoBehaviour
    {
        public const int MaxPlayers = 4;
        const float k_StopSeconds = 5f;

        // Why the last game ended: shown on the menu of the freshly loaded scene.
        static string s_LeaveReason = string.Empty;

        public static SessionService Instance { get; private set; }

        public ISession Session { get; private set; }
        public SessionPhase Phase { get; private set; } = SessionPhase.Idle;
        public string Status { get; private set; } = string.Empty;

        public string JoinCode => Session?.Code ?? string.Empty;
        public bool IsHost => Session?.IsHost ?? false;
        public int PlayerCount => Session?.PlayerCount ?? 0;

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
            Status = s_LeaveReason;
            s_LeaveReason = string.Empty;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            Detach();
        }

        async void OnApplicationQuit()
        {
            if (Session == null)
                return;
            var session = Session;
            Detach();
            try { await session.LeaveAsync(); }
            catch (Exception) { /* quitting anyway */ }
        }

        public async Task<bool> HostAsync()
        {
            if (Phase != SessionPhase.Idle)
                return false;

            try
            {
                SetPhase(SessionPhase.Busy, "Signing in...");
                await EnsureSignedInAsync();

                SetPhase(SessionPhase.Busy, "Creating game...");
                var options = new SessionOptions
                {
                    MaxPlayers = MaxPlayers,
                    IsPrivate = true, // reachable by join code only
                }.WithRelayNetwork();

                var session = await MultiplayerService.Instance.CreateSessionAsync(options);
                Attach(session);
                return true;
            }
            catch (Exception e)
            {
                Fail("Could not host", e);
                return false;
            }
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

            try
            {
                SetPhase(SessionPhase.Busy, "Signing in...");
                await EnsureSignedInAsync();

                SetPhase(SessionPhase.Busy, $"Joining {code}...");
                var session = await MultiplayerService.Instance.JoinSessionByCodeAsync(code);
                Attach(session);
                return true;
            }
            catch (Exception e)
            {
                Fail("Could not join", e);
                return false;
            }
        }

        /// <summary>Leaves the game and loads the scene again, so the next game starts with nothing left over from this one.</summary>
        public async Task LeaveAsync(string reason = "")
        {
            if (Session == null)
                return;

            Player.Rumble.Stop();
            // The host saves before the game shuts down (does nothing on a client).
            if (Days.DayDirector.Instance != null)
                Days.DayDirector.Instance.ServerSaveOnLeave();
            var session = Session;
            Detach();
            SetPhase(SessionPhase.Busy, "Leaving...");
            try
            {
                await session.LeaveAsync();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SessionService] Leave reported a problem: {e.Message}");
            }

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

            if (this == null)
                return; // the application (or play mode) ended meanwhile
            ReloadScene(reason);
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

        static async Task EnsureSignedInAsync()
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
