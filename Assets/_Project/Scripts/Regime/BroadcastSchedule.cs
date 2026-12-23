using System;
using System.Collections.Generic;

namespace ProteinUnderground.Regime
{
    /// <summary>
    /// The Ministry's programme, pure: a pause (the screens show their slogans), a film, a pause, the next film. Every round shows
    /// each film once, in a new order. It depends only on the shared network clock and the game's seed, so every player sees the
    /// same film at the same moment.
    /// </summary>
    public sealed class BroadcastSchedule
    {
        public readonly struct Slot
        {
            /// <summary>Which film is on, or -1 during a pause.</summary>
            public readonly int Film;
            /// <summary>How far into the film, in seconds.</summary>
            public readonly double At;
            /// <summary>Counts every film ever shown, so a repeat is not mistaken for the same showing. -1 during a pause.</summary>
            public readonly long Showing;

            public Slot(int film, double at, long showing)
            {
                Film = film;
                At = at;
                Showing = showing;
            }
        }

        public static readonly Slot Pause = new Slot(-1, 0, -1);

        readonly double[] m_Lengths;
        readonly double m_Pause, m_Round;
        readonly int[] m_Order;
        long m_OrderedRound = -1;

        public int Seed { get; }

        public BroadcastSchedule(IReadOnlyList<double> lengths, double pauseSeconds, int seed)
        {
            m_Lengths = new double[lengths != null ? lengths.Count : 0];
            m_Order = new int[m_Lengths.Length];
            m_Pause = Math.Max(0, pauseSeconds);
            Seed = seed;
            for (var i = 0; i < m_Lengths.Length; i++)
            {
                m_Lengths[i] = Math.Max(0, lengths[i]);
                m_Round += m_Pause + m_Lengths[i];
            }
        }

        public Slot SlotAt(double now)
        {
            if (m_Round <= 0 || now < 0 || double.IsNaN(now))
                return Pause;
            var round = (long)Math.Floor(now / m_Round);
            if (round != m_OrderedRound)
            {
                Order(round);
                m_OrderedRound = round;
            }
            var t = now - round * m_Round;
            for (var i = 0; i < m_Order.Length; i++)
            {
                if (t < m_Pause)
                    return Pause;
                t -= m_Pause;
                var length = m_Lengths[m_Order[i]];
                if (t < length)
                    return new Slot(m_Order[i], t, round * m_Order.Length + i);
                t -= length;
            }
            return Pause;
        }

        /// <summary>This round's order. A round never opens with the film the last one closed with.</summary>
        void Order(long round)
        {
            if (m_Order.Length < 3)
            {
                for (var i = 0; i < m_Order.Length; i++)
                    m_Order[i] = i;
                return;
            }
            var closing = -1;
            if (round > 0)
            {
                Shuffle(round - 1);
                closing = m_Order[m_Order.Length - 1];
            }
            Shuffle(round);
            // Swapping the first two leaves the last alone, so the next round still knows what this one closes with.
            if (m_Order[0] == closing)
                (m_Order[0], m_Order[1]) = (m_Order[1], m_Order[0]);
        }

        // Our own numbers rather than System.Random, so that every machine is sure to deal the same order.
        void Shuffle(long round)
        {
            for (var i = 0; i < m_Order.Length; i++)
                m_Order[i] = i;
            unchecked
            {
                var state = (uint)Seed * 2654435761u ^ (uint)round * 2246822519u ^ 0x9E3779B9u;
                for (var i = m_Order.Length - 1; i > 0; i--)
                {
                    state += 0x9E3779B9u;
                    var x = state;
                    x = (x ^ (x >> 16)) * 0x85EBCA6Bu;
                    x = (x ^ (x >> 13)) * 0xC2B2AE35u;
                    x ^= x >> 16;
                    var j = (int)(x % (uint)(i + 1));
                    (m_Order[i], m_Order[j]) = (m_Order[j], m_Order[i]);
                }
            }
        }
    }
}
