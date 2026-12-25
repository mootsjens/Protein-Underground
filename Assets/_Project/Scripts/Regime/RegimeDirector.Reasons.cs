using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;

namespace ProteinUnderground.Regime
{
    /// <summary>An active decree's official reason, synced to every player (index into the settings' decree list).</summary>
    public struct DecreeReason : INetworkSerializable, IEquatable<DecreeReason>
    {
        public int Decree;
        public FixedString512Bytes Text;
        /// <summary>The last day it is in force (0: until newer decrees push it out).</summary>
        public int EndsAfterDay;
        /// <summary>How far the crew has got with forcing it out (see <see cref="RepealRules"/>).</summary>
        public int Repeal;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Decree);
            serializer.SerializeValue(ref Text);
            serializer.SerializeValue(ref EndsAfterDay);
            serializer.SerializeValue(ref Repeal);
        }

        public bool Equals(DecreeReason other) => Decree == other.Decree && EndsAfterDay == other.EndsAfterDay && Repeal == other.Repeal && Text.Equals(other.Text);
        public override bool Equals(object obj) => obj is DecreeReason other && Equals(other);
        public override int GetHashCode() => Decree;
    }

    /// <summary>Why the Ministry says it enacted each decree: worked out by the host from what the crew did, said in the broadcast.</summary>
    public partial class RegimeDirector
    {
        const int k_ReasonBytes = 500; // FixedString512Bytes holds 509 bytes of UTF-8

        NetworkList<DecreeReason> m_Reasons;
        // The reason that came with a broadcast, in case it arrives before the synced list does.
        static readonly Dictionary<int, string> s_BroadcastReasons = new Dictionary<int, string>();

        /// <summary>The official reason for an active (or just announced) decree; empty if there is none.</summary>
        public string ReasonFor(int decree)
        {
            if (m_Reasons != null)
            {
                for (var i = 0; i < m_Reasons.Count; i++)
                {
                    if (m_Reasons[i].Decree == decree)
                        return m_Reasons[i].Text.ToString();
                }
            }
            return s_BroadcastReasons.TryGetValue(decree, out var text) ? text : string.Empty;
        }

        public string ReasonFor(DecreeDefinition decree) =>
            decree != null && m_Settings != null ? ReasonFor(m_Settings.Decrees.IndexOf(decree)) : string.Empty;

        /// <summary>The crew's brand on Flexlist, or empty before they name one.</summary>
        internal static string CrewBrand()
        {
            var blend = Powder.BlendDirector.Instance;
            return blend != null && blend.IsSpawned && blend.HasBrand && blend.Brand != blend.Settings.DefaultBrand ? blend.Brand : string.Empty;
        }

        /// <summary>Host: the reason for a decree, from what the crew did since the last one.</summary>
        string ServerReason(int decree, TeamActivity activity)
        {
            var d = GetDecree(decree);
            var catalog = Economy.GameState.Instance != null ? Economy.GameState.Instance.Catalog : null;
            var count = activity != null ? RegimeRules.TriggerCount(d, activity, catalog) : 0;
            return DecreeReasons.For(d, count, CrewBrand(), d != null && d.TriggerProduct != null ? d.TriggerProduct.DisplayName : string.Empty,
                UnityEngine.Random.Range(0, 1000));
        }

        static FixedString512Bytes ToFixed(string text)
        {
            text ??= string.Empty;
            if (System.Text.Encoding.UTF8.GetByteCount(text) > k_ReasonBytes)
            {
                while (text.Length > 0 && System.Text.Encoding.UTF8.GetByteCount(text) > k_ReasonBytes - 3)
                    text = text.Substring(0, text.Length - 1);
                text += "…";
            }
            return new FixedString512Bytes(text);
        }

        /// <summary>Host: records a decree's reason (replacing an older one) and drops reasons for decrees no longer active.</summary>
        void ServerSetReason(int decree, string reason, int endsAfterDay = 0)
        {
            for (var i = m_Reasons.Count - 1; i >= 0; i--)
            {
                if (m_Reasons[i].Decree == decree || !m_Active.Contains(m_Reasons[i].Decree))
                    m_Reasons.RemoveAt(i);
            }
            if (m_Active.Contains(decree))
                m_Reasons.Add(new DecreeReason { Decree = decree, Text = ToFixed(reason), EndsAfterDay = endsAfterDay });
        }

        /// <summary>The last day a decree is in force, or 0 when it lasts until newer decrees push it out.</summary>
        public int EndsAfterDay(int decree)
        {
            if (m_Reasons == null)
                return 0;
            for (var i = 0; i < m_Reasons.Count; i++)
            {
                if (m_Reasons[i].Decree == decree)
                    return m_Reasons[i].EndsAfterDay;
            }
            return 0;
        }

        public int EndsAfterDay(DecreeDefinition decree) =>
            decree != null && m_Settings != null ? EndsAfterDay(m_Settings.Decrees.IndexOf(decree)) : 0;

        void ServerPruneReasons()
        {
            for (var i = m_Reasons.Count - 1; i >= 0; i--)
            {
                if (!m_Active.Contains(m_Reasons[i].Decree))
                    m_Reasons.RemoveAt(i);
            }
        }

        void CaptureReasons(Days.SaveData data)
        {
            data.DecreeReasons = new List<string>();
            data.DecreeEndDays = new List<int>();
            data.DecreeRepealProgress = new List<int>();
            foreach (var decree in ActiveDecrees())
            {
                data.DecreeReasons.Add(ReasonFor(decree));
                data.DecreeEndDays.Add(EndsAfterDay(decree));
                data.DecreeRepealProgress.Add(RepealProgress(decree));
            }
        }

        /// <summary>Host, after the active list is loaded: each decree's saved reason, or a quiet one for older saves.</summary>
        void LoadReasons(Days.SaveData data)
        {
            m_Reasons.Clear();
            for (var i = 0; i < m_Active.Count; i++)
            {
                var decree = m_Active[i];
                var id = GetDecree(decree)?.Id;
                var saved = data.ActiveDecrees != null && data.DecreeReasons != null ? data.ActiveDecrees.IndexOf(id) : -1;
                var reason = saved >= 0 && saved < data.DecreeReasons.Count && !string.IsNullOrWhiteSpace(data.DecreeReasons[saved])
                    ? data.DecreeReasons[saved]
                    : ServerReason(decree, null);
                var ends = saved >= 0 && data.DecreeEndDays != null && saved < data.DecreeEndDays.Count ? data.DecreeEndDays[saved] : 0;
                var repeal = saved >= 0 && data.DecreeRepealProgress != null && saved < data.DecreeRepealProgress.Count ? data.DecreeRepealProgress[saved] : 0;
                m_Reasons.Add(new DecreeReason { Decree = decree, Text = ToFixed(reason), EndsAfterDay = ends, Repeal = repeal });
            }
        }
    }
}
