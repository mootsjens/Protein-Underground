using System;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Player;
using UnityEngine;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// First-morning onboarding: on day 1, Big Ron (your supplier contact) texts a few tips to every player's
    /// phone at set game times. Local to each player, nothing is synced or saved. A player who joins late only
    /// gets the tips that are still fresh.
    /// </summary>
    public class BigRonHints : MonoBehaviour
    {
        [Serializable]
        public class Hint
        {
            [Range(0f, 24f)] public float Hour;
            [TextArea(2, 5)] public string Text;
        }

        [SerializeField] string m_Sender = "Big Ron";
        [Tooltip("Tips older than this (game minutes) when a player arrives are skipped.")]
        [SerializeField] float m_FreshMinutes = 30f;
        [SerializeField] Hint[] m_Hints =
        {
            new Hint { Hour = 7.05f, Text = "Morning, rookie. Big Ron here. You've got $100 and a garage. First job: Granny Edda's farm, south through the checkpoint gate. She sells eggs and milk. Walk up and press E." },
            new Hint { Hour = 7.15f, Text = "Almost forgot: I lent you $500 to get started. The garage cash is yours, the debt is mine. I want it back by the end of day 7. Pay at my envelope on the garage wall by the noticeboard, bit by bit if you like (E). Pay it off and the upgrade board opens." },
            new Hint { Hour = 7.25f, Text = "Officers take any protein that isn't packed. Buy empty tofu boxes (for eggs) and oat milk cartons (for milk) from the crates in the garage: one per unit. Just carrying them fools nobody. Pack your goods by hand at the garage workbench, or in Granny Edda's kitchen (walk into her farmhouse), so you can pack before the checkpoint (E): pour milk into the cartons, nest eggs under silken tofu. Forgot the wrappers? Edda sells them too, dearer. Sloppy packing gets found, neat packing slips through. Your backpack marks unpacked goods RISKY." },
            new Hint { Hour = 7.5f, Text = "Customers text you orders. Tab opens your phone: accept, haggle +10% or +25%, or decline. Then turn up at the spot inside the time window with the goods and press E on them." },
            new Hint { Hour = 7.8f, Text = "Mind the green uniforms. If an officer sees contraband your heat goes up, and high heat means searches, fines and a night in a cell. The fence gap on the east side skips the checkpoint." },
            new Hint { Hour = 8.1f, Text = "Curfew is 21:00. Be home or in bed in the garage by then, and the day ends with a summary. Spare time? The crate gym makes you Toned: bigger backpack, but more suspicious shoulders. Good luck." },
            new Hint { Hour = 8.4f, Text = "Slow day? Walk up to anyone in town and press E to offer them something. Cheap sells, greedy pays, and some folk would report their own gran, so watch who you ask. Your phone's MAP shows where your customers are waiting." },
            new Hint { Hour = 8.7f, Text = "Every deal makes your name: on time and neatly packed counts extra, happy customers too. Get known and a trucker called Dmitri will text you. He sells whey. Your phone's RANK tab has your goals." },
        };

        bool[] m_Sent;
        bool m_InGame;

        void Update()
        {
            var state = GameState.Instance;
            var inGame = FirstPersonController.Local != null && state != null && state.IsSpawned;
            if (inGame != m_InGame)
            {
                m_InGame = inGame;
                m_Sent = new bool[m_Hints.Length]; // a new game starts the tips again
            }
            if (!inGame || GameClock.DayNumber(state.Now) != 1)
                return;

            var hour = DayRules.HourOfDay(state.Now);
            for (var i = 0; i < m_Hints.Length; i++)
            {
                if (m_Sent[i] || hour < m_Hints[i].Hour)
                    continue;
                m_Sent[i] = true;
                var ageMinutes = (hour - m_Hints[i].Hour) * 60.0;
                if (ageMinutes <= m_FreshMinutes)
                    PhoneController.PushLocalText(m_Sender, m_Hints[i].Text, state.Now);
            }
        }
    }
}
