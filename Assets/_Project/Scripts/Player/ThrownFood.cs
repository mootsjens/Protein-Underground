using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.Player
{
    /// <summary>Food in the air or on the street. Only a picture: the host decides where it lands and who picks it up.</summary>
    internal sealed class ThrownFood : MonoBehaviour
    {
        static readonly Dictionary<int, ThrownFood> s_All = new();

        int m_Id;
        Vector3 m_From, m_To;
        float m_Start, m_Seconds;
        bool m_Down;

        internal static void Create(int id, string product, Vector3 from, Vector3 to, float seconds)
        {
            var go = new GameObject("Thrown food");
            go.transform.position = from;
            go.transform.localScale = Vector3.one * 1.5f;
            var food = go.AddComponent<ThrownFood>();
            food.m_Id = id;
            food.m_From = from;
            food.m_To = to;
            food.m_Start = Time.time;
            food.m_Seconds = Mathf.Max(0.05f, seconds);
            go.AddComponent<HandProp>().Display(product);
            s_All[id] = food;
        }

        internal static void Remove(int id, bool taken)
        {
            if (!s_All.TryGetValue(id, out var food) || !food)
                return;
            if (taken)
                Audio.GameAudio.Instance?.PlayAt(Audio.SoundId.PackTape, food.transform.position);
            Destroy(food.gameObject);
        }

        void OnDestroy() => s_All.Remove(m_Id);

        void Update()
        {
            if (m_Down)
                return;
            var t = Mathf.Clamp01((Time.time - m_Start) / m_Seconds);
            // The same fall as the host's flight, between the same two points.
            var arc = 0.5f * -Physics.gravity.y * m_Seconds * m_Seconds * t * (1f - t);
            transform.SetPositionAndRotation(Vector3.Lerp(m_From, m_To, t) + Vector3.up * arc, Quaternion.Euler(t * 540f, t * 200f, 0f));
            if (t < 1f)
                return;
            m_Down = true;
            transform.SetPositionAndRotation(m_To, Quaternion.Euler(0f, m_Id * 67f, 0f));
            Audio.GameAudio.Instance?.Motion(Audio.MotionSound.Landing, 0.7f, 1.2f, m_To);
        }
    }
}
