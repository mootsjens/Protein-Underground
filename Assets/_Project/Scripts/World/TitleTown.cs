using System.Collections.Generic;
using ProteinUnderground.Sales;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.World
{
    /// <summary>
    /// The town behind the start screen: the camera drifts slowly over it, evening turns into night and morning, people stroll
    /// and gulls circle. All of it is scenery on this PC, and it's gone as soon as a game starts.
    /// </summary>
    public sealed class TitleTown : MonoBehaviour
    {
        const int k_Strollers = 18, k_Gulls = 9;
        const float k_WalkSpeed = 1.35f, k_WanderHalf = 55f;

        // One slow swing of the camera: where it hangs, how far it drifts, and what it keeps looking at.
        static readonly Vector3 s_Eye = new(-14f, 44f, -98f), s_Drift = new(17f, 3f, 5f), s_LookAt = new(-24f, 0f, 14f);
        const float k_SwingSeconds = 110f;

        // Real seconds and the hour of the day it is by then. Sunset takes its time; the small hours don't.
        static readonly Vector2[] s_Day =
        {
            new(0f, 18.1f), new(130f, 20.6f), new(240f, 29.4f), new(330f, 32.5f), new(450f, 42.1f),
        };

        sealed class Stroller
        {
            public Transform Body;
            public readonly NavMeshPath Path = new();
            public Vector3[] Corners = System.Array.Empty<Vector3>();
            public int Next;
            public float Wait, Speed;
        }

        sealed class Gull
        {
            public Transform Body, Left, Right;
            public Vector3 Centre;
            public float Radius, Speed, Phase;
        }

        readonly List<Stroller> m_Strollers = new();
        readonly List<Gull> m_Gulls = new();
        readonly List<Object> m_Paint = new();
        Camera m_Camera;
        DayNightLighting m_Sky;
        GameObject m_Scenery;
        float m_Seconds;
        bool m_Showing;

        /// <summary>The hour of the day after this many seconds on the start screen, from 0 to 24. It loops.</summary>
        public static float HourAt(float seconds)
        {
            seconds = Mathf.Repeat(seconds, s_Day[^1].x);
            var k = 1;
            while (k < s_Day.Length - 1 && seconds > s_Day[k].x)
                k++;
            var hour = Mathf.Lerp(s_Day[k - 1].y, s_Day[k].y, Mathf.InverseLerp(s_Day[k - 1].x, s_Day[k].x, seconds));
            return Mathf.Repeat(hour, 24f);
        }

        /// <summary>Where the camera is after this many seconds. It never stands still and never jumps.</summary>
        public static Pose ViewAt(float seconds)
        {
            var swing = seconds / k_SwingSeconds * Mathf.PI * 2f;
            var eye = s_Eye + new Vector3(s_Drift.x * Mathf.Sin(swing), s_Drift.y * Mathf.Sin(swing * 0.5f), s_Drift.z * Mathf.Cos(swing));
            return new Pose(eye, Quaternion.LookRotation(s_LookAt - eye));
        }

        public void Show(bool show)
        {
            if (show == m_Showing)
                return;
            m_Showing = show;
            if (show)
                Raise();
            else
                Clear();
        }

        void OnDisable() => Show(false);

        void Raise()
        {
            m_Seconds = 0f;
            m_Sky = FindAnyObjectByType<DayNightLighting>();
            m_Camera = Camera.main;
            m_Scenery = new GameObject("Start screen scenery") { hideFlags = HideFlags.DontSave };
            AddStrollers();
            AddGulls();
            Update();
        }

        void Clear()
        {
            m_Strollers.Clear();
            m_Gulls.Clear();
            if (m_Scenery)
                Destroy(m_Scenery);
            foreach (var paint in m_Paint)
                if (paint)
                    Destroy(paint);
            m_Paint.Clear();
        }

        void Update()
        {
            if (!m_Showing)
                return;
            // Loading a scene can take seconds; the town shouldn't jump ahead by that.
            var step = Mathf.Min(Time.deltaTime, 0.1f);
            m_Seconds += step;
            if (m_Sky)
                m_Sky.TitleHour = HourAt(m_Seconds);
            if (m_Camera)
            {
                var view = ViewAt(m_Seconds);
                m_Camera.transform.SetPositionAndRotation(view.position, view.rotation);
            }
            foreach (var stroller in m_Strollers)
                Walk(stroller, step);
            foreach (var gull in m_Gulls)
                Fly(gull);
        }

        // ================================================================ people

        /// <summary>The real citizens stand still until a game starts, so these are lookalikes in other clothes.</summary>
        void AddStrollers()
        {
            var models = new List<ModularNpc>();
            foreach (var citizen in FindObjectsByType<CitizenNpc>())
                if (citizen.TryGetComponent<ModularNpc>(out var model))
                    models.Add(model);
            if (models.Count == 0)
                return;
            for (var i = 0; i < k_Strollers; i++)
            {
                if (!SomewhereToGo(out var start))
                    continue;
                var like = models[i % models.Count];
                var go = new GameObject("Stroller") { hideFlags = HideFlags.DontSave };
                go.SetActive(false);
                go.transform.SetParent(m_Scenery.transform, false);
                go.transform.SetPositionAndRotation(start, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                var npc = go.AddComponent<ModularNpc>();
                var look = like.appearance;
                look.shirt = Color.HSVToRGB(Random.value, 0.55f, 0.8f);
                npc.appearance = look;
                npc.muscle = like.muscle;
                npc.height = like.height;
                npc.characterMaterial = like.characterMaterial;
                go.SetActive(true);
                m_Strollers.Add(new Stroller { Body = go.transform, Speed = k_WalkSpeed * Random.Range(0.85f, 1.15f), Wait = Random.Range(0f, 1.5f) });
            }
        }

        static bool SomewhereToGo(out Vector3 point)
        {
            for (var tries = 0; tries < 8; tries++)
            {
                var guess = new Vector3(Random.Range(-k_WanderHalf, k_WanderHalf), 0f, Random.Range(-k_WanderHalf, k_WanderHalf));
                if (NavMesh.SamplePosition(guess, out var hit, 3f, NavMesh.AllAreas) && hit.position.y < 1f)
                {
                    point = hit.position;
                    return true;
                }
            }
            point = default;
            return false;
        }

        static void Walk(Stroller who, float step)
        {
            if (who.Next >= who.Corners.Length)
            {
                if ((who.Wait -= step) > 0f)
                    return;
                who.Wait = Random.Range(1f, 5f);
                who.Next = 1;
                who.Corners = SomewhereToGo(out var goal) && NavMesh.CalculatePath(who.Body.position, goal, NavMesh.AllAreas, who.Path)
                    ? who.Path.corners : System.Array.Empty<Vector3>();
                return;
            }
            var way = who.Corners[who.Next] - who.Body.position;
            var stride = who.Speed * step;
            if (way.magnitude <= stride)
            {
                who.Body.position = who.Corners[who.Next++];
                return;
            }
            who.Body.position += way.normalized * stride;
            way.y = 0f;
            if (way.sqrMagnitude > 0.0001f)
                who.Body.rotation = Quaternion.RotateTowards(who.Body.rotation, Quaternion.LookRotation(way), 240f * step);
        }

        // ================================================================ gulls

        void AddGulls()
        {
            const int white = 0xF4F1E6, grey = 0xA9B3BA, beak = 0xEDA739;
            for (var i = 0; i < k_Gulls; i++)
            {
                var body = new GameObject("Gull") { hideFlags = HideFlags.DontSave }.transform;
                body.SetParent(m_Scenery.transform, false);
                var mesh = new FarmMesh(body, m_Paint);
                mesh.Oval(Vector3.zero, new Vector3(0.13f, 0.12f, 0.36f), white);
                mesh.Oval(new Vector3(0f, 0.06f, 0.34f), new Vector3(0.09f, 0.09f, 0.11f), white);
                mesh.Oval(new Vector3(0f, 0.04f, 0.47f), new Vector3(0.025f, 0.025f, 0.08f), beak);
                mesh.Batch("Body");
                var gull = new Gull { Body = body };
                foreach (var side in new[] { -1, 1 })
                {
                    mesh.Oval(new Vector3(0.36f * side, 0f, 0f), new Vector3(0.38f, 0.025f, 0.13f), white);
                    mesh.Oval(new Vector3(0.78f * side, 0f, -0.06f), new Vector3(0.28f, 0.02f, 0.08f), grey);
                    var wing = mesh.Batch("Wing");
                    if (side < 0) gull.Left = wing;
                    else gull.Right = wing;
                }
                mesh.Finish();
                // Three loose groups, each around a spot of its own.
                var group = i % 3;
                gull.Centre = new Vector3(-30f + 26f * group, 25f + 3f * group + 1.2f * (i / 3), -30f + 22f * group);
                gull.Radius = 14f + 5f * group + 2.5f * (i / 3);
                gull.Speed = (group == 1 ? -1f : 1f) * (6f + 0.5f * (i / 3));
                gull.Phase = i * 0.42f + group * 2f;
                m_Gulls.Add(gull);
            }
        }

        void Fly(Gull gull)
        {
            var round = gull.Phase + m_Seconds * gull.Speed / gull.Radius;
            var outward = new Vector3(Mathf.Sin(round), 0f, Mathf.Cos(round));
            var ahead = new Vector3(outward.z, 0f, -outward.x) * Mathf.Sign(gull.Speed);
            gull.Body.SetPositionAndRotation(
                gull.Centre + outward * gull.Radius + Vector3.up * (1.2f * Mathf.Sin(m_Seconds * 0.4f + gull.Phase)),
                Quaternion.LookRotation(ahead) * Quaternion.Euler(0f, 0f, gull.Speed > 0f ? -18f : 18f));
            // A few wingbeats, then a long glide.
            var beating = Mathf.SmoothStep(0f, 1f, Mathf.Sin(m_Seconds * 0.7f + gull.Phase * 3f) * 3f);
            var flap = 8f + 30f * beating * Mathf.Sin(m_Seconds * 9f + gull.Phase * 5f);
            gull.Left.localRotation = Quaternion.Euler(0f, 0f, -flap);
            gull.Right.localRotation = Quaternion.Euler(0f, 0f, flap);
        }
    }
}
