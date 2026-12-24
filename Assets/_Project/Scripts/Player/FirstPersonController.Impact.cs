using ProteinUnderground.Audio;
using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.Player
{
    // What a fall and a bite sound and feel like. Every PC works this out for itself, nothing is synced.
    public partial class FirstPersonController
    {
        // The back meets the road when the hop of a tackle ends. The food is at the mouth halfway through the sip.
        public const float SlamDelay = .36f, BiteDelay = .33f;
        float m_SlamAt, m_BiteAt;

        Vector3? EarPoint => IsOwner ? null : transform.position;

        // Two beats: his shoulder now, and the road a moment later.
        void FeelBlow(bool tackled)
        {
            m_SlamAt = Time.time + SlamDelay;
            GameAudio.Instance?.Motion(MotionSound.Blow, tackled ? .8f : .4f, tackled ? 1 : 1.12f, EarPoint);
            if (IsOwner) Rumble.Play(tackled ? RumbleKind.Tackle : RumbleKind.Shove);
        }

        /// <summary>Too strong to go down: he bounces off, and they feel it.</summary>
        internal void ShrugOff()
        {
            GameAudio.Instance?.Motion(MotionSound.Blow, .65f, .92f, EarPoint);
            if (IsOwner) Rumble.Play(RumbleKind.Shrug);
        }

        void UpdateImpacts()
        {
            if (m_SlamAt > 0 && Time.time >= m_SlamAt)
            {
                m_SlamAt = 0;
                GameAudio.Instance?.Motion(MotionSound.Slam, m_Tackled ? .95f : .6f, 1, EarPoint);
            }
            if (m_BiteAt <= 0 || Time.time < m_BiteAt) return;
            m_BiteAt = 0;
            if (KnockedDown || SearchLocked) return;
            var product = GameState.Instance ? GameState.Instance.Catalog.Get(m_ConsumedItem - 1) : null;
            bool drink = product && IsDrink(product.Id);
            GameAudio.Instance?.Motion(drink ? MotionSound.Gulp : MotionSound.Crunch, drink ? .45f : .6f, 1);
            Rumble.Play(drink ? RumbleKind.Gulp : RumbleKind.Bite);
        }

        /// <summary>Goes down in a gulp. Everything else is worth chewing, shell and all.</summary>
        public static bool IsDrink(string product) =>
            product is "milk" or "protein_shake" or "peptides" or "steroids" or "syringes";
    }
}
