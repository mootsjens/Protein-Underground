using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>
    /// Reporting a crew member. At a snitch box a player can post a photo of a friend doing something illegal, once a day (they take
    /// it with their own phone, see the Photos part). The friend's phone warns them, without
    /// saying who did it, and they have about a minute to smash the box. If they make it, the tip is gone and they read the
    /// note, handwriting and all. If not, the Ministry empties the box: the snitch's heat drops, the friend's rises by more, and
    /// officers watch the friend for a day. Only the end-of-day summary says that somebody did it. The host can turn it off.
    /// </summary>
    public partial class SalesDirector
    {
        /// <summary>Marks the waypoint to the box, so it can be taken away again (orders are above 0, Ron's Plan is 0).</summary>
        const int k_TipWaypoint = -1;

        readonly NetworkVariable<bool> m_FriendsCanSnitch = new(true);
        readonly Dictionary<string, CrewSnitchRecord> m_CrewRecords = new(StringComparer.OrdinalIgnoreCase); // host

        /// <summary>The host's switch, the same for everyone in the game.</summary>
        public bool FriendsCanSnitch => m_FriendsCanSnitch.Value;

        /// <summary>Host only: the Ministry acted on a tip from this player (for the day's summary).</summary>
        public static event Action<string> ServerModelCitizen;

        /// <summary>Whether to offer the local player the choice at this box.</summary>
        internal bool CanReportFriendAt(int box) => FriendsCanSnitch && BoxUp(box) && PlayerHeat.All.Count > 1;

        // ---------------------------------------------------------------- host

        /// <summary>Host: turns it on or off for this game, and remembers it for the next new game.</summary>
        public void ServerSetFriendsCanSnitch(bool on)
        {
            if (!IsServer || m_FriendsCanSnitch.Value == on)
                return;
            m_FriendsCanSnitch.Value = on;
            PlayerProfile.FriendsCanSnitch = on;
            SnitchSwitchedRpc(on);
        }

        CrewSnitchRecord CrewRecord(string player)
        {
            if (!m_CrewRecords.TryGetValue(player, out var record))
                m_CrewRecords[player] = record = new CrewSnitchRecord { Player = player };
            return record;
        }

        /// <summary>Host: how much more closely officers and the checkpoint watch this player (1 when nobody told on them).</summary>
        public static float ServerWatchMultiplier(PlayerHeat player)
        {
            var sales = Instance;
            var state = GameState.Instance;
            return sales == null || state == null || player == null || sales.m_CrewRecords.Count == 0
                   || !sales.m_CrewRecords.TryGetValue(player.DisplayName, out var record)
                ? 1f
                : FriendTipRules.WatchMultiplier(record.WatchedUntil, state.Now, sales.Snitch);
        }

        void ServerFriendTipTick(int index, double now)
        {
            var tip = m_Tips[index];
            if (!FriendsCanSnitch || !BoxUp(tip.Box))
            {
                // Smashing already takes the tips out, so a box that's gone here went with the last decree.
                ServerRemoveTip(index);
                ServerTellTipEnded(tip, FriendsCanSnitch ? FriendTipEnd.BoxesGone : FriendTipEnd.SwitchedOff, null);
                return;
            }
            var target = PlayerNamed(tip.Player);
            switch (FriendTipRules.Step(target != null && !target.IsJailed, tip.Warned, now, tip.CollectAt))
            {
                case FriendTipStep.Hold:
                    if (tip.Warned)
                    {
                        tip.Warned = false;
                        m_Tips[index] = tip;
                    }
                    break;
                case FriendTipStep.Warn:
                    tip.Warned = true;
                    tip.CollectAt = FriendTipRules.CollectAt(now, Snitch);
                    m_Tips[index] = tip;
                    FriendTipWarningRpc(tip.Box, RpcTarget.Single(target.OwnerClientId, RpcTargetUse.Temp));
                    break;
                case FriendTipStep.Collect:
                    ServerCollectFriendTip(index, target);
                    break;
            }
        }

        void ServerCollectFriendTip(int index, PlayerHeat target)
        {
            var tip = m_Tips[index];
            ServerRemoveTip(index);
            var law = HeatDirector.Instance;
            if (law != null)
                law.ServerAddHeat(target, tip.Heat);
            CrewRecord(target.DisplayName).WatchedUntil = GameState.Instance.Now + Snitch.WatchedDays;
            // Paid only now, so a tip that never reaches the Ministry gets the snitch nothing.
            var author = PlayerNamed(tip.Author);
            if (author != null)
                author.ServerSetHeat(author.Heat - Snitch.FriendRelief);
            ServerShowPhoto(target, tip, $"Exhibit A: {PhotoRules.Describe(tip.Act)}\nUnsigned");
            ServerModelCitizen?.Invoke(tip.Author);
            ServerTellTipEnded(tip, FriendTipEnd.Collected, null);
        }

        void ServerRemoveTip(int index)
        {
            m_Tips.RemoveAt(index);
            ServerCountTips();
        }

        /// <summary>Host, as the day closes: going to bed doesn't stop a tip, so it counts for today.</summary>
        internal void ServerSettleFriendTips()
        {
            for (var i = m_Tips.Count - 1; i >= 0; i--)
            {
                var tip = m_Tips[i];
                if (!tip.IsFriendTip || !FriendsCanSnitch || !BoxUp(tip.Box))
                    continue;
                var target = PlayerNamed(tip.Player);
                if (target != null && !target.IsJailed)
                    ServerCollectFriendTip(i, target);
            }
        }

        /// <summary>Host: tells the two it concerns how a tip ended, except whoever smashed the box (they get their own message).
        /// The named player is never told who wrote it.</summary>
        void ServerTellTipEnded(SnitchTip tip, FriendTipEnd end, PlayerHeat smasher)
        {
            var target = PlayerNamed(tip.Player);
            if (target != null && target != smasher)
                AboutYouEndedRpc(end, Mathf.RoundToInt(tip.Heat), RpcTarget.Single(target.OwnerClientId, RpcTargetUse.Temp));
            var author = PlayerNamed(tip.Author);
            if (author != null && author != smasher)
                YourTipEndedRpc(end, Mathf.RoundToInt(Snitch.FriendRelief), RpcTarget.Single(author.OwnerClientId, RpcTargetUse.Temp));
        }

        /// <summary>Host, just before a smashed box loses its tips: whoever is named in one reads it, and the others hear it's gone.</summary>
        void ServerReadFriendTips(int box, PlayerHeat smasher)
        {
            var authors = FriendTipRules.AuthorsAbout(m_Tips, box, smasher.DisplayName);
            foreach (var tip in m_Tips)
            {
                if (tip.Box == box && tip.IsFriendTip)
                    ServerTellTipEnded(tip, FriendTipEnd.Smashed, smasher);
            }
            if (authors.Count > 0)
                FoundNoteRpc(string.Join(" and ", authors), RpcTarget.Single(smasher.OwnerClientId, RpcTargetUse.Temp));
        }

        /// <summary>Host, development builds: a tip about the host from nobody in particular, to try the race alone.</summary>
        public void ServerTestFriendTip()
        {
            var me = PlayerHeat.Local;
            if (!IsServer || me == null || m_BoxSites == null)
                return;
            var up = new List<bool>();
            for (var i = 0; i < m_Boxes.Count; i++)
                up.Add(BoxUp(i));
            var box = SnitchRules.NearestBox(m_BoxSites, up, me.transform.position);
            if (box < 0 || !FriendsCanSnitch)
            {
                UI.PhoneController.Toast("Snitching", FriendsCanSnitch ? "No box is up. They need a decree in force." : "It's switched off in the pause menu.", true);
                return;
            }
            var eye = me.transform.position + me.transform.forward * 4f + Vector3.up * 1.5f;
            ServerPostFriendTip(box, "Test Friend", new CrewPhoto
            {
                Subject = me.DisplayName, Act = IllegalAct.Carrying,
                Picture = PhotoRules.Pack(World.PhotoCamera.TakeOf(eye, me.transform.position + Vector3.up * 1.05f)),
            });
        }

        void ServerPostFriendTip(int box, string author, CrewPhoto photo)
        {
            // The clock starts with the warning, on the next tick.
            m_Tips.Add(new SnitchTip
            {
                Box = box, Player = photo.Subject, Author = author, Heat = Snitch.FriendHeat, Act = photo.Act, Picture = photo.Picture,
            });
            ServerCountTips();
        }

        // ---------------------------------------------------------------- requests

        internal void RequestReportFriend(int box, ulong target) => ReportFriendRpc(box, target);

        [Rpc(SendTo.Server)]
        void ReportFriendRpc(int box, ulong targetId, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var player = HeatDirector.FindPlayer(sender);
            var days = Days.DayDirector.Instance;
            if (player == null || days == null || GameState.Instance == null || m_BoxSites == null)
                return;
            var target = targetId != sender ? HeatDirector.FindPlayer(targetId) : null;
            var atBox = BoxUp(box) && (player.transform.position - m_BoxSites[box].Position).sqrMagnitude <= Snitch.Reach * Snitch.Reach * 4f;
            var used = m_CrewRecords.TryGetValue(player.DisplayName, out var record) && FriendTipRules.UsedToday(record.LastTipDay, days.Day);
            var photo = target != null
                ? PhotoRules.Find(m_CrewPhotos, player.DisplayName, target.DisplayName, GameState.Instance.Now, Snitch) : null;
            var result = FriendTipRules.Check(FriendsCanSnitch, atBox, player.IsBusy, used, target != null, target != null && target.IsJailed,
                target != null && NameIsShared(target, player), photo != null);
            if (result == FriendTipResult.Posted)
            {
                CrewRecord(player.DisplayName).LastTipDay = days.Day;
                m_CrewPhotos.Remove(photo); // the picture itself goes in the box
                ServerPostFriendTip(box, player.DisplayName, photo);
            }
            ReportFriendAnswerRpc(result, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        /// <summary>Whether either of the two has the same name as another player here.</summary>
        static bool NameIsShared(PlayerHeat target, PlayerHeat author)
        {
            foreach (var other in PlayerHeat.All)
            {
                if (other == null)
                    continue;
                if (other != target && FriendTipRules.Same(other.DisplayName, target.DisplayName)
                    || other != author && FriendTipRules.Same(other.DisplayName, author.DisplayName))
                    return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- answers (local)

        [Rpc(SendTo.SpecifiedInParams)]
        void ReportFriendAnswerRpc(FriendTipResult result, RpcParams rpcParams)
        {
            const string title = "Ministry Form 7B";
            switch (result)
            {
                case FriendTipResult.Posted:
                    UI.PhoneController.Toast(title, "The photo is in the box. Walk away. Whistle. They've just had a warning, so don't be here when they turn up.", false);
                    break;
                case FriendTipResult.UsedToday:
                    UI.PhoneController.Toast(title, "One friend a day. Even the Ministry has standards.", true);
                    break;
                case FriendTipResult.NoPhoto:
                    UI.PhoneController.Toast(title, "No picture, no crime. Catch them at something illegal with your phone's camera first.", true);
                    break;
                case FriendTipResult.InJail:
                    UI.PhoneController.Toast(title, "They're already in a cell. The Ministry is flattered, but no.", true);
                    break;
                case FriendTipResult.SameName:
                    UI.PhoneController.Toast(title, "Two of you go by the same name. The Ministry can't tell who's who.", true);
                    break;
                case FriendTipResult.SwitchedOff:
                    UI.PhoneController.Toast(title, "The host has switched snitching on friends off.", true);
                    break;
                case FriendTipResult.NotFound:
                    UI.PhoneController.Toast(title, "They've left town.", true);
                    break;
                case FriendTipResult.TooFar:
                    UI.PhoneController.Toast(title, "You need to be at a snitch box.", true);
                    break;
                default:
                    UI.PhoneController.Toast(title, "Not now.", true);
                    break;
            }
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void FriendTipWarningRpc(int box, RpcParams rpcParams)
        {
            var state = GameState.Instance;
            if (state == null || m_BoxSites == null || box < 0 || box >= m_BoxSites.Count)
                return;
            var seconds = FriendTipRules.SecondsToReach(Snitch, state.Settings != null ? state.Settings.RealSecondsPerGameDay : 1200f);
            UI.PhoneController.PushLocalText("Unknown number",
                $"Someone has been talking about you… There's a photo of you in a snitch box. Smash it within {seconds} seconds, before the Ministry empties it. I've marked it for you.",
                state.Now);
            UI.Waypoint.Set(m_BoxSites[box].Position, "SNITCH BOX", k_TipWaypoint);
        }

        static void ClearTipWaypoint()
        {
            if (UI.Waypoint.Active && UI.Waypoint.OrderId == k_TipWaypoint)
                UI.Waypoint.Clear();
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void FoundNoteRpc(string authors, RpcParams rpcParams)
        {
            ClearTipWaypoint();
            if (GameState.Instance != null)
                UI.PhoneController.PushLocalText("Note from the snitch box",
                    $"\"Dear Ministry, a certain crew member smells of whey and owns no lentils. Photograph enclosed. Yours, a model citizen.\" No name on it, but you'd know that handwriting anywhere: {authors}.",
                    GameState.Instance.Now);
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void AboutYouEndedRpc(FriendTipEnd end, int heat, RpcParams rpcParams)
        {
            ClearTipWaypoint();
            switch (end)
            {
                case FriendTipEnd.Collected:
                    UI.PhoneController.Toast("Too late", $"The Ministry has seen the photo of you. Heat +{heat}, and officers will watch you closely for a day. It wasn't signed.", true);
                    break;
                case FriendTipEnd.Smashed:
                    UI.PhoneController.Toast("Snitch box smashed", "Somebody else got to the box first. The photo of you is gone, and so is the handwriting on the back.", false);
                    break;
                default:
                    UI.PhoneController.Toast("False alarm", "The photo of you is gone. The Ministry never saw it.", false);
                    break;
            }
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void YourTipEndedRpc(FriendTipEnd end, int relief, RpcParams rpcParams)
        {
            if (end == FriendTipEnd.Collected)
                UI.PhoneController.Toast("The Ministry thanks you", $"Your civic spirit has been noted. Heat -{relief}. You monster.", false);
            else
                UI.PhoneController.Toast("Tip lost", end == FriendTipEnd.Smashed
                    ? "Somebody smashed the box before the Ministry emptied it. Let's hope they can't read."
                    : "The Ministry never got your photo. Your heat stays as it is.", true);
        }

        [Rpc(SendTo.Everyone)]
        void SnitchSwitchedRpc(bool on) =>
            UI.PhoneController.Toast("Snitching on friends", on
                ? "The host switched it on. Photograph a crew member at something illegal, then post it in a snitch box. Trust nobody."
                : "The host switched it off. You're all friends again.", false);

        // ---------------------------------------------------------------- save

        void ServerCaptureFriendTips(Days.SaveData data)
        {
            data.FriendsCanSnitch = FriendsCanSnitch;
            data.CrewSnitching = new List<CrewSnitchRecord>(m_CrewRecords.Values);
        }

        void ServerLoadFriendTips(Days.SaveData data)
        {
            m_FriendsCanSnitch.Value = data.FriendsCanSnitch;
            m_CrewRecords.Clear();
            if (data.CrewSnitching == null)
                return;
            foreach (var record in data.CrewSnitching)
            {
                if (record != null && !string.IsNullOrWhiteSpace(record.Player))
                    m_CrewRecords[record.Player] = record;
            }
        }

        void ServerResetFriendTips()
        {
            m_CrewRecords.Clear();
            m_FriendsCanSnitch.Value = PlayerProfile.FriendsCanSnitch;
        }
    }
}
