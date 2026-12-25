using System.Collections.Generic;
using ProteinUnderground.Audio;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// The law HUD: your heat and the district's, cover stock, the crew's heat and jail state, the search
    /// moment, the jail screen and short notices. Display only: everything shown is synced host state.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class LawHudController : MonoBehaviour
    {
        VisualElement m_Pursuit, m_EscapeTrack, m_EscapeFill;
        Label m_PursuitTitle, m_PursuitCount, m_PursuitHint;
        int m_LastCount, m_LastMetres;
        bool m_Lost, m_TackleWarning, m_CanThrow;
        HideKind m_Hiding;
        VisualElement m_BinView;

        const string k_Hidden = "hidden";
        const float k_NoticeSeconds = 4.5f;
        const float k_ResultSeconds = 3.5f;

        VisualElement m_Hud, m_HeatFill, m_DistrictFill, m_CrewList, m_Notice, m_SearchPanel, m_SearchFill, m_JailPanel;
        Label m_HeatValue, m_DistrictValue, m_Covers, m_NoticeText, m_SearchTitle, m_SearchOfficer, m_SearchLine,
            m_SearchResult, m_JailLine, m_JailTime, m_JailHint;

        readonly Queue<(string text, bool bad)> m_Notices = new Queue<(string, bool)>();
        readonly Dictionary<ulong, bool> m_WasSearched = new Dictionary<ulong, bool>();
        readonly Dictionary<ulong, bool> m_WasJailed = new Dictionary<ulong, bool>();
        readonly List<Label> m_CrewRows = new List<Label>();
        float m_NoticeUntil;
        float m_ResultUntil;
        float m_LastHeat = -1f;
        float m_PulseUntil;
        bool m_WasLocalSearched;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            m_Hud = root.Q("lawHud");
            m_BinView = BuildBinView();
            m_Pursuit = root.Q("pursuit");
            m_EscapeTrack = root.Q("escapeTrack");
            m_EscapeFill = root.Q("escapeFill");
            m_PursuitTitle = root.Q<Label>("pursuitTitle");
            m_PursuitCount = root.Q<Label>("pursuitCount");
            m_PursuitHint = root.Q<Label>("pursuitHint");
            m_LastCount = 0;
            m_HeatFill = root.Q("heatFill");
            m_DistrictFill = root.Q("districtFill");
            m_CrewList = root.Q("crewList");
            m_Notice = root.Q("lawNotice");
            m_SearchPanel = root.Q("searchPanel");
            m_SearchFill = root.Q("searchFill");
            m_JailPanel = root.Q("jailPanel");
            m_HeatValue = root.Q<Label>("heatValue");
            m_DistrictValue = root.Q<Label>("districtValue");
            m_Covers = root.Q<Label>("covers");
            m_NoticeText = root.Q<Label>("lawNoticeText");
            m_SearchTitle = root.Q<Label>("searchTitle");
            m_SearchOfficer = root.Q<Label>("searchOfficer");
            m_SearchLine = root.Q<Label>("searchLine");
            m_SearchResult = root.Q<Label>("searchResult");
            m_JailLine = root.Q<Label>("jailLine");
            m_JailTime = root.Q<Label>("jailTime");
            m_JailHint = root.Q<Label>("jailHint");

            HeatDirector.SearchResolved += OnSearchResolved;
            HeatDirector.NoticeReceived += OnNotice;
            HeatDirector.BailAnswered += OnBailAnswered;
            DisguiseDirector.RequestAnswered += OnCoverAnswer;
            DisguiseDirector.CoverFlagged += OnCoverFlagged;
        }

        void OnDisable()
        {
            HeatDirector.SearchResolved -= OnSearchResolved;
            HeatDirector.NoticeReceived -= OnNotice;
            HeatDirector.BailAnswered -= OnBailAnswered;
            DisguiseDirector.RequestAnswered -= OnCoverAnswer;
            DisguiseDirector.CoverFlagged -= OnCoverFlagged;
        }

        /// <summary>Dark, except for the slit under the lid.</summary>
        VisualElement BuildBinView()
        {
            var view = new VisualElement { pickingMode = PickingMode.Ignore };
            view.AddToClassList("bin-view");
            view.AddToClassList(k_Hidden);
            foreach (var part in new[] { "bin-view-lid", "bin-view-tub" })
            {
                var dark = new VisualElement { pickingMode = PickingMode.Ignore };
                dark.AddToClassList(part);
                view.Add(dark);
            }
            m_Hud?.Insert(0, view);
            return view;
        }

        static HeatSettings Settings => HeatDirector.Instance != null ? HeatDirector.Instance.Settings : null;

        static string NameOf(ulong clientId)
        {
            var player = HeatDirector.FindPlayer(clientId);
            return player != null ? player.DisplayName : "Someone";
        }

        /// <summary>The heat box swells and flashes red for a moment whenever your heat goes up.</summary>
        void PulseOnHeatRise(float heat)
        {
            var box = m_HeatFill?.parent?.parent;
            if (box == null)
                return;
            var rose = m_LastHeat >= 0f && heat > m_LastHeat + 0.5f;
            if (rose)
                m_PulseUntil = Time.time + 0.45f;
            if (m_LastHeat < 0f || rose || heat < m_LastHeat)
                m_LastHeat = heat;
            box.EnableInClassList("heat-box--pulse", Time.time < m_PulseUntil);
        }

        void UpdatePursuit(PlayerHeat local)
        {
            if (m_Pursuit == null) return;
            int count = 0, progress = 100;
            bool tackle = false;
            float nearest = float.MaxValue;
            if (!local.IsBusy)
            {
                var officers = OfficerNpc.All;
                for (int i = 0; i < officers.Count; i++)
                {
                    var officer = officers[i];
                    if (!officer || !officer.Pursuing(local.OwnerClientId)) continue;
                    count++;
                    tackle |= officer.Tackling;
                    progress = Mathf.Min(progress, officer.EscapePercent);
                    if (!officer.LookingForPlayer)
                        nearest = Mathf.Min(nearest, Vector3.Distance(local.transform.position, officer.transform.position));
                }
            }
            SetVisible(m_Pursuit, count > 0);
            if (count == 0)
            {
                m_LastCount = 0;
                return;
            }

            bool lost = progress > 0;
            int metres = lost ? 0 : Mathf.CeilToInt(nearest);
            var hiding = local.Hiding;
            bool canThrow = FirstPersonController.HoldsSomethingToThrow;
            if (m_LastCount != count || lost != m_Lost || metres != m_LastMetres || tackle != m_TackleWarning
                || hiding != m_Hiding || canThrow != m_CanThrow)
            {
                if (m_LastCount == 0 || (m_Lost && !lost)) GameAudio.PlayLocal(SoundId.OfficerHalt);
                m_Pursuit.EnableInClassList("pursuit--lost", lost);
                if (tackle && (!m_TackleWarning || m_LastCount == 0)) GameAudio.PlayLocal(SoundId.Whistle);
                m_TackleWarning = tackle;
                m_PursuitTitle.text = tackle ? "DODGE!" : local.IsTuckedAway && !lost ? "THEY SAW YOU GET IN" : lost ? "OUT OF SIGHT" : "POLICE CHASE";
                m_PursuitCount.text = count == 1 ? "1 officer" : $"{count} officers";
                m_PursuitHint.text = PursuitHint(tackle, lost, metres, hiding) + (canThrow && !tackle && hiding == HideKind.None ? $"\n[{KeyBinds.Label(GameKey.Throw)}] Throw your food to distract them" : "");
                m_Hiding = hiding;
                m_CanThrow = canThrow;
                SetVisible(m_EscapeTrack, lost);
                m_LastCount = count;
                m_LastMetres = metres;
                m_Lost = lost;
            }
            m_EscapeFill.style.width = Length.Percent(progress);
        }

        static string PursuitHint(bool tackle, bool lost, int metres, HideKind hiding)
        {
            if (tackle) return "Sidestep the tackle!";
            if (hiding is HideKind.Bin or HideKind.Yoga && !lost) return "Get out and run!";
            if (!lost) return $"{metres} m away · Break line of sight!";
            return hiding switch
            {
                HideKind.Bin => "Don't make a sound. They sometimes check the bins.",
                HideKind.Yoga => "Blend in: change pose with the class.",
                HideKind.Pond => "Swim away from them before your air runs out.",
                _ => "Stay hidden until the bar fills.",
            };
        }

        static bool IsLocal(ulong clientId) => PlayerHeat.Local != null && PlayerHeat.Local.OwnerClientId == clientId;

        void Update()
        {
            var local = PlayerHeat.Local;
            var director = HeatDirector.Instance;
            var state = GameState.Instance;
            var inGame = FirstPersonController.Local != null && local != null && director != null && director.IsSpawned
                         && state != null && state.IsSpawned;
            SetVisible(m_Hud, inGame);
            if (!inGame)
                return;

            var settings = director.Settings;
            SetMeter(m_HeatFill, m_HeatValue, local.Heat);
            PulseOnHeatRise(local.Heat);
            UpdatePursuit(local);
            SetVisible(m_BinView, local.Hiding == HideKind.Bin);
            SetMeter(m_DistrictFill, m_DistrictValue, director.DistrictHeat);
            m_Covers.text = CoversText();
            RefreshCrew(local, state);
            WatchOthers(local);

            // Search moment.
            var searched = local.IsSearched;
            if (searched)
            {
                if (!m_WasLocalSearched)
                {
                    m_ResultUntil = 0f;
                    m_SearchResult.text = string.Empty;
                }
                var officer = NearestOfficer(local.SearcherPosition);
                m_SearchTitle.text = local.SearchKind == SearchKind.Checkpoint ? "CHECKPOINT INSPECTION"
                    : local.SearchKind == SearchKind.Witnessed ? "CAUGHT IN THE ACT"
                    : local.SearchKind == SearchKind.Sniffed ? "THE DOG KNOWS" : "NUTRITION ENFORCEMENT";
                m_SearchOfficer.text = officer != null ? officer.DisplayName : "Officer";
                m_SearchLine.text = $"\"{SearchRules.Pick(local.SearchKind == SearchKind.Sniffed ? settings.DogSearchLines : settings.SearchLines, local.SearchLine)}\"";
                var elapsed = NetworkManager.Singleton != null ? NetworkManager.Singleton.ServerTime.Time - local.SearchStartedAt : 0;
                m_SearchFill.style.width = Length.Percent(Mathf.Clamp01((float)(elapsed / Mathf.Max(0.1f, settings.SearchSeconds))) * 100f);
            }
            m_WasLocalSearched = searched;
            // The search panel closes as soon as the jail screen takes over (the arrest is shown as a notice).
            if (local.IsJailed)
                m_ResultUntil = 0f;
            SetVisible(m_SearchPanel, !local.IsJailed && (searched || Time.unscaledTime < m_ResultUntil));

            // Jail screen.
            SetVisible(m_JailPanel, local.IsJailed);
            if (local.IsJailed)
            {
                m_JailLine.text = SearchRules.Pick(settings.JailLines, local.JailLine);
                m_JailTime.text = $"Released in {JailRules.FormatTimeLeft(local.ReleaseAt - state.Now)}";
                m_JailHint.text = PlayerHeat.All.Count > 1
                    ? $"Bail: ${settings.Bail}, paid by a friend at the front desk."
                    : string.Empty;
            }

            // Notices, one at a time.
            if (Time.unscaledTime >= m_NoticeUntil && m_Notices.Count > 0)
            {
                var (text, bad) = m_Notices.Dequeue();
                m_NoticeText.text = text;
                m_Notice.EnableInClassList("law-notice--bad", bad);
                m_NoticeUntil = Time.unscaledTime + k_NoticeSeconds;
            }
            SetVisible(m_Notice, Time.unscaledTime < m_NoticeUntil);
        }

        static void SetMeter(VisualElement fill, Label value, float heat)
        {
            var share = Mathf.Clamp01(heat / HeatRules.MaxHeat);
            fill.style.width = Length.Percent(share * 100f);
            value.text = Mathf.RoundToInt(heat).ToString();
            if (fill.ClassListContains("heat-fill--district"))
                return;
            fill.style.backgroundColor = Color.Lerp(new Color(0.55f, 0.78f, 0.27f), new Color(0.9f, 0.25f, 0.2f), share);
        }

        static string CoversText()
        {
            var disguises = DisguiseDirector.Instance;
            if (disguises == null || !disguises.IsSpawned)
                return string.Empty;
            var parts = new List<string>();
            for (var i = 0; i < disguises.CoverCount; i++)
            {
                var cover = disguises.GetCover(i);
                if (cover == null)
                    continue;
                if (disguises.Flag(i) >= cover.WarningLevel)
                    parts.Add($"{cover.PluralName} FLAGGED");
            }
            return parts.Count > 0 ? "Ministry watching: " + string.Join("  ·  ", parts) : string.Empty;
        }

        void RefreshCrew(PlayerHeat local, GameState state)
        {
            var index = 0;
            foreach (var player in PlayerHeat.All)
            {
                if (player == null || player == local)
                    continue;
                if (index >= m_CrewRows.Count)
                {
                    var label = new Label { pickingMode = PickingMode.Ignore };
                    label.AddToClassList("crew-row");
                    m_CrewList.Add(label);
                    m_CrewRows.Add(label);
                }
                var row = m_CrewRows[index++];
                SetVisible(row, true);
                row.EnableInClassList("crew-row--jailed", player.IsJailed);
                row.text = player.IsJailed
                    ? $"{player.DisplayName}: IN JAIL ({JailRules.FormatTimeLeft(player.ReleaseAt - state.Now)})"
                    : player.IsSearched
                        ? $"{player.DisplayName}: being searched"
                        : $"{player.DisplayName}: heat {Mathf.RoundToInt(player.Heat)}";
            }
            for (var i = index; i < m_CrewRows.Count; i++)
                SetVisible(m_CrewRows[i], false);
        }

        /// <summary>Notices for what happens to the other players.</summary>
        void WatchOthers(PlayerHeat local)
        {
            foreach (var player in PlayerHeat.All)
            {
                if (player == null)
                    continue;
                var id = player.OwnerClientId;
                m_WasSearched.TryGetValue(id, out var wasSearched);
                m_WasJailed.TryGetValue(id, out var wasJailed);
                if (player != local && player.IsSearched && !wasSearched)
                {
                    var officer = NearestOfficer(player.SearcherPosition);
                    Push($"{player.DisplayName} is being searched by {(officer != null ? officer.DisplayName : "an officer")}.", true);
                }
                if (player != local && player.IsJailed && !wasJailed)
                    Push($"{player.DisplayName} was hauled off to the Detention Wing.", true);
                m_WasSearched[id] = player.IsSearched;
                m_WasJailed[id] = player.IsJailed;
            }
        }

        static OfficerNpc NearestOfficer(Vector3 position)
        {
            OfficerNpc best = null;
            var bestDistance = float.MaxValue;
            foreach (var officer in OfficerNpc.All)
            {
                if (officer == null)
                    continue;
                var distance = (officer.transform.position - position).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = officer;
                }
            }
            return best;
        }

        public void Push(string text, bool bad)
        {
            if (m_Notices.Count < 6)
                m_Notices.Enqueue((text, bad));
        }

        static string DogSmells(ulong dog) => $"{DogRules.Name((int)dog)} smells your backpack, packaging and all. Get away from that dog!";

        /// <summary>For what can't wait until the message on screen has gone. The others still get their turn, except the one this
        /// makes old news.</summary>
        void PushNow(string text, bool bad, string outdated)
        {
            var later = m_Notices.ToArray();
            m_Notices.Clear();
            m_Notices.Enqueue((text, bad));
            foreach (var notice in later)
                if (notice.text != outdated)
                    m_Notices.Enqueue(notice);
            m_NoticeUntil = 0f;
        }

        // ---------------------------------------------------------------- events

        void OnSearchResolved(ulong clientId, SearchVerdict verdict, int units, int fine, int line)
        {
            var settings = Settings;
            if (settings == null)
                return;
            var caught = verdict == SearchVerdict.Caught || verdict == SearchVerdict.Arrested;
            if (IsLocal(clientId))
            {
                var quote = SearchRules.Pick(caught ? settings.CaughtLines : settings.CleanLines, line);
                var result = verdict switch
                {
                    SearchVerdict.Arrested => $"ARRESTED. {units} units confiscated, ${fine} fine.",
                    SearchVerdict.Caught => $"Caught! {units} units confiscated, ${fine} fine. Heat +{Mathf.RoundToInt(settings.FailedSearchHeat)}.",
                    _ => "Clean. You get to keep your secrets.",
                };
                m_SearchLine.text = $"\"{quote}\"";
                m_SearchResult.text = result;
                m_SearchResult.EnableInClassList("search-result--bad", caught);
                m_SearchResult.EnableInClassList("search-result--good", !caught);
                m_SearchFill.style.width = Length.Percent(100f);
                m_ResultUntil = Time.unscaledTime + k_ResultSeconds;
                if (verdict == SearchVerdict.Arrested)
                    Push($"\"{quote}\" Arrested: {units} units confiscated, ${fine} fine.", true);
                return;
            }
            var name = NameOf(clientId);
            switch (verdict)
            {
                case SearchVerdict.Caught:
                    Push($"{name} got caught: {units} units confiscated, ${fine} fine.", true);
                    break;
                case SearchVerdict.Clean:
                    Push($"{name} was searched and came up clean.", false);
                    break;
            }
        }

        void OnNotice(ulong clientId, LawNotice notice, ulong other)
        {
            var settings = Settings;
            var local = IsLocal(clientId);
            switch (notice)
            {
                case LawNotice.DealSeen when local:
                    Push($"An officer saw that deal! Heat +{Mathf.RoundToInt(settings != null ? settings.DealSeenHeat : 0)}.", true);
                    break;
                case LawNotice.WavedThrough when local:
                    var officer = NearestOfficer(HeatDirector.Instance != null ? HeatDirector.Instance.CheckpointBounds.center : Vector3.zero);
                    Push($"{(officer != null ? officer.DisplayName : "The guard")} waves you through. \"Eat your greens.\"", false);
                    break;
                case LawNotice.PermitShown when local:
                    Push("You flash the forged permit. The guard squints at the stamp. \"Model citizen. Carry on.\"", false);
                    break;
                case LawNotice.Fled when local:
                    Push($"You gave the officer the slip. Heat +{Mathf.RoundToInt(settings != null ? settings.FledHeat : 0)}.", true);
                    break;
                case LawNotice.SlippedAway when local:
                    var where = (HideKind)other switch
                    {
                        HideKind.Bin => "The officers gave up. You smell like victory, and cabbage.",
                        HideKind.Yoga => "The officers gave up. Namaste, citizen.",
                        _ => "The officers gave up. All they saw was a duck.",
                    };
                    Push($"{where} Heat +{Mathf.RoundToInt((settings != null ? settings.FledHeat : 0) * HideRules.CleanGetawayHeat)}.", false);
                    break;
                case LawNotice.HideRefused when local:
                    Push((HideRefusal)other switch
                    {
                        HideRefusal.Taken => "Somebody is already in there.",
                        HideRefusal.HandsFull => "Not with a crate in your arms.",
                        HideRefusal.TooClose => "No time! The officer is right behind you.",
                        HideRefusal.ClassOver => "The class is over. Roll up and go.",
                        HideRefusal.OnBike => "Not on a bicycle.",
                        _ => "Too far away.",
                    }, true);
                    break;
                case LawNotice.HideoutFound when local:
                    Push((HideKind)other switch
                    {
                        HideKind.Bin => "\"Compost doesn't sneeze, citizen.\"",
                        HideKind.Yoga => "\"Nobody is that relaxed. Off the mat.\"",
                        _ => "\"That duck has shoulders.\"",
                    }, true);
                    break;
                case LawNotice.Wobbled when local:
                    Push(other == 1 ? "You wobbled, and an officer saw it!" : "You wobbled. Keep up with the class!", true);
                    break;
                case LawNotice.OutOfBreath when local:
                    Push("You had to come up for air. Stand up before you dive again.", true);
                    break;
                case LawNotice.BackupCalled when local:
                    Push("\"Requesting backup!\" Another officer is on the way.", true);
                    break;
                case LawNotice.LureTaken when local:
                    Push("An officer stopped to write up your food. Go!", false);
                    break;
                case LawNotice.LureIgnored when local:
                    Push("\"Not falling for that again, citizen.\" Give the officer a moment to forget.", true);
                    break;
                case LawNotice.DogScent when local:
                    Push(DogSmells(other), true);
                    break;
                case LawNotice.DogFound when local:
                    PushNow($"WOOF! {DogRules.Name((int)other)} found your protein. Run!", true, DogSmells(other));
                    break;
                case LawNotice.DogsOut:
                    Push("The Ministry has let the dogs out. They smell protein through any packaging.", true);
                    break;
                case LawNotice.CurfewSeen when local:
                    Push($"Out after curfew! An officer spotted you. Heat +{Mathf.RoundToInt(settings != null ? settings.CurfewHeat : 0)}.", true);
                    break;
                case LawNotice.LooseWrappers when local:
                    Push($"\"{SearchRules.Pick(settings != null ? settings.LooseWrapperLines : null, (int)other)}\" Heat +{Mathf.RoundToInt(settings != null ? settings.LooseWrapperHeat : 0)}.", true);
                    break;
                case LawNotice.RunningSeen when local:
                    Push($"\"Walk, citizen! Walking is the law.\" An officer saw you hurrying. Heat +{Mathf.RoundToInt(settings != null ? settings.PublicOrderHeat : 0)}.", true);
                    break;
                case LawNotice.AssemblySeen when local:
                    Push($"\"Break it up! That's a gathering of {other}.\" Split up before the officer writes you down. Heat +{Mathf.RoundToInt(settings != null ? settings.PublicOrderHeat : 0)}.", true);
                    break;
                case LawNotice.Released:
                    Push(local ? "Released. Try to look less muscular." : $"{NameOf(clientId)} served their time and is out.", false);
                    break;
                case LawNotice.Bailed:
                    Push(local ? $"{NameOf(other)} paid your bail. You're free!" : $"{NameOf(other)} bailed out {NameOf(clientId)}.", false);
                    break;
            }
        }

        void OnBailAnswered(BailResult result)
        {
            var settings = Settings;
            switch (result)
            {
                case BailResult.NotEnoughCash:
                    Push($"The team can't afford the ${(settings != null ? settings.Bail : 0)} bail.", true);
                    break;
                case BailResult.TooFar:
                    Push("Get closer to the front desk.", true);
                    break;
                case BailResult.NotJailed:
                    Push("They've already been let out.", false);
                    break;
                case BailResult.OwnBail:
                    Push("You can't pay your own bail from inside a cell.", true);
                    break;
            }
        }

        void OnCoverAnswer(CoverRequestResult result, int coverIndex, int count)
        {
            var disguises = DisguiseDirector.Instance;
            var cover = disguises != null ? disguises.GetCover(coverIndex) : null;
            switch (result)
            {
                case CoverRequestResult.Bought:
                    Push($"Bought {count} empty {(cover != null ? cover.PluralName : "wrappers")}.", false);
                    break;
                case CoverRequestResult.NothingToPack:
                    Push("Nothing to pack.", true);
                    break;
                case CoverRequestResult.NotEnoughCash:
                    Push("The team can't afford that.", true);
                    break;
                case CoverRequestResult.TooFar:
                    Push("Too far away.", true);
                    break;
                case CoverRequestResult.NoRoom:
                    Push("No room in your backpack for that.", true);
                    break;
                case CoverRequestResult.NeedWrappers:
                    Push(DisguiseDirector.Instance != null && DisguiseDirector.Instance.UsesBenchShelf(PackingSession.LastSpot)
                        ? "No packaging for that on the bench shelf."
                        : "No packaging for that.", true);
                    break;
                case CoverRequestResult.SpotTaken:
                    Push("Someone is already packing there.", true);
                    break;
                case CoverRequestResult.Busy:
                    Push("You're busy.", true);
                    break;
                case CoverRequestResult.Poured:
                    if (SinkSession.IsPouring)
                        break; // the sink view counts the cartons itself
                    GameAudio.PlayLocal(SoundId.Glug);
                    Push($"Glug glug. Poured out {count}.", false);
                    break;
                case CoverRequestResult.NothingToPour:
                    Push("Nothing to pour out.", true);
                    break;
            }
        }

        void OnCoverFlagged(int coverIndex)
        {
            var cover = DisguiseDirector.Instance != null ? DisguiseDirector.Instance.GetCover(coverIndex) : null;
            if (cover != null)
                Push(cover.Warning, true);
        }

        static void SetVisible(VisualElement element, bool visible)
        {
            if (element != null)
                element.EnableInClassList(k_Hidden, !visible);
        }
    }
}
