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
                m_SearchTitle.text = local.SearchKind == SearchKind.Checkpoint ? "CHECKPOINT INSPECTION" : "NUTRITION ENFORCEMENT";
                m_SearchOfficer.text = officer != null ? officer.DisplayName : "Officer";
                m_SearchLine.text = $"\"{SearchRules.Pick(settings.SearchLines, local.SearchLine)}\"";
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
                    ? $"A friend can pay ${settings.Bail} bail at the jail's front desk."
                    : "Sit tight. The Ministry lets you go when your time is up.";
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
                    Push($"{player.DisplayName} was hauled off to the Detention Wing. Bail them out at the front desk.", true);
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
                case LawNotice.CurfewSeen when local:
                    Push($"Out after curfew! An officer spotted you. Heat +{Mathf.RoundToInt(settings != null ? settings.CurfewHeat : 0)}.", true);
                    break;
                case LawNotice.LooseWrappers when local:
                    Push($"\"{SearchRules.Pick(settings != null ? settings.LooseWrapperLines : null, (int)other)}\" Heat +{Mathf.RoundToInt(settings != null ? settings.LooseWrapperHeat : 0)}.", true);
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
                    Push("Step up to the front desk to pay bail.", true);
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
                    Push($"Bought {count} empty {(cover != null ? cover.PluralName : "wrappers")}. Pack goods into them at the garage workbench (E).", false);
                    break;
                case CoverRequestResult.NothingToPack:
                    Push("Nothing to pack: you need fresh, unpacked goods.", true);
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
                        ? "The bench shelf has no packaging for that: one per unit. Put silken tofu, rinsed oat-milk cartons or kale bags on the shelves under the bench (E)."
                        : "No packaging: one per unit. Eggs go under silken tofu, milk in rinsed oat-milk cartons (Green Leaf Co-op, Main Street).", true);
                    break;
                case CoverRequestResult.SpotTaken:
                    Push("Someone is already packing there. Try the other end of the bench.", true);
                    break;
                case CoverRequestResult.Busy:
                    Push("You're busy.", true);
                    break;
                case CoverRequestResult.GroceryBought:
                case CoverRequestResult.GroceryNoticed:
                {
                    var g = disguises != null ? disguises.GrocerySettings : null;
                    var noticed = result == CoverRequestResult.GroceryNoticed;
                    var lines = g == null ? null : noticed ? g.NoticedLines : g.ThanksLines;
                    var line = lines != null && lines.Length > 0 ? $"{g.CashierName}: \"{lines[Random.Range(0, lines.Length)]}\" " : string.Empty;
                    var what = cover != null && cover.Grocery != null ? cover.Grocery.DisplayName.ToLowerInvariant() : "groceries";
                    var next = cover != null && cover.NeedsPouring ? "Pour it out at the sink in the garage (by the door) or in Edda's kitchen (E)." : "Put it on the bench shelf to pack eggs under it.";
                    Push($"{line}Bought {count} {what}. {next}{(noticed ? " Buying this much gets noticed: your heat went up." : string.Empty)}", noticed);
                    if (!noticed)
                        GameAudio.PlayLocal(SoundId.CashOut);
                    break;
                }
                case CoverRequestResult.Poured:
                    if (SinkSession.IsPouring)
                        break; // the sink view counts the cartons itself
                    GameAudio.PlayLocal(SoundId.Glug);
                    Push($"Glug glug. Poured out {count}: the rinsed cartons are in your backpack. Put them on the bench shelf to pack with.", false);
                    break;
                case CoverRequestResult.NothingToPour:
                    Push("Nothing to pour out. Oat milk and kale smoothies come from the Green Leaf Co-op in town.", true);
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
