using System.Collections.Generic;
using ProteinUnderground.Base;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using ProteinUnderground.Powder;
using ProteinUnderground.Raids;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// The raid on screen (0.1.30): a countdown with what's still lying about, the search, and Minister Thyme's verdict. Display only:
    /// it reads the synced containers, so the whole crew sees the same list.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class RaidHud : MonoBehaviour
    {
        const string k_Hidden = "hidden";
        const float k_ReportSeconds = 10f;
        const float k_RefreshSeconds = 0.25f;

        VisualElement m_Banner, m_Chips, m_Bar, m_Fill, m_Report, m_Portrait;
        Label m_Title, m_Sub, m_ReportName, m_ReportLine, m_ReportVerdict, m_ReportDetails;
        readonly List<Label> m_ChipPool = new List<Label>();
        readonly List<InventoryContainer> m_Containers = new List<InventoryContainer>();
        int m_ChipCount;
        float m_NextRefresh;
        float m_ReportUntil;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            m_Banner = root.Q("raidBanner");
            m_Title = root.Q<Label>("raidTitle");
            m_Sub = root.Q<Label>("raidSub");
            m_Chips = root.Q("raidChips");
            m_Bar = root.Q("raidBar");
            m_Fill = root.Q("raidFill");
            m_Report = root.Q("raidReport");
            m_Portrait = root.Q("raidPortrait");
            m_ReportName = root.Q<Label>("raidName");
            m_ReportLine = root.Q<Label>("raidLine");
            m_ReportVerdict = root.Q<Label>("raidVerdict");
            m_ReportDetails = root.Q<Label>("raidDetails");
            m_ChipPool.Clear();
            m_Chips.Clear();
            m_Portrait.Clear();
            m_Portrait.Add(ShopArt.ForKeeper("thyme"));
            RaidDirector.Reported += OnReported;
        }

        void OnDisable() => RaidDirector.Reported -= OnReported;

        void Update()
        {
            var director = RaidDirector.Instance;
            var state = GameState.Instance;
            var inGame = director != null && director.IsSpawned && state != null && state.IsSpawned && FirstPersonController.Local != null;
            SetVisible(m_Report, inGame && Time.unscaledTime < m_ReportUntil);
            var phase = inGame ? director.Phase : RaidPhase.None;
            var active = phase == RaidPhase.Warning || phase == RaidPhase.Search;
            SetVisible(m_Banner, active);
            if (active)
                m_ReportUntil = 0f; // the last one is old news
            if (!active)
                return;

            var searching = phase == RaidPhase.Search;
            var left = (float)director.SecondsLeft;
            m_Banner.EnableInClassList("raid-banner--search", searching);
            m_Banner.EnableInClassList("raid-banner--hurry", !searching && left <= 10f && Mathf.Repeat(Time.unscaledTime, 0.5f) < 0.25f);
            SetVisible(m_Bar, searching);
            SetVisible(m_Chips, true);
            if (searching)
            {
                ShowCheck(director,left);
                return;
            }
            m_LastStage = m_LastResult = -1;
            m_Title.text = $"INSPECTION IN {RaidRules.Countdown(left)}";
            if (Time.unscaledTime < m_NextRefresh) return;
            m_NextRefresh = Time.unscaledTime + k_RefreshSeconds;
            bool home = RaidDirector.InPlace(FirstPersonController.Local.transform.position, director.Place);
            m_Sub.text = $"Thyme is coming to {director.PlaceName}. " + (home
                ? $"Leave now or stay for the pose test (hold {KeyBinds.Label(GameKey.Emotes)})."
                : "Hide your stock before the squad arrives.");
            RefreshChips(director, state, home);
        }

        int m_LastStage = -1, m_LastResult = -1;
        static readonly string[] Checks = { "Storage", "Floorboards", "Backpacks" };
        static readonly string[] Rewards = { "Better cover for packed stock", "Keep the floorboards hidden", "Half the fine or extra heat relief" };

        void ShowCheck(RaidDirector raid, float left)
        {
            int stage = raid.Stage;
            if (stage == InspectionRules.Count)
            {
                m_Title.text = "THYME IS WRITING HIS REPORT";
                m_Sub.text = string.Empty;
                return;
            }
            int result = InspectionRules.Result(raid.Answers, stage);
            bool home = RaidDirector.InPlace(FirstPersonController.Local.transform.position, raid.Place);
            double window = InspectionRules.WindowLeft(stage, left, raid.Settings.SearchSeconds);
            m_Fill.style.width = Length.Percent(Mathf.Clamp01((float)(window * 3 / raid.Settings.SearchSeconds)) * 100);
            m_Title.text = $"{stage+1}/3  ·  {Checks[stage].ToUpperInvariant()}  ·  {RaidRules.Countdown(window)}";
            string cue = EmoteWheel.PoseName(raid.RequestedPose(stage));
            var actor = raid.Responder;
            string who = !actor ? "Crew" : actor == PlayerHeat.Local ? "You" : actor.DisplayName;
            m_Sub.text = result == InspectionRules.Passed ? $"{who} distracted Thyme!  ·  {Rewards[stage]}"
                : result == InspectionRules.Missed ? "Wrong pose! Thyme orders a full check."
                : !home ? $"Searching {raid.PlaceName}. Anyone inside can distract Thyme."
                : $"Hold {KeyBinds.Label(GameKey.Emotes)} and release on {cue.ToUpperInvariant()}  ·  One crew attempt  ·  {Rewards[stage]}";
            if (m_LastStage == stage && m_LastResult == result && Time.unscaledTime < m_NextRefresh) return;
            if (home && (stage != m_LastStage || result != m_LastResult))
            {
                if (result == InspectionRules.Passed) Audio.GameAudio.PlayLocal(Audio.SoundId.UiClick);
                else if (result == InspectionRules.Missed) Audio.GameAudio.PlayLocal(Audio.SoundId.DealFailed);
                else if (stage > 0) Audio.GameAudio.PlayLocal(Audio.SoundId.Whistle);
            }
            m_LastStage = stage;
            m_LastResult = result;
            m_NextRefresh = Time.unscaledTime + k_RefreshSeconds;
            m_ChipCount = 0;
            for (int i=0; i<Checks.Length; i++)
            {
                int r = InspectionRules.Result(raid.Answers,i);
                string label = r == InspectionRules.Passed ? "distracted" : r == InspectionRules.Missed ? "full check" : i == stage ? "now" : "next";
                Chip($"{Checks[i]} · {label}", r == InspectionRules.Passed ? "raid-chip--good" : r == InspectionRules.Missed ? "raid-chip--bad" : "raid-chip--info");
            }
            Chip($"{raid.Seized} seized" + (raid.BoardFound ? " · board found" : ""), raid.Seized > 0 ? "raid-chip--bad" : "raid-chip--info");
            for (int i=m_ChipCount; i<m_ChipPool.Count; i++) SetVisible(m_ChipPool[i], false);
        }

        void RefreshChips(RaidDirector director, GameState state, bool home)
        {
            var contraband = HeatDirector.ContrabandMask();
            m_ChipCount = 0;
            m_Containers.Clear();
            m_Containers.AddRange(FindObjectsByType<InventoryContainer>());
            m_Containers.Sort((a, b) => a.Kind != b.Kind ? a.Kind.CompareTo(b.Kind) : string.CompareOrdinal(a.name, b.name));
            foreach (var container in m_Containers)
            {
                if (!container.IsSpawned || !container.Installed || container.Kind == ContainerKind.Backpack || container.Kind == ContainerKind.Shelf
                    || !RaidDirector.InPlace(container.transform.position, director.Place))
                    continue;
                var slots = container.Snapshot();
                if (container.Kind == ContainerKind.Stash)
                {
                    var used = 0;
                    foreach (var stack in slots)
                        used += stack.IsEmpty ? 0 : 1;
                    var stash = container.GetComponent<HideoutStash>();
                    float risk = stash ? RaidRules.StashChance(stash.Survived, director.Settings) : 0;
                    Chip($"Floorboard: {used}/{slots.Length} full · {risk:P0} risk", risk > 0 && used > 0 ? "raid-chip--bad" : "raid-chip--info");
                    continue;
                }
                ChipFor(container.DisplayName, slots, contraband);
            }
            var backpack = InventoryContainer.LocalBackpack;
            if (home && backpack != null)
                ChipFor("Your backpack", backpack.Snapshot(), contraband);
            var blender = BlendDirector.Instance;
            if (blender != null && blender.IsSpawned && blender.IsIn(director.Place))
                Chip(!blender.IsEvidence ? "Blender: clean" : blender.User.HasValue ? "Blender: IN USE" : "Blender: wipe it!",
                    blender.IsEvidence ? "raid-chip--bad" : "raid-chip--good");
            for (var i = m_ChipCount; i < m_ChipPool.Count; i++)
                SetVisible(m_ChipPool[i], false);
        }

        void ChipFor(string name, ItemStack[] slots, bool[] contraband)
        {
            var loose = SearchRules.UndisguisedUnits(slots, contraband);
            var packed = RaidRules.ContrabandUnits(slots, contraband) - loose;
            if (loose > 0)
                Chip($"{name}: {loose} in the open{(packed > 0 ? $", {packed} packed" : string.Empty)}", "raid-chip--bad");
            else if (packed > 0)
                Chip($"{name}: {packed} packed, may pass", "raid-chip--info");
            else
                Chip($"{name}: nothing to see", "raid-chip--good");
        }

        void Chip(string text, string kind)
        {
            if (m_ChipCount >= m_ChipPool.Count)
            {
                var label = new Label { pickingMode = PickingMode.Ignore };
                label.AddToClassList("raid-chip");
                m_Chips.Add(label);
                m_ChipPool.Add(label);
            }
            var chip = m_ChipPool[m_ChipCount++];
            chip.text = text;
            foreach (var c in new[] { "raid-chip--bad", "raid-chip--good", "raid-chip--info" })
                chip.EnableInClassList(c, c == kind);
            SetVisible(chip, true);
        }

        void OnReported(RaidReport report)
        {
            var director = RaidDirector.Instance;
            if (director == null)
                return;
            var clean = report.Verdict == RaidVerdict.Clean;
            m_Report.EnableInClassList("raid-report--clean", clean);
            m_ReportName.text = director.Settings.MinisterName.ToUpperInvariant();
            m_ReportLine.text = $"\"{director.LineFor(report)}\"";
            m_ReportVerdict.text = clean ? "CLEAN!" : report.Verdict == RaidVerdict.Big ? "BUSTED" : "THEY FOUND SOMETHING";
            m_ReportDetails.text = Describe(report);
            m_ReportUntil = Time.unscaledTime + k_ReportSeconds;
        }

        /// <summary>What it cost, in words.</summary>
        public static string Describe(RaidReport report)
        {
            if (report.Verdict == RaidVerdict.Clean)
                return InspectionRules.Result(report.Answers, InspectionRules.Bags) == InspectionRules.Passed
                    ? "They leave empty-handed. Your pose cleared 5 extra district heat." : "They leave empty-handed.";
            var parts = new List<string>();
            if (report.Units > 0)
                parts.Add($"{report.Units} confiscated");
            if (report.Blender)
                parts.Add("the blender gave you away");
            if (report.Stash)
                parts.Add("they found the floorboard");
            if (report.Fine > 0)
                parts.Add($"${report.Fine} fine");
            if (report.Saved > 0) parts.Add($"pose saved ${report.Saved}");
            if (report.CashSeized > 0) parts.Add($"${report.CashSeized} dirty cash bagged");
            var text = string.Join("  ·  ", parts);
            if (report.Arrested != RaidReport.Nobody)
            {
                var player = HeatDirector.FindPlayer(report.Arrested);
                text += $"\n{(player == null ? "Someone" : player == PlayerHeat.Local ? "You" : player.DisplayName)} went with them, in handcuffs.";
            }
            return text;
        }

        static void SetVisible(VisualElement element, bool visible) => element.EnableInClassList(k_Hidden, !visible);
    }
}
