using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProteinUnderground.Player
{
    public sealed partial class CharacterModel
    {
        float m_PushUntil, m_FallUntil;
        Vector3 m_FallTowards;
        float m_FallHop;
        Quaternion m_FallFrom, m_FallTurn;
        bool m_FaceDown, m_OutOfOwnSight;
        readonly List<Renderer> m_InTheWay = new();

        bool m_HeavyPush, m_Rebuffed;
        readonly Transform[] m_Brows = new Transform[2];
        readonly Vector3[] m_BrowPositions = new Vector3[2];
        readonly Quaternion[] m_BrowRotations = new Quaternion[2];
        Transform m_Smile, m_OpenMouth, m_Teeth;
        float m_ReactionStart, m_ShoutStart, m_CalmAt;
        bool m_Reacting;
        internal bool GestureScowl { get; set; }
        float m_GestureScowlWeight;

        internal void PushForward(bool heavy, bool rebuffed)
        {
            m_HeavyPush = heavy;
            m_Rebuffed = rebuffed;
            m_PushUntil = Time.time + (rebuffed ? .87f : .48f);
            if (rebuffed)
            {
                m_Reacting = true;
                m_ReactionStart = Time.time;
                m_ShoutStart = m_CalmAt = float.PositiveInfinity;
            }
            else if (heavy) m_CalmAt = m_PushUntil;
        }

        internal void ShoutAgain() => m_ShoutStart = Time.time;

        internal void EndReaction()
        {
            if (m_Reacting) m_CalmAt = Time.time + .22f;
        }

        void ApplyOfficerReaction()
        {
            // Skip the surprised beat and shove pose when the officer sees an insult.
            m_GestureScowlWeight = Mathf.MoveTowards(m_GestureScowlWeight, GestureScowl ? 1 : 0, Time.deltaTime * 6);
            bool gesture = m_GestureScowlWeight > 0;
            float awe = Awe;
            m_WasAwed = awe > 0;
            if (!m_OpenMouth)
            {
                m_OpenMouth = Pivot(m_Head, "Shout", new Vector3(0, -.078f, .115f));
                Oval(m_OpenMouth, "Mouth opening", new Color(.16f,.045f,.045f), Vector3.zero, new(.08f,.045f,.014f));
                Oval(m_OpenMouth, "Tongue", Blush, new(0,-.012f,.005f), new(.048f,.012f,.005f));
                m_Teeth = Oval(m_OpenMouth, "Teeth", Cream, new(0,.008f,.006f), new(.064f,.014f,.005f));
            }
            float elapsed = Time.time - m_ReactionStart;
            float fade = m_Reacting ? Mathf.SmoothStep(0, 1, (m_CalmAt - Time.time) / .22f) : 0;
            float anger = awe > 0 ? 0 : gesture ? 1 : Mathf.SmoothStep(0, 1, (elapsed - 1.24f) / .3f);
            float weight = Mathf.Max(m_GestureScowlWeight, Mathf.SmoothStep(0, 1, (elapsed - .19f) / .14f) * fade);
            weight = Mathf.Max(weight, awe);
            float surprise = (1 - anger) * weight;
            float scowl = anger * weight;
            // Match the three stressed vowels of the second call, then hold a clenched jaw.
            float voice = Time.time - m_ShoutStart;
            float Vowel(float center, float width) => Mathf.SmoothStep(1, 0, Mathf.Abs(voice - center) / width);
            float yell = gesture ? 0 : scowl * (.65f * Vowel(.12f,.13f) + .75f * Vowel(.33f,.18f) + Vowel(.8f,.28f));
            for (int i = 0; i < 2; i++)
            {
                int side = i * 2 - 1;
                var brow = m_Brows[i];
                brow.localPosition = m_BrowPositions[i] + new Vector3(-side * .006f * scowl,
                    .014f * surprise - .013f * scowl, .005f * weight);
                brow.localRotation = Quaternion.Slerp(m_BrowRotations[i],
                    Quaternion.Euler(0, side * 24, side * Mathf.Lerp(-103, -57, anger)), weight);
                var eye = m_Eyes[i];
                eye.localScale = Vector3.Lerp(eye.localScale, new Vector3(1.1f, Mathf.Lerp(1.63f,.63f,anger),1), weight);
                if (!gesture && !m_HeavyPush)
                {
                    m_Arms[i].localRotation *= Quaternion.Euler(-12 * scowl, 0, side * (9 * surprise + 5 * scowl));
                    m_Elbows[i].localRotation *= Quaternion.Euler(-32 * scowl, 0, 0);
                    for (int finger = 0; finger < 4; finger++)
                        m_Fingers[i,finger].localRotation *= Quaternion.Euler(-83 * scowl, 0, 0);
                }
            }
            m_Head.localRotation *= Quaternion.Euler(-9 * surprise + 12 * scowl - 8 * yell, 0, 6 * surprise);
            m_Smile.localScale = Vector3.one * (1 - weight);
            Show(m_Smile, weight < .99f);
            m_OpenMouth.localScale = new Vector3(.5f * surprise + scowl - .2f * yell,
                .93f * surprise + .33f * scowl + .95f * yell, weight);
            m_Teeth.localScale = new Vector3(.064f * scowl, .014f + .014f * (1 - yell), .005f);
            Show(m_Teeth, scowl > .01f);
            Show(m_OpenMouth, weight > .01f);
            if (fade <= 0) m_Reacting = false;
        }

        // Never draw something squashed flat: its normals can't be worked out, and bloom turns that one broken pixel into a white flash.
        static void Show(Transform part, bool shown)
        {
            if (part.gameObject.activeSelf != shown) part.gameObject.SetActive(shown);
        }

        internal void BeginFall(Vector3 direction, float until, bool tackled = false)
        {
            FindParts();
            m_FallTowards = direction;
            m_FallHop = tackled ? .16f : 0;
            // In the world, not relative to the player: a search turns them round to the officer while they fall.
            m_FallFrom = transform.rotation;
            // Flat on the back, or on the stomach when it came from behind. On their side, big arms would prop them up.
            m_FaceDown = Vector3.Dot(transform.forward, direction) > .5f;
            m_FallTurn = Quaternion.LookRotation(m_FaceDown ? direction : -direction);
            m_FallUntil = until;
            if (!Wearer || !Wearer.IsOwner) return;
            // The eyes pass through the chest on the way down, and look back over it when lying face down.
            ClearOwnView(false);
            // An arm the camera was showing goes back to the body first, or it would pop into view halfway down.
            if (m_RaisedArms != 0)
            {
                m_RaisedArms = 0;
                ShowInMirror(false);
            }
            m_InTheWay.Clear();
            foreach (var part in m_Parts)
                if (part.shadowCastingMode == ShadowCastingMode.On && (m_FaceDown || part.transform.IsChildOf(m_UpperBody)))
                    m_InTheWay.Add(part);
        }

        /// <summary>Only for the player who fell: leaves nothing but the shadow of what blocks their view.</summary>
        void ClearOwnView(bool clear)
        {
            if (m_OutOfOwnSight == clear) return;
            m_OutOfOwnSight = clear;
            DrawInTheWay(!clear);
        }

        void DrawInTheWay(bool visible)
        {
            foreach (var part in m_InTheWay)
                if (part) part.shadowCastingMode = visible ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
        }

        internal void CancelFall()
        {
            if (m_FallUntil <= 0) return;
            ClearOwnView(false);
            m_Rig.localRotation = Quaternion.identity;
            m_Rig.localPosition = Vector3.zero;
            m_FallUntil = 0;
        }

        void ApplyPatrolPose()
        {
            if (m_Reacting || GestureScowl || m_GestureScowlWeight > 0 || m_WasAwed || Awe > 0) ApplyOfficerReaction();
            if (m_PushUntil > Time.time)
            {
                float duration = m_Rebuffed ? .87f : .48f;
                float elapsed = duration - (m_PushUntil - Time.time);
                float t = Mathf.Clamp01(elapsed / .48f);
                float extend = Mathf.Sin(Mathf.PI * Mathf.Pow(t, .65f));
                float recoil = m_Rebuffed ? Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.22f, duration, elapsed)) : 0;
                float lean = (m_HeavyPush ? 20 : 9) * extend - 12 * recoil;
                // Tilt around the waist so the shirt stays attached to the hips.
                var pivot = Vector3.up * .89f;
                var tilt = Quaternion.Euler(lean, 0, 0);
                m_UpperBody.localPosition += m_UpperBody.localRotation * (pivot - tilt * pivot);
                m_UpperBody.localRotation *= tilt;
                for (int i = 0; i < 2; i++)
                {
                    if (!m_HeavyPush && i == 0) continue;
                    m_Arms[i].localRotation = Quaternion.Slerp(m_Arms[i].localRotation,
                        Quaternion.Euler(-85 - lean, 0, i == 0 ? -6 : 6), extend);
                    m_Elbows[i].localRotation = Quaternion.Euler(-38 * extend * (1 - extend) - 75 * recoil, 0, 0);
                }
            }
            if (m_FallUntil <= 0) return;
            if (Time.time >= m_FallUntil)
            {
                CancelFall();
                return;
            }
            float remaining = m_FallUntil - Time.time, fallen = FirstPersonController.FallDuration - remaining;
            float weight = FirstPersonController.FallWeight(remaining);
            ClearOwnView(m_FaceDown || weight < .97f);
            // Folded over the shoulder that hit them on the way down, and up again through a crouch.
            float fold = Mathf.Sin(Mathf.PI * Mathf.Clamp01(fallen / .43f)) * (m_FallHop > 0 ? 1 : .5f);
            float crouch = Mathf.Sin(Mathf.PI * Mathf.SmoothStep(0, 1, 1 - remaining / .75f));
            var hips = Vector3.up * .84f;
            m_Rig.localRotation = Quaternion.Inverse(transform.rotation)
                * Quaternion.AngleAxis(88 * weight, Vector3.Cross(Vector3.up, m_FallTowards))
                * Quaternion.Slerp(fallen < .6f ? m_FallFrom : transform.rotation, m_FallTurn, weight);
            m_Rig.localPosition = hips - m_Rig.localRotation * hips - Vector3.up * (.61f * weight * weight);

            float pose = Mathf.Max(weight, Mathf.Max(fold, crouch));
            var torso = Quaternion.Slerp(m_UpperBody.localRotation,
                Quaternion.Euler(34 * fold + (m_FaceDown ? 22 : 50) * crouch, 0, 0), pose);
            m_UpperBody.localRotation = torso;
            m_UpperBody.localPosition = Vector3.up * .89f - torso * (Vector3.up * .89f);
            m_Head.localRotation = Quaternion.Slerp(m_Head.localRotation,
                Quaternion.Euler((m_FaceDown ? -30 : 3) * weight + 16 * fold + 10 * crouch, m_FaceDown ? 0 : 16 * weight, 0), pose);
            for (int i = 0; i < 2; i++)
            {
                int side = 2 * i - 1;
                var arm = m_FaceDown ? Quaternion.Euler(-150 * weight + 40 * crouch, 0, side * (30 * weight + 8))
                    : Quaternion.Euler(-75 * fold + 30 * crouch, 0, side * (58 * weight + 8 + side * 9 * weight));
                m_Arms[i].localRotation = Quaternion.Slerp(m_Arms[i].localRotation, arm, pose);
                m_Elbows[i].localRotation = Quaternion.Slerp(m_Elbows[i].localRotation,
                    Quaternion.Euler(-14 - 24 * fold - 22 * crouch, 0, 0), pose);
                // One knee stays up. The other leg lies along the road.
                float thigh = m_FaceDown ? -1 : i == 0 ? -46 : Mathf.Lerp(-6, -2, m_Physique), knee = m_FaceDown ? 9 : i == 0 ? 80 : 4;
                m_Legs[i].localRotation = Quaternion.Slerp(m_Legs[i].localRotation,
                    Quaternion.Euler(Mathf.Lerp(thigh * weight - 40 * fold, -84 - side * 7, crouch), 0, side * 5), pose);
                m_Knees[i].localRotation = Quaternion.Slerp(m_Knees[i].localRotation,
                    Quaternion.Euler(Mathf.Lerp(knee * weight + 30 * fold, 112 + side * 6, crouch), 0, 0), pose);
                m_Ankles[i].localRotation = Quaternion.Slerp(m_Ankles[i].localRotation,
                    Quaternion.Euler((m_FaceDown ? 50 : i == 0 ? -30 : 12) * weight * (1 - crouch) - 24 * crouch, 0, 0), pose);
            }
            // Against a wall there is no room to lie down that way. Slide out from it.
            const float length = .95f;
            if (Physics.Raycast(transform.position + Vector3.up * .3f, m_FallTowards, out var wall, length,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                m_Rig.position -= m_FallTowards * ((length - wall.distance) * weight);
            RestOnRoad(1, m_FallTowards);
            // A tackle takes the feet off the ground for a moment.
            m_Rig.position += Vector3.up * (m_FallHop * Mathf.Sin(Mathf.PI * Mathf.Clamp01(fallen / .36f)));
        }
    }
}
