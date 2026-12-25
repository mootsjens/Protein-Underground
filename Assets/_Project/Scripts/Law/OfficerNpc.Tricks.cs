using ProteinUnderground.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Law
{
    /// <summary>What officers do about players who hide, throw food or run for a long time (host), and bending down to write up
    /// evidence (every peer).</summary>
    public partial class OfficerNpc
    {
        readonly NetworkVariable<bool> m_WritingUp = new();
        bool m_SawHide;               // watched them climb in: goes straight there
        bool m_LookedInBin;           // one bin for each time he loses them
        int m_CheckBin = HideRules.Nowhere;
        float m_CheckUntil, m_KnockUntil;
        int m_Lure;                   // food on the ground he's going for (0: none)
        Vector3 m_LureAt;
        float m_LureUntil, m_WriteUntil, m_WiseUntil;
        float m_SeenFor;              // seconds of running after somebody in plain sight
        Vector3 m_PreviousPosition;
        CharacterModel m_BendingModel;

        /// <summary>Host: free to come running when another officer calls.</summary>
        internal bool CanBackUp => IsServer && IsSpawned && !m_NightGuard && !m_Customs && !m_SewerInspector && !GuardsMinistry && !m_Undercover && Mode == OfficerMode.Patrol && m_Lure == 0;

        /// <summary>He's after them: a wide arc, but never through cover.</summary>
        bool Tracks(PlayerHeat player, HeatSettings settings)
        {
            var position = player.transform.position;
            var eye = transform.position + Vector3.up * k_EyeHeight;
            var inRange = Vector3.Distance(transform.position, position) <= settings.SearchDistance || HeatRules.InVisionCone(eye,
                transform.forward, position + Vector3.up * 1.2f, HeatRules.VisionRangeFor(player.Heat, settings) * 1.6f, 120);
            return inRange && ClearViewOf(player);
        }

        void ResetHideSearch()
        {
            m_SawHide = m_LookedInBin = false;
            m_CheckBin = HideRules.Nowhere;
            m_SeenFor = 0f;
        }

        /// <summary>Host: he's not chasing anymore.</summary>
        void EndHideSearch()
        {
            ResetHideSearch();
            m_Lure = 0;
            if (m_WritingUp.Value)
                m_WritingUp.Value = false;
        }

        // ---------------------------------------------------------------- hiding places

        /// <summary>Host, just before they disappear: does this officer see them do it?</summary>
        internal void ServerNoteHide(PlayerHeat player)
        {
            if (Mode == OfficerMode.Chase && m_Target == player && m_RunnerTarget < 0 && !m_WritingUp.Value)
                m_SawHide = Settings != null && Tracks(player, Settings);
        }

        /// <summary>Host: they're out of step with the yoga class. True when this officer saw it.</summary>
        internal bool ServerSpotWobble(PlayerHeat player)
        {
            var settings = Settings;
            if (settings == null || m_WritingUp.Value || Mode is not (OfficerMode.Patrol or OfficerMode.Chase)
                || Vector3.Distance(transform.position, player.transform.position) > HideRules.WobbleSeenRange || !Tracks(player, settings))
                return false;
            if (Mode == OfficerMode.Chase)
            {
                if (m_Target != player)
                    return false;
            }
            else if (OtherPursuer(player) || HeatDirector.CarriesUndisguised(player))
                StartPlayerChase(player);
            else
            {
                ServerAddSuspicion(player.OwnerClientId, 0.35f); // bad at yoga isn't a crime. Yet.
                return true;
            }
            m_SawHide = true;
            return true;
        }

        /// <summary>Host: the one he's after is hidden. True when that decided what to do this time.</summary>
        bool ChaseHidden(HeatDirector director, HeatSettings settings)
        {
            if (m_Target.Hiding == HideKind.Pond)
            {
                // Nobody sees who's under a duck. You feel them, though.
                if (FlatDistance(transform.position, m_Target.transform.position) > HideRules.BumpRange)
                    return false;
                DragOut(director);
                return true;
            }
            var spot = HidingSpot.Find(m_Target.Hideout);
            if (!m_SawHide || spot == null)
                return false;
            m_Escape.Value = 0;
            m_LastSeen = spot.Exit;
            if (FlatDistance(transform.position, spot.Inside) <= HideRules.GrabRange)
            {
                if (spot.Kind == HideKind.Bin)
                    director.ServerBang(spot.Id);
                DragOut(director);
                return true;
            }
            m_Agent.speed = PursuitRules.Speed(m_Target.Heat, settings) * World.WillowPond.Pace(transform.position);
            GoTo(spot.Exit, .3f);
            return true;
        }

        void DragOut(HeatDirector director)
        {
            var target = m_Target;
            var kind = target.Hiding;
            m_SawHide = false;
            var search = KindOfSearch(target);
            if (director.ServerStartSearch(target, this, search))
                director.ServerFoundHiding(target, kind);
            else
                target.ServerHide(HideRules.Nowhere);
        }

        /// <summary>Host: he lost them. Now and then he opens the nearest bin to where he saw them last. True while he's at it.</summary>
        bool CheckBins(HeatDirector director)
        {
            if (!m_LookedInBin)
            {
                m_LookedInBin = true;
                m_CheckBin = HideRules.Nowhere;
                if (Random.value >= HideRules.BinCheckChance(m_Target.Heat))
                    return false;
                var best = HideRules.BinCheckRange;
                foreach (var bin in HidingSpot.All)
                {
                    if (!bin || bin.Kind != HideKind.Bin)
                        continue;
                    var distance = FlatDistance(m_LastSeen, bin.Exit);
                    if (distance >= best)
                        continue;
                    best = distance;
                    m_CheckBin = bin.Id;
                }
                m_CheckUntil = Time.time + 8f;
                m_KnockUntil = 0f;
            }
            var spot = HidingSpot.Find(m_CheckBin);
            if (!spot)
                return false;
            if (m_KnockUntil <= 0f)
            {
                if (Time.time > m_CheckUntil)
                {
                    m_CheckBin = HideRules.Nowhere;
                    return false;
                }
                if (FlatDistance(transform.position, spot.Inside) > HideRules.GrabRange)
                {
                    GoTo(spot.Exit, .3f);
                    return true;
                }
                m_Agent.ResetPath();
                m_KnockUntil = Time.time + HideRules.BinKnockSeconds;
                director.ServerBang(spot.Id);
            }
            Face(spot.Inside);
            if (Time.time < m_KnockUntil)
                return true;
            m_CheckBin = HideRules.Nowhere;
            if (m_Target.Hideout == spot.Id)
                DragOut(director);
            return Mode != OfficerMode.Chase;
        }

        // ---------------------------------------------------------------- food on the ground

        /// <summary>Host: food landed. Whoever sees or hears it has to go and write it up, unless he just did.</summary>
        internal LureSight ServerSeeLure(int id, Vector3 at)
        {
            if (Mode is not (OfficerMode.Patrol or OfficerMode.Chase) || m_RunnerTarget >= 0 || m_Tackle.Value != TacklePhase.None
                || m_Lure != 0 || !m_Agent.isOnNavMesh || Vector3.Distance(transform.position, at) > HideRules.LureRange)
                return LureSight.Missed;
            var eye = transform.position + Vector3.up * k_EyeHeight;
            var target = at + Vector3.up * .25f;
            if (Physics.Linecast(eye, target, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(transform) && !hit.transform.GetComponentInParent<PlayerHeat>()
                && !hit.transform.GetComponentInParent<OfficerNpc>())
                return LureSight.Missed;
            // On a roof or behind a fence: he can't get to it.
            if (!NavMesh.SamplePosition(at, out var ground, 1.2f, NavMesh.AllAreas))
                return LureSight.Missed;
            if (Time.time < m_WiseUntil)
                return LureSight.Wise;
            ReleasePatrol();
            if (Mode == OfficerMode.Patrol)
                m_CoffeeUntil.Value = 0;
            m_CheckBin = HideRules.Nowhere;
            m_Lure = id;
            m_LureAt = ground.position;
            m_LureUntil = Time.time + HideRules.LureSeconds;
            m_WriteUntil = 0f;
            if (Mode == OfficerMode.Chase && !LookingForPlayer)
            {
                m_LostAt = Time.time; // he took his eyes off you
                m_Escape.Value = 1;
            }
            return LureSight.Fooled;
        }

        /// <summary>Host: on his way to the evidence, or writing it up.</summary>
        bool WriteUpLure()
        {
            if (m_Lure == 0)
                return false;
            var director = HeatDirector.Instance;
            if (Mode == OfficerMode.Chase && m_Target)
                m_Escape.Value = (byte)Mathf.Clamp(Mathf.RoundToInt((Time.time - m_LostAt)
                    / PursuitRules.HideSeconds(m_Target.Heat, Settings) * 100f), 1, 99);
            if (m_WriteUntil <= 0f)
            {
                if (Time.time > m_LureUntil || !director.ServerLureThere(m_Lure))
                {
                    m_Lure = 0;
                    return false;
                }
                if (FlatDistance(transform.position, m_LureAt) > HideRules.LurePickUp)
                {
                    m_Agent.speed = Settings.ChaseSpeed;
                    GoTo(m_LureAt, .3f);
                    return true;
                }
                director.ServerTakeLure(m_Lure);
                ServerFeedDog();
                m_Agent.ResetPath();
                Face(m_LureAt);
                m_WriteUntil = Time.time + HideRules.WriteUpSeconds;
                m_WritingUp.Value = true;
            }
            if (Time.time < m_WriteUntil)
                return true;
            m_WritingUp.Value = false;
            m_Lure = 0;
            m_WiseUntil = Time.time + HideRules.WiseSeconds;
            return false;
        }

        /// <summary>Every peer: bent over his notebook.</summary>
        void ShowWriteUp()
        {
            if (!m_WritingUp.Value)
            {
                if (m_BendingModel)
                    m_BendingModel.YogaPose = -1;
                m_BendingModel = null;
                return;
            }
            if (!m_BendingModel)
                m_BendingModel = GetComponentInChildren<CharacterModel>();
            if (m_BendingModel)
                m_BendingModel.YogaPose = CharacterModel.BendDown;
        }

        // ---------------------------------------------------------------- working together

        /// <summary>Host, while he sees them: straight at them, or ahead of them when a colleague is already closer.</summary>
        Vector3 ChaseGoal(HeatDirector director, float speed)
        {
            var position = m_Target.transform.position;
            var velocity = (position - m_PreviousPosition) / k_ThinkSeconds;
            m_PreviousPosition = position;
            m_SeenFor += k_ThinkSeconds;
            if (m_SeenFor >= HideRules.BackupAfter)
            {
                m_SeenFor = 0f;
                director.ServerCallBackup(m_Target);
            }
            var distance = FlatDistance(transform.position, position);
            var closest = true;
            foreach (var officer in s_All)
                if (officer && officer != this && officer.Mode == OfficerMode.Chase && officer.m_Target == m_Target
                    && FlatDistance(officer.transform.position, position) < distance)
                    closest = false;
            // A jump that big is a teleport, not running.
            if (closest || velocity.sqrMagnitude > 400f)
                return Expected(position);
            var ahead = HideRules.CutOff(position, velocity, distance, speed);
            return NavMesh.SamplePosition(ahead, out var hit, 1.5f, NavMesh.AllAreas) ? hit.position : position;
        }

        /// <summary>Host: where another officer after the same player sees them now.</summary>
        bool ColleagueSees(out Vector3 where)
        {
            foreach (var officer in s_All)
                if (officer && officer != this && officer.Mode == OfficerMode.Chase && officer.m_Target == m_Target && !officer.LookingForPlayer)
                {
                    where = officer.m_LastSeen;
                    return true;
                }
            where = default;
            return false;
        }

        /// <summary>Host, development menu.</summary>
        internal void ServerDebugChase(PlayerHeat player)
        {
            if (Mode == OfficerMode.Patrol)
                StartPlayerChase(player);
        }
    }
}
