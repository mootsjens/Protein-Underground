using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>A photo on the local player's phone, as the host sent it.</summary>
    public struct MyPhoto
    {
        public ulong Subject;
        public IllegalAct Act;
        public double TakenAt;
        public byte[] Picture;
    }

    /// <summary>
    /// No picture, no tip. Everybody who snitches needs a photo of the player doing something illegal, and it's the photo that
    /// goes in the box. Townspeople, customers and block wardens raise their phone at whoever they noticed: get out of sight or
    /// stop what you're doing before it goes off, and there's nothing to post. Players photograph each other with their own
    /// phone. The host decides what counts as illegal, in one place for everybody (<see cref="ServerActOf"/>).
    /// </summary>
    public partial class SalesDirector
    {
        struct RedHanded
        {
            public IllegalAct Act;
            public float Until;
            /// <summary>The buyer in a sale (NpcMemory key): they won't report their own deal.</summary>
            public int? Buyer;
        }

        // Host only, by client id.
        static readonly Dictionary<ulong, RedHanded> s_RedHanded = new();
        readonly Dictionary<ulong, (IllegalAct act, float at)> m_LastAct = new();
        readonly Dictionary<ulong, float> m_NextPlayerPhoto = new();
        readonly Dictionary<int, float> m_NextLook = new();       // NpcMemory key -> real time of their next think
        readonly Dictionary<int, SnitchShot> m_WardenShots = new(); // citizen index
        readonly List<CrewPhoto> m_CrewPhotos = new();

        // ---------------------------------------------------------------- what counts as illegal (host)

        /// <summary>Host: something illegal that's over in a moment (a sale, a smashed box). It stays photographable for a while.</summary>
        internal static void ServerMarkAct(ulong clientId, IllegalAct act, int? buyer = null)
        {
            var sales = Instance;
            if (sales == null || !sales.IsServer)
                return;
            s_RedHanded[clientId] = new RedHanded { Act = act, Until = Time.time + sales.Snitch.RedHandedSeconds, Buyer = buyer };
        }

        static bool TryRedHanded(ulong clientId, out RedHanded mark) =>
            s_RedHanded.TryGetValue(clientId, out mark) && Time.time < mark.Until;

        /// <summary>Host: what a player is visibly doing wrong at this moment.</summary>
        internal static IllegalAct ServerActOf(PlayerHeat player)
        {
            if (player == null || !player.IsSpawned || player.IsBusy || player.IsHidden)
                return IllegalAct.None;
            var id = player.OwnerClientId;
            if (TryRedHanded(id, out var mark))
                return mark.Act;
            if (IsHandingOver(id))
                return IllegalAct.Selling;
            if (Heist.HeistDirector.Carrying(player))
                return IllegalAct.StolenEvidence;
            if (DisguiseDirector.Instance != null && DisguiseDirector.Instance.IsWrapping(id))
                return IllegalAct.Packing;
            if (Powder.BlendDirector.IsBlending(id))
                return IllegalAct.Blending;
            return HoldsProtein(player) ? IllegalAct.Carrying : IllegalAct.None;
        }

        /// <summary>Every peer: protein in their hand for all to see. What's in the bag, or in a disguise, can't be photographed.</summary>
        internal static bool HoldsProtein(PlayerHeat player)
        {
            var state = GameState.Instance;
            if (player == null || state == null || state.Catalog == null || !player.TryGetComponent<FirstPersonController>(out var body))
                return false;
            var product = state.Catalog.Get(body.HeldProduct);
            return product != null && product.IsContraband;
        }

        /// <summary>A clear line from an eye (or a lens) to a player's chest or head.</summary>
        internal static bool HasView(Vector3 eye, PlayerHeat player, float range)
        {
            var chest = player.transform.position + Vector3.up * 1.2f;
            return (chest - eye).sqrMagnitude <= range * range
                && (Clear(eye, chest, player) || Clear(eye, chest + Vector3.up * 0.4f, player));
        }

        static bool Clear(Vector3 eye, Vector3 target, PlayerHeat player) =>
            !Physics.Linecast(eye, target, out var hit, ~0, QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(player.transform.root);

        // ---------------------------------------------------------------- who notices (host)

        void ServerWatchTick(double now)
        {
            List<PlayerHeat> guilty = null;
            foreach (var player in PlayerHeat.All)
            {
                var act = ServerActOf(player);
                if (act == IllegalAct.None)
                    continue;
                m_LastAct[player.OwnerClientId] = (act, Time.time);
                (guilty ??= new List<PlayerHeat>()).Add(player);
            }
            if (guilty != null)
                ServerWardensNotice(guilty, now);
            ServerWardenShots(now);
            if (guilty != null)
                ServerBelieversNotice(guilty, now);
            if (guilty == null || !DecreesActive || ServerNearestBox(Vector3.zero) < 0)
                return;
            ServerCitizensNotice(guilty, now);
            ServerCustomersNotice(guilty, now);
        }

        /// <summary>The nearest player doing something this person can see, and would care about.</summary>
        static PlayerHeat NoticedBy(Transform npc, int key, List<PlayerHeat> guilty, float range, bool buys = true)
        {
            PlayerHeat best = null;
            var bestDistance = float.MaxValue;
            var eye = npc.position + Vector3.up * 1.55f;
            foreach (var player in guilty)
            {
                var to = player.transform.position - npc.position;
                to.y = 0f;
                var distance = to.magnitude;
                // Behind their back is safe, unless you're breathing down their neck.
                if (distance >= bestDistance || distance > 3f && Vector3.Dot(to / distance, npc.forward) < 0.1f)
                    continue;
                if (TryRedHanded(player.OwnerClientId, out var mark) && mark.Buyer == key)
                    continue; // their own deal
                if (buys && distance < 3.2f && IsHandingOver(player.OwnerClientId))
                    continue; // most likely the one being served
                if (!HasView(eye, player, range))
                    continue;
                best = player;
                bestDistance = distance;
            }
            return best;
        }

        bool ServerMayLook(int key) => !m_NextLook.TryGetValue(key, out var next) || Time.unscaledTime >= next;

        /// <summary>True believers photograph anything illegal they notice: no dice, no grudge needed, and with no box up the
        /// picture goes straight to the Ministry. Only their view, or a photo they've just taken, saves you.</summary>
        void ServerBelieversNotice(List<PlayerHeat> guilty, double now)
        {
            if (!m_Citizens)
                return;
            foreach (var npc in CitizenNpc.All)
            {
                if (npc == null || !npc.AlwaysSnitches || !npc.ServerFreeToFilm)
                    continue;
                var key = BuyerGrowth.CitizenKey(npc.CitizenIndex);
                if (!ServerMayLook(key) || m_NextTipAt.TryGetValue(key, out var next) && now < next)
                    continue;
                var seen = NoticedBy(npc.transform, key, guilty, Snitch.BelieverRange, false);
                if (seen != null)
                    npc.ServerStartPhoto(seen, PhotoUse.BoxOrSend, Snitch.TipHeat);
            }
        }

        void ServerCitizensNotice(List<PlayerHeat> guilty, double now)
        {
            if (!m_Citizens)
                return;
            var s = Snitch;
            foreach (var npc in CitizenNpc.All)
            {
                if (npc == null || !npc.ServerFreeToFilm)
                    continue;
                var key = BuyerGrowth.CitizenKey(npc.CitizenIndex);
                var profile = m_Citizens.Get(npc.CitizenIndex);
                if (profile == null || profile.AlwaysSnitches || !ServerMayLook(key))
                    continue;
                var seen = NoticedBy(npc.transform, key, guilty, s.NoticeRange);
                if (seen == null)
                    continue;
                m_NextLook[key] = Time.unscaledTime + s.CheckSeconds;
                var memory = MemoryOf(key);
                m_NextTipAt.TryGetValue(key, out var next);
                var roll = UnityEngine.Random.value / PhotoRules.Interest(ServerActOf(seen));
                if (SnitchRules.WantsToTip(memory.Upset(now), memory.Score(now), profile.RegimeLoyalty, true, now, next, roll, s))
                    npc.ServerStartPhoto(seen, PhotoUse.Box, s.TipHeat);
            }
        }

        void ServerCustomersNotice(List<PlayerHeat> guilty, double now)
        {
            var s = Snitch;
            foreach (var npc in new List<CustomerNpc>(CustomerNpc.All))
            {
                if (npc == null || !npc.ServerFreeToSnitch || !ServerMayLook(npc.CustomerIndex))
                    continue;
                var key = npc.CustomerIndex;
                var seen = NoticedBy(npc.transform, key, guilty, s.WitnessRange);
                if (seen == null)
                    continue;
                m_NextLook[key] = Time.unscaledTime + s.CheckSeconds;
                var memory = MemoryOf(key);
                m_NextTipAt.TryGetValue(key, out var next);
                var roll = UnityEngine.Random.value / PhotoRules.Interest(ServerActOf(seen));
                if (SnitchRules.WitnessTips(memory.Upset(now), memory.Score(now), true, false, true, now, next, roll, s))
                    npc.ServerStartPhoto(seen, PhotoUse.Box, s.TipHeat);
            }
        }

        // ---------------------------------------------------------------- block wardens: a phone at the window (host)

        static Vector3 WardenWindow(in WardenState w) => w.Door + Vector3.up * 2.6f + w.Outward * 0.4f;

        bool WardenLooksAway(in WardenState w, double now) =>
            !w.LightOn || SnitchRules.LooksAway(MemoryOf(BuyerGrowth.CitizenKey(w.Citizen)).Friendly(now), w.BribedUntil, now);

        void ServerWardensNotice(List<PlayerHeat> guilty, double now)
        {
            for (var i = 0; i < m_Wardens.Count; i++)
            {
                var w = m_Wardens[i];
                m_NextTipAt.TryGetValue(BuyerGrowth.CitizenKey(w.Citizen), out var next);
                if (w.Filming != 0 || now < next || WardenLooksAway(w, now))
                    continue;
                var window = WardenWindow(w);
                foreach (var player in guilty)
                {
                    if (Vector3.Dot(player.transform.position - window, w.Outward) < 0f || !HasView(window, player, Snitch.WardenRange))
                        continue;
                    if (!m_WardenShots.TryGetValue(w.Citizen, out var shot))
                        m_WardenShots[w.Citizen] = shot = new SnitchShot();
                    shot.Start(player, PhotoUse.BoxOrSend, Snitch.TipHeat);
                    w.Filming = SnitchShot.Synced(player);
                    m_Wardens[i] = w;
                    ServerTellFilmed(player, WardenName(w));
                    break;
                }
            }
        }

        string WardenName(in WardenState w) => (m_Citizens ? m_Citizens.Get(w.Citizen)?.DisplayName : null) ?? "The block warden";

        void ServerWardenShots(double now)
        {
            for (var i = 0; i < m_Wardens.Count; i++)
            {
                var w = m_Wardens[i];
                if (w.Filming == 0)
                    continue;
                var step = AimStep.Missed;
                if (m_WardenShots.TryGetValue(w.Citizen, out var shot) && !WardenLooksAway(w, now))
                    step = shot.Tick(WardenWindow(w), Snitch);
                if (step == AimStep.Aiming)
                    continue;
                w.Filming = 0;
                m_Wardens[i] = w;
                if (shot == null)
                    continue;
                shot.End();
                var key = BuyerGrowth.CitizenKey(w.Citizen);
                if (step == AimStep.Missed)
                {
                    m_NextTipAt[key] = now + Snitch.MissedPhotoHours / 24.0;
                    ServerTellMissed(shot.Target, WardenName(w));
                    continue;
                }
                m_NextTipAt[key] = now + Snitch.WardenPhotoHours / 24.0;
                ServerRemember(key, Encounter.Reported);
                var photo = ServerDevelop(shot, WardenWindow(w), WardenName(w));
                var box = ServerNearestBox(w.Door);
                if (box < 0 || !ServerPostTip(box, photo, true))
                    m_Tips.Add(TipWith(photo, -1, SnitchRules.CollectAt(now, Snitch), true, false));
                WardenSawRpc(WardenName(w), box, shot.Act, RpcTarget.Single(shot.Target.OwnerClientId, RpcTargetUse.Temp));
            }
        }

        // ---------------------------------------------------------------- the picture is taken, or not (host)

        /// <summary>Host: the shutter: takes the actual picture, with the flash and click everyone nearby notices.</summary>
        SnitchPhoto ServerDevelop(SnitchShot shot, Vector3 eye, string by)
        {
            var subject = shot.Target;
            var picture = World.PhotoCamera.TakeOf(eye, subject.transform.position + Vector3.up * 1.05f);
            ShutterRpc(eye);
            return new SnitchPhoto
            {
                Player = subject.DisplayName, Act = shot.Act, By = by, Picture = PhotoRules.Pack(picture), Heat = shot.Heat,
            };
        }

        /// <summary>Host: a citizen or customer put their phone down, with or without a picture.</summary>
        internal void ServerPhotoDone(ISnitch npc, SnitchShot shot, AimStep step, bool customer)
        {
            var state = GameState.Instance;
            if (state == null)
                return;
            var now = state.Now;
            var key = npc.SnitchBuyerKey;
            var believer = npc is CitizenNpc { AlwaysSnitches: true };
            if (step != AimStep.Taken)
            {
                if (believer)
                    m_NextLook[key] = Time.unscaledTime + 1.5f; // a deep breath, and they try again
                else
                    m_NextTipAt[key] = now + Snitch.MissedPhotoHours / 24.0;
                if (shot.Use == PhotoUse.Officer)
                    ServerRemember(key, Encounter.Annoyed);
                ServerTellMissed(shot.Target, npc.OfferName);
                return;
            }
            m_NextTipAt[key] = now + (believer ? Snitch.BelieverPhotoHours / 24.0 : Snitch.TipCooldownDays);
            var target = shot.Target;
            var eye = npc.transform.position + Vector3.up * 1.5f;
            var photo = ServerDevelop(shot, eye, npc.OfferName);
            var to = RpcTarget.Single(target.OwnerClientId, RpcTargetUse.Temp);
            if (shot.Use == PhotoUse.Officer)
            {
                ServerRemember(key, Encounter.Reported);
                HeatDirector.Instance?.ServerAddHeat(target, photo.Heat);
                var nearest = m_StreetSettings != null ? NearestOfficer(target.transform.position, m_StreetSettings.ReportAlertRadius) : null;
                if (nearest != null)
                    nearest.ServerAddSuspicion(target.OwnerClientId, 1f); // a full bar: they come straight over
                PhotoTakenRpc(npc.OfferName, photo.Act, nearest != null ? PhotoFate.Officer : PhotoFate.Ministry, Mathf.RoundToInt(photo.Heat), to);
                return;
            }
            var box = ServerNearestBox(npc.transform.position);
            if (box >= 0 && npc.ServerStartSnitch(box, m_BoxSites[box].Position, photo))
            {
                PhotoTakenRpc(npc.OfferName, photo.Act, believer ? PhotoFate.BoxForSure : PhotoFate.Box, 0, to);
                return;
            }
            if (shot.Use != PhotoUse.BoxOrSend)
            {
                ServerTellMissed(target, npc.OfferName); // no way to a box: they delete it
                return;
            }
            ServerRemember(key, Encounter.Reported);
            HeatDirector.Instance?.ServerAddHeat(target, photo.Heat);
            PhotoTakenRpc(npc.OfferName, photo.Act, PhotoFate.Ministry, Mathf.RoundToInt(photo.Heat), to);
        }

        /// <summary>Host: the closest box that's up, or -1.</summary>
        int ServerNearestBox(Vector3 from)
        {
            if (m_BoxSites == null)
                return -1;
            var up = new List<bool>();
            for (var i = 0; i < m_BoxSites.Count; i++)
                up.Add(BoxUp(i));
            return SnitchRules.NearestBox(m_BoxSites, up, from);
        }

        /// <summary>Host: a deal went through, so its buyer isn't going to photograph it.</summary>
        static void ServerBuyerPutsPhoneAway(int? buyer)
        {
            if (!buyer.HasValue)
                return;
            foreach (var npc in CitizenNpc.All)
                if (npc != null && npc.Filming && BuyerGrowth.CitizenKey(npc.CitizenIndex) == buyer.Value) npc.ServerEndPhoto();
            var customer = CustomerNpc.Find(buyer.Value);
            if (customer != null && customer.Filming)
                customer.ServerEndPhoto();
        }

        /// <summary>Host: goods and money just changed hands.</summary>
        static void ServerMarkSale(ulong seller, int? buyer)
        {
            ServerMarkAct(seller, IllegalAct.Selling, buyer);
            ServerBuyerPutsPhoneAway(buyer);
        }

        internal void ServerTellFilmed(PlayerHeat target, string who) =>
            FilmedRpc(who, ServerActOf(target), RpcTarget.Single(target.OwnerClientId, RpcTargetUse.Temp));

        void ServerTellMissed(PlayerHeat target, string who)
        {
            if (target != null && target.IsSpawned)
                PhotoMissedRpc(who, RpcTarget.Single(target.OwnerClientId, RpcTargetUse.Temp));
        }

        /// <summary>Host, development builds: the nearest passer-by takes a photo of the host, whatever they're doing.</summary>
        public void ServerTestPhoto()
        {
            var me = PlayerHeat.Local;
            if (!IsServer || me == null)
                return;
            CitizenNpc nearest = null;
            foreach (var npc in CitizenNpc.All)
            {
                if (npc != null && npc.ServerFreeToFilm && HasView(npc.transform.position + Vector3.up * 1.5f, me, Snitch.PhotoRange)
                    && (nearest == null || (npc.transform.position - me.transform.position).sqrMagnitude
                        < (nearest.transform.position - me.transform.position).sqrMagnitude))
                    nearest = npc;
            }
            ServerMarkAct(me.OwnerClientId, IllegalAct.Selling);
            if (nearest == null || !nearest.ServerStartPhoto(me, PhotoUse.BoxOrSend, Snitch.TipHeat))
                UI.PhoneController.Toast("Snitching", "Nobody with a view of you. Stand near a passer-by.", true);
        }

        /// <summary>Host, development builds: a true believer steps out in front of the host.</summary>
        public void ServerTestBeliever()
        {
            var me = PlayerHeat.Local;
            if (!IsServer || me == null)
                return;
            foreach (var npc in CitizenNpc.All)
            {
                if (npc != null && npc.AlwaysSnitches && (npc.transform.position - me.transform.position).sqrMagnitude > 400f
                    && npc.ServerDebugBring(me.transform.position + me.transform.forward * 6f, me.transform.position))
                    return;
            }
            UI.PhoneController.Toast("Snitching", "No true believer is free, or there's no pavement in front of you.", true);
        }

        // ---------------------------------------------------------------- players' own photos

        /// <summary>Raised on the client that asked, with the photos on their phone that are still good.</summary>
        public static event Action<IReadOnlyList<MyPhoto>> MyPhotosArrived;
        /// <summary>Raised on the client that took a photo, with the host's answer.</summary>
        public static event Action<PhotoResult, IllegalAct> PhotoAnswered;

        static readonly List<MyPhoto> s_MyPhotos = new();

        /// <summary>Local: the player pressed the shutter with a crew member in frame.</summary>
        internal void RequestPhoto(ulong subject, byte[] picture) => PhotoRpc(subject, picture ?? Array.Empty<byte>());

        internal void RequestMyPhotos() => MyPhotosRpc();

        [Rpc(SendTo.Server)]
        void PhotoRpc(ulong subject, byte[] picture, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var author = HeatDirector.FindPlayer(sender);
            var state = GameState.Instance;
            if (author == null || state == null || !PhotoRules.Acceptable(picture)
                || m_NextPlayerPhoto.TryGetValue(sender, out var next) && Time.unscaledTime < next)
                return;
            m_NextPlayerPhoto[sender] = Time.unscaledTime + 0.5f;
            ShutterRpc(author.transform.position + Vector3.up * 1.5f);
            var target = subject != sender ? HeatDirector.FindPlayer(subject) : null;
            var act = IllegalAct.None;
            var result = PhotoResult.NotFound;
            if (author.IsBusy)
                result = PhotoResult.Busy;
            else if (!FriendsCanSnitch)
                result = PhotoResult.SwitchedOff;
            else if (target != null)
                result = ServerJudge(author, target, out act);
            if (result == PhotoResult.Kept)
                PhotoRules.Keep(m_CrewPhotos, new CrewPhoto
                {
                    Author = author.DisplayName, Subject = target.DisplayName, Act = act, TakenAt = state.Now, Picture = PhotoRules.Pack(picture),
                }, state.Now, Snitch);
            PhotoAnswerRpc(result, act, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        PhotoResult ServerJudge(PlayerHeat author, PlayerHeat target, out IllegalAct act)
        {
            act = IllegalAct.None;
            var to = target.transform.position - author.transform.position;
            to.y = 0f;
            // A little more reach than the viewfinder shows: the two may have moved since.
            if (to.magnitude > 1f && Vector3.Dot(to.normalized, author.transform.forward) < 0.5f
                || !HasView(author.transform.position + Vector3.up * 1.55f, target, Snitch.PhotoRange + 2f))
                return PhotoResult.OutOfSight;
            act = ServerActOf(target);
            // The picture shows the moment they pressed the button, which was a little while ago.
            if (act == IllegalAct.None && m_LastAct.TryGetValue(target.OwnerClientId, out var last) && Time.time - last.at < 0.75f)
                act = last.act;
            var days = Days.DayDirector.Instance;
            if (act == IllegalAct.None && !target.IsBusy && !target.IsHidden && days != null && days.IsCurfewNow && !days.IsSafe(target.transform.position))
                act = IllegalAct.Curfew;
            return act == IllegalAct.None ? PhotoResult.Innocent : PhotoResult.Kept;
        }

        [Rpc(SendTo.Server)]
        void MyPhotosRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var author = HeatDirector.FindPlayer(sender);
            var state = GameState.Instance;
            if (author == null || state == null)
                return;
            var found = new List<MyPhoto>();
            foreach (var player in PlayerHeat.All)
            {
                if (player == null || player == author)
                    continue;
                var photo = PhotoRules.Find(m_CrewPhotos, author.DisplayName, player.DisplayName, state.Now, Snitch);
                if (photo != null)
                    found.Add(new MyPhoto { Subject = player.OwnerClientId, Act = photo.Act, TakenAt = photo.TakenAt, Picture = PhotoRules.Unpack(photo.Picture) });
            }
            var to = RpcTarget.Single(sender, RpcTargetUse.Temp);
            if (found.Count == 0)
                MyPhotoRpc(0, 0, 0, IllegalAct.None, 0, Array.Empty<byte>(), to);
            for (var i = 0; i < found.Count; i++)
                MyPhotoRpc(i, found.Count, found[i].Subject, found[i].Act, found[i].TakenAt, found[i].Picture, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void MyPhotoRpc(int index, int count, ulong subject, IllegalAct act, double takenAt, byte[] picture, RpcParams rpcParams)
        {
            if (index == 0)
                s_MyPhotos.Clear();
            if (count > 0)
                s_MyPhotos.Add(new MyPhoto { Subject = subject, Act = act, TakenAt = takenAt, Picture = picture });
            if (s_MyPhotos.Count >= count)
                MyPhotosArrived?.Invoke(s_MyPhotos);
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void PhotoAnswerRpc(PhotoResult result, IllegalAct act, RpcParams rpcParams) => PhotoAnswered?.Invoke(result, act);

        // ---------------------------------------------------------------- answers (local)

        [Rpc(SendTo.Everyone)]
        void ShutterRpc(Vector3 at)
        {
            World.PhotoCamera.Flash(at);
            Audio.GameAudio.Instance?.PlayAt(Audio.SoundId.Shutter, at);
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void FilmedRpc(string who, IllegalAct act, RpcParams rpcParams)
        {
            UI.PhoneController.Toast("Someone is filming you!", $"{who} is pointing a phone at you. "
                + (act == IllegalAct.Carrying ? "Put it away or get out of sight, quick." : "Get out of sight, quick."), true);
            Audio.GameAudio.PlayLocal(Audio.SoundId.PhoneBuzz);
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void PhotoMissedRpc(string who, RpcParams rpcParams) =>
            UI.PhoneController.Toast("No photo", $"{who} lowers their phone. Nothing on it but a blurry pavement.", false);

        [Rpc(SendTo.SpecifiedInParams)]
        void PhotoTakenRpc(string who, IllegalAct act, PhotoFate fate, int heat, RpcParams rpcParams)
        {
            var what = $"{who} has a photo of you {PhotoRules.Describe(act)}";
            UI.PhoneController.Toast("Click!", fate switch
            {
                PhotoFate.Box => $"{what} and is off to a snitch box with it. Talk them out of it, or smash the box.",
                PhotoFate.BoxForSure => $"{what} and is marching to a snitch box with it. There's no talking this one out of it: smash the box.",
                PhotoFate.Officer => $"{what} and showed it to an officer. Heat +{heat}, and they're on their way!",
                _ => $"{what} and sent it straight to the Ministry. Heat +{heat}.",
            }, true);
        }

        /// <summary>A photo that turned up: out of a smashed box, or on the Ministry's desk.</summary>
        [Rpc(SendTo.SpecifiedInParams)]
        void ShowPhotoRpc(string caption, byte[] picture, RpcParams rpcParams) => UI.PhoneController.ShowPhoto(caption, picture);

        void ServerShowPhoto(PlayerHeat to, SnitchTip tip, string caption)
        {
            var picture = PhotoRules.Unpack(tip.Picture);
            if (to != null && picture.Length > 0)
                ShowPhotoRpc(caption, picture, RpcTarget.Single(to.OwnerClientId, RpcTargetUse.Temp));
        }

        /// <summary>Host, just before a smashed box loses its tips: the photos fall out, and whoever smashed it gets a look.</summary>
        void ServerSpillPhotos(int box, PlayerHeat smasher)
        {
            foreach (var tip in m_Tips)
            {
                if (tip.Box == box)
                    ServerShowPhoto(smasher, tip, $"{tip.Player}, {PhotoRules.Describe(tip.Act)}"
                        + (string.IsNullOrEmpty(tip.By) ? string.Empty : $"\nTaken by {tip.By}"));
            }
        }

        // ---------------------------------------------------------------- save

        void ServerCapturePhotos(Days.SaveData data) => data.CrewPhotos = new List<CrewPhoto>(m_CrewPhotos);

        void ServerLoadPhotos(Days.SaveData data)
        {
            ServerResetPhotos();
            if (data.CrewPhotos == null)
                return;
            foreach (var photo in data.CrewPhotos)
            {
                if (photo != null && !string.IsNullOrWhiteSpace(photo.Author) && !string.IsNullOrWhiteSpace(photo.Subject))
                    m_CrewPhotos.Add(photo);
            }
        }

        void ServerResetPhotos()
        {
            m_CrewPhotos.Clear();
            m_WardenShots.Clear();
            m_NextLook.Clear();
            m_LastAct.Clear();
            m_NextPlayerPhoto.Clear();
            s_RedHanded.Clear();
        }
    }
}
