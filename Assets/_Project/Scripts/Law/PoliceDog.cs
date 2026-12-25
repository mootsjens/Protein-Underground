using System.Collections.Generic;
using ProteinUnderground.Audio;
using ProteinUnderground.Player;
using ProteinUnderground.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace ProteinUnderground.Law
{
    /// <summary>The dog on an officer's lead. Decoration only: every PC moves its own from what the officer syncs, so nothing that
    /// matters may depend on where it stands.</summary>
    [DefaultExecutionOrder(150)] // after the officer's arms are in place
    internal sealed class PoliceDog : MonoBehaviour
    {
        const float k_Lead = 2.2f, k_Active = 70f;
        const int k_Links = 13;

        OfficerNpc m_Officer;
        CharacterModel m_Handler;
        DogModel m_Model;
        LineRenderer m_Lead;
        Material m_LeadMaterial;
        DogModel.Pose m_Pose;
        Vector3 m_Velocity;
        float m_NextBark, m_BarkAt = -1f, m_NextSniff, m_Idle;
        DogMood m_Was;

        internal static PoliceDog Create(OfficerNpc officer)
        {
            var model = DogModel.Create(DogRules.Name(officer.DogIndex));
            var dog = model.gameObject.AddComponent<PoliceDog>();
            dog.m_Officer = officer;
            dog.m_Model = model;
            dog.transform.SetPositionAndRotation(dog.Reachable(officer.transform.TransformPoint(-.75f, 0, .2f)), officer.transform.rotation);
            dog.m_LeadMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { hideFlags = HideFlags.DontSave };
            dog.m_LeadMaterial.SetColor("_BaseColor", new Color(.32f, .12f, .1f));
            dog.m_LeadMaterial.SetFloat("_Smoothness", 0f); // leather: it doesn't mirror the sky
            var lead = new GameObject("Lead") { hideFlags = HideFlags.DontSave };
            lead.transform.SetParent(dog.transform, false);
            dog.m_Lead = lead.AddComponent<LineRenderer>();
            dog.m_Lead.sharedMaterial = dog.m_LeadMaterial;
            dog.m_Lead.widthMultiplier = .022f;
            dog.m_Lead.positionCount = k_Links;
            dog.m_Lead.numCapVertices = 2;
            dog.m_Lead.generateLightingData = true;
            dog.m_Lead.shadowCastingMode = ShadowCastingMode.Off;
            return dog;
        }

        void OnDestroy()
        {
            if (m_Handler) m_Handler.LeadTo = null;
            if (m_LeadMaterial) Destroy(m_LeadMaterial);
        }

        /// <summary>The nearest spot to there that he can be led to: not through walls, and on the ground.</summary>
        Vector3 Reachable(Vector3 wanted)
        {
            var from = m_Officer.transform.position;
            var offset = wanted - from;
            offset.y = 0f;
            wanted = from + Vector3.ClampMagnitude(offset, k_Lead);
            if (NavMesh.SamplePosition(from, out var start, 1f, NavMesh.AllAreas)
                && NavMesh.Raycast(start.position, wanted, out var edge, NavMesh.AllAreas))
                wanted = edge.position;
            wanted.y = from.y;
            return OnGround(wanted);
        }

        static Vector3 OnGround(Vector3 at)
        {
            // Kerbs, but not somebody's head.
            if (Physics.Raycast(at + Vector3.up * .5f, Vector3.down, out var hit, 1.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && hit.normal.y > .7f && hit.collider is not (CapsuleCollider or CharacterController))
                at.y = hit.point.y;
            return at;
        }

        static Transform Find(ulong clientId)
        {
            var player = clientId == ulong.MaxValue ? null : HeatDirector.FindPlayer(clientId);
            return player ? player.transform : null;
        }

        Transform Suspect(DogMood mood)
        {
            if (mood == DogMood.Scent) return Find(m_Officer.DogScentOf);
            if (mood == DogMood.Chase) return Find(m_Officer.PursuedPlayer);
            if (mood != DogMood.Bark) return null;
            foreach (var player in PlayerHeat.All)
                if (player && player.IsSearched && (player.SearcherPosition - m_Officer.transform.position).sqrMagnitude < 9f)
                    return player.transform;
            return null;
        }

        void LateUpdate()
        {
            if (!m_Officer || !m_Officer.IsSpawned) return;
            float dt = Time.deltaTime;
            var camera = Camera.main;
            if (camera && (camera.transform.position - m_Officer.transform.position).sqrMagnitude > k_Active * k_Active)
            {
                transform.position = m_Officer.transform.position;
                return;
            }
            var mood = m_Officer.DogDoes;
            var suspect = Suspect(mood);
            // A tackled officer slides about and a flattened one lies there: the dog waits next to him.
            bool grounded = m_Officer.Mode == OfficerMode.Down;
            if (mood != m_Was)
            {
                if (mood is DogMood.Chase or DogMood.Bark) m_NextBark = Time.time;
                m_NextSniff = Time.time;
                m_Was = mood;
            }

            // Where to be.
            var handler = m_Officer.transform;
            var at = transform.position;
            var goal = handler.TransformPoint(-.72f, 0f, .3f);
            if (mood == DogMood.Eat) goal = handler.TransformPoint(-.15f, 0f, .75f);
            else if (suspect)
            {
                var to = suspect.position - handler.position;
                to.y = 0f;
                float reach = mood == DogMood.Bark ? Mathf.Max(.7f, to.magnitude - .95f) : Mathf.Clamp(to.magnitude - .8f, .6f, 1.9f);
                var way = to.sqrMagnitude > .01f ? to.normalized : handler.forward;
                // Beside the officer's line, so he doesn't run over his own dog.
                goal = handler.position + way * reach + Vector3.Cross(way, Vector3.up) * (mood == DogMood.Scent ? .25f : .7f);
            }
            goal = Reachable(goal);
            var before = at;
            if ((goal - at).sqrMagnitude > 36f)
            {
                at = goal; // the officer was moved
                m_Velocity = Vector3.zero;
            }
            else
                at = Vector3.SmoothDamp(at, goal, ref m_Velocity, mood is DogMood.Chase ? .12f : .22f, 9.5f, dt);
            // On a lead, whatever the dog thinks about it.
            var slack = at - handler.position;
            slack.y = 0f;
            if (slack.magnitude > k_Lead + .3f)
                at = handler.position + slack.normalized * (k_Lead + .3f);
            at.y = Mathf.Lerp(before.y, goal.y, 1f - Mathf.Exp(-14f * dt));

            var moved = at - before;
            moved.y = 0f;
            float metres = moved.magnitude < 3f ? moved.magnitude : 0f, speed = dt > 0f ? metres / dt : 0f;
            // Its nose stays on them, also when the officer walks on and drags it along backwards.
            var facing = suspect && (mood is DogMood.Bark or DogMood.Scent || speed < .5f) ? suspect.position - at
                : mood == DogMood.Eat || speed < .35f ? handler.forward : moved;
            facing.y = 0f;
            var turn = facing.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(facing) : transform.rotation;
            transform.SetPositionAndRotation(at, Quaternion.Slerp(transform.rotation, turn, 1f - Mathf.Exp(-9f * dt)));

            // What it looks like.
            m_Idle = speed < .2f && mood == DogMood.Heel ? m_Idle + dt : 0f;
            float scent = m_Officer.DogScent;
            bool sit = grounded || m_Idle > 1.2f || (mood == DogMood.Bark && speed < .4f);
            // On an ordinary round it checks the pavement every now and then.
            bool curious = mood == DogMood.Heel && !m_Officer.DogFull && speed > .5f && Mathf.PerlinNoise(Time.time * .35f, m_Officer.DogIndex * 7f) > .56f;
            bool nose = mood == DogMood.Eat || curious || (mood == DogMood.Scent && scent < .75f);
            Ease(ref m_Pose.Sit, sit ? 1f : 0f, 3.5f);
            Ease(ref m_Pose.NoseDown, nose ? 1f : 0f, 3.5f);
            Ease(ref m_Pose.Chew, mood == DogMood.Eat ? 1f : 0f, 5f);
            Ease(ref m_Pose.Wag, mood switch { DogMood.Scent => scent, DogMood.Bark or DogMood.Eat => 1f, _ => m_Officer.DogFull ? .8f : .12f }, 2.5f);
            Sounds(mood, nose);
            float bark = (Time.time - m_BarkAt) / .22f;
            m_Pose.Bark = bark is >= 0f and < 1f ? Mathf.Sin(bark * Mathf.PI) : 0f;
            m_Model.Apply(m_Pose, Vector3.Dot(moved, transform.forward) < 0f ? -metres : metres, dt);
            DrawLead(grounded || m_Officer.Tackling);

            void Ease(ref float value, float target, float rate) => value = Mathf.MoveTowards(value, target, rate * dt);
        }

        void Sounds(DogMood mood, bool nose)
        {
            var audio = GameAudio.Instance;
            if (mood is DogMood.Chase or DogMood.Bark && Time.time >= m_NextBark)
            {
                m_BarkAt = Time.time;
                m_NextBark = Time.time + (mood == DogMood.Chase ? Random.Range(.7f, 1.5f) : Random.Range(.45f, 1.1f));
                audio?.Motion(MotionSound.Bark, .8f, 1.08f - .07f * m_Officer.DogIndex, transform.position + Vector3.up * .7f);
            }
            if (nose && Time.time >= m_NextSniff)
            {
                m_NextSniff = Time.time + Random.Range(.75f, 1.1f);
                bool eating = mood == DogMood.Eat;
                audio?.Motion(eating ? MotionSound.Crunch : MotionSound.Sniff, mood == DogMood.Heel ? .25f : .6f, eating ? .85f : 1f,
                    transform.position + transform.forward * .4f);
            }
        }

        void DrawLead(bool dropped)
        {
            if (!m_Handler) m_Handler = m_Officer.GetComponentInChildren<CharacterModel>();
            var collar = m_Model.Collar;
            if (m_Handler) m_Handler.LeadTo = dropped ? null : collar;
            m_Lead.enabled = m_Handler && !dropped;
            if (!m_Lead.enabled) return;
            var hand = m_Handler.LeadHand;
            // The shorter the distance, the deeper it hangs, but not into the road.
            float sag = Mathf.Clamp((k_Lead - Vector3.Distance(hand, collar)) * .4f, .03f, .32f);
            float floor = Mathf.Min(transform.position.y, m_Officer.transform.position.y) + .05f;
            for (int i = 0; i < k_Links; i++)
            {
                float t = i / (k_Links - 1f);
                var link = Vector3.Lerp(hand, collar, t) + Vector3.down * (sag * 4f * t * (1f - t));
                if (i > 0 && i < k_Links - 1) link = m_Model.OverBody(link);
                link.y = Mathf.Max(link.y, floor);
                m_Lead.SetPosition(i, link);
            }
        }
    }
}
