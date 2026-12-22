using System.Collections.Generic;
using ProteinUnderground.Audio;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>Birds that wander, feed, run from people and sleep at night. Decoration only: every PC moves its own, so nothing
    /// that matters may depend on where a bird is.</summary>
    public sealed class Flock : MonoBehaviour
    {
        sealed class Member
        {
            public Bird Bird;
            public Vector3 At, Goal;
            public Member Leader;
            public float Yaw, Speed, Wait, GiveUp, Fright, Dip, DipTime, Flap, Sleep, NextCall, NextRipple;
            public bool Indoors;
        }

        const float k_Active = 65;
        static readonly List<Flock> s_All = new();
        readonly List<Member> birds = new();
        FlockKind kind;
        DayNightLighting sky;
        float nextCrow;

        void OnEnable() => s_All.Add(this);
        void OnDisable() => s_All.Remove(this);

        internal void Add(Bird bird, Vector3 at, float yaw, Bird follow = null)
        {
            // Ducklings swim in a line: the first behind its mother, each of the rest behind the one before.
            var leader = follow ? birds.Find(b => b.Bird == follow) : bird.Size < .5f && birds.Count > 0 ? birds[^1] : null;
            birds.Add(new Member { Bird = bird, At = at, Goal = at, Yaw = yaw, Leader = leader });
        }

        /// <summary>Puts everyone in place; in the editor they stay there.</summary>
        internal void Settle(FlockKind flock)
        {
            kind = flock;
            foreach (var b in birds)
            {
                b.At = FlockRules.Keep(kind, b.At);
                b.Wait = Random.Range(0f, 3f);
                b.NextCall = Time.time + Random.Range(2f, 14f);
                Place(b, 0);
            }
            nextCrow = Time.time + 12;
        }

        /// <summary>Something happened to the nest: everyone near it panics, loudly.</summary>
        public static void Alarm(Vector3 at)
        {
            foreach (var flock in s_All)
            {
                var local = flock.transform.InverseTransformPoint(at);
                foreach (var b in flock.birds)
                {
                    if (b.Indoors || (b.At - local).sqrMagnitude > 100) continue;
                    flock.Scare(b, local, 2.6f);
                    b.NextCall = Time.time + Random.Range(0f, .7f);
                }
            }
        }

        void Scare(Member b, Vector3 threat, float seconds)
        {
            b.Fright = Mathf.Max(b.Fright, seconds);
            b.Goal = FlockRules.Escape(kind, b.At, threat, 2.6f);
            b.Wait = 0;
            b.DipTime = 0;
            b.GiveUp = 3;
        }

        void Update()
        {
            var eye = Camera.main;
            if (!eye || (eye.transform.position - transform.TransformPoint(birds.Count > 0 ? birds[0].At : default)).sqrMagnitude > k_Active * k_Active)
                return;
            if (!sky) sky = FindAnyObjectByType<DayNightLighting>();
            float hour = sky ? sky.Hour : 12, dt = Mathf.Min(Time.deltaTime, .1f);
            bool bedtime = FlockRules.Bedtime(hour);
            foreach (var b in birds)
            {
                if (Asleep(b, bedtime)) continue;
                Watch(b);
                Move(b, bedtime, dt);
                Call(b, bedtime, hour);
            }
        }

        bool Asleep(Member b, bool bedtime)
        {
            if (kind != FlockKind.Hens) return false;
            if (b.Indoors)
            {
                if (bedtime) return true;
                b.Indoors = false;
                b.At = FlockRules.HenDoor;
                b.Goal = Wander();
                b.GiveUp = 9;
                b.Bird.gameObject.SetActive(true);
            }
            else if (bedtime && b.Fright <= 0 && Flat(b.At - FlockRules.HenDoor) < .35f)
            {
                b.Indoors = true;
                b.Bird.gameObject.SetActive(false);
                return true;
            }
            return false;
        }

        void Watch(Member b)
        {
            foreach (var player in PlayerHeat.All)
            {
                if (!player) continue;
                var at = transform.InverseTransformPoint(player.transform.position);
                float reach = player.TryGetComponent<FirstPersonController>(out var legs) && (legs.IsHurrying || legs.Riding) ? 3.4f : 1.7f;
                if (Flat(b.At - at) > reach) continue;
                if (b.Fright <= .3f)
                {
                    if (b.Fright <= 0) b.NextCall = Mathf.Min(b.NextCall, Time.time + Random.Range(0f, .3f));
                    Scare(b, at, 1.3f);
                }
            }
        }

        void Move(Member b, bool bedtime, float dt)
        {
            bool hen = kind == FlockKind.Hens, scared = b.Fright > 0;
            b.Fright = Mathf.Max(0, b.Fright - dt);
            b.GiveUp -= dt;
            float pace;
            if (scared) pace = hen ? 3.1f : 1.9f;
            else if (b.Leader != null)
            {
                var lead = b.Leader;
                float gap = lead.Bird.Size > .5f ? .55f : .3f;
                b.Goal = lead.At - Quaternion.Euler(0, lead.Yaw, 0) * Vector3.forward * gap;
                pace = Mathf.Clamp(Flat(b.Goal - b.At) * 1.7f, 0, 1.3f);
                if (pace < .06f) pace = 0;
            }
            else if (hen && bedtime)
            {
                b.Goal = FlockRules.HenDoor;
                pace = .8f;
                b.DipTime = 0;
            }
            else if (b.Wait > 0)
            {
                b.Wait -= dt;
                pace = 0;
                if (!(bedtime && !hen)) Feed(b, dt, hen);
            }
            else
            {
                pace = hen ? .62f : bedtime ? .12f : .42f;
                if (Flat(b.Goal - b.At) < .15f || b.GiveUp <= 0)
                {
                    b.Wait = hen ? Random.Range(1.2f, 5f) : bedtime ? Random.Range(8f, 20f) : Random.Range(.5f, 4f);
                    b.Goal = Wander();
                    b.GiveUp = 9;
                }
            }

            var to = b.Goal - b.At;
            if (pace > 0 && Flat(to) > .03f)
            {
                float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                b.Yaw = Mathf.MoveTowardsAngle(b.Yaw, yaw, dt * (scared ? 620 : hen ? 260 : 130));
                // Turn first, then go.
                pace *= Mathf.Clamp01(1.2f - Mathf.Abs(Mathf.DeltaAngle(b.Yaw, yaw)) / 90);
            }
            else pace = 0;
            b.Speed = Mathf.MoveTowards(b.Speed, pace, dt * (hen ? 9 : 2.4f));
            var before = b.At;
            var next = b.At + Quaternion.Euler(0, b.Yaw, 0) * Vector3.forward * (b.Speed * dt);
            // On the way in or out of the henhouse they cross the edge of the yard.
            bool door = hen && (bedtime || before.z < FlockRules.Yard.yMin);
            b.At = door ? next : FlockRules.Keep(kind, next);
            b.Dip = Mathf.MoveTowards(b.Dip, b.DipTime > 0 ? 1 : 0, dt * (hen ? 7 : 2.6f));
            b.Flap = Mathf.MoveTowards(b.Flap, scared ? 1 : 0, dt * 5);
            b.Sleep = Mathf.MoveTowards(b.Sleep, bedtime && !scared && !hen ? 1 : 0, dt * .8f);
            float moved = Flat(b.At - before);
            if (!hen && moved > 0 && Time.time >= b.NextRipple)
            {
                b.NextRipple = Time.time + (scared ? .16f : .5f);
                WillowPond.Ripple(transform.TransformPoint(b.At), b.Bird.Size * (scared ? .7f : .22f));
            }
            Place(b, dt, moved);
        }

        // Hens peck a few times in a row. Ducks go under now and then.
        static void Feed(Member b, float dt, bool hen)
        {
            b.DipTime -= dt;
            if (hen)
            {
                if (b.DipTime < -.22f && Random.value < dt * 3.4f) b.DipTime = .2f;
            }
            else if (b.Leader == null && b.DipTime < -3 && b.Wait > 2 && Random.value < dt * .5f) b.DipTime = 1.7f;
        }

        Vector3 Wander()
        {
            if (kind == FlockKind.Hens)
            {
                var yard = FlockRules.Yard;
                return new(Random.Range(yard.xMin, yard.xMax), .03f, Random.Range(yard.yMin, yard.yMax));
            }
            var p = Random.insideUnitCircle * 2.6f;
            return FlockRules.Keep(kind, new Vector3(p.x, WillowPond.Level, p.y));
        }

        void Place(Member b, float dt, float moved = 0)
        {
            var p = b.At;
            if (kind == FlockKind.Ducks)
                p.y = WillowPond.Level + .012f * Mathf.Sin(Time.time * 1.7f + b.Bird.Size * 9 + b.At.x) + .05f * b.Flap;
            else
                p.y = .03f + .13f * b.Flap * Mathf.Abs(Mathf.Sin(Time.time * 9 + b.At.x));
            b.Bird.transform.localPosition = p;
            b.Bird.transform.localRotation = Quaternion.Euler(0, b.Yaw, 0);
            b.Bird.Pose(moved, b.Dip, b.Flap, b.Sleep, dt);
        }

        void Call(Member b, bool bedtime, float hour)
        {
            var audio = GameAudio.Instance;
            if (!audio) return;
            var at = b.Bird.transform.position;
            // The rooster is the only one in town who may still raise his voice. Mornings only.
            if (b.Bird.Crows && !bedtime && hour < 11 && Time.time >= nextCrow)
            {
                nextCrow = Time.time + Random.Range(35f, 80f);
                audio.Motion(MotionSound.Crow, .6f, 1, at);
                return;
            }
            if (Time.time < b.NextCall) return;
            bool scared = b.Fright > 0;
            b.NextCall = Time.time + (scared ? Random.Range(.45f, .9f) : Random.Range(7f, 22f));
            if (bedtime && !scared) return;
            bool hen = kind == FlockKind.Hens;
            float small = b.Bird.Size < .5f ? 1.9f : 1;
            audio.Motion(hen ? MotionSound.Cluck : MotionSound.Quack, (scared ? .5f : .26f) / small, small * Random.Range(.93f, 1.08f), at);
        }

        static float Flat(Vector3 v) => Mathf.Sqrt(v.x * v.x + v.z * v.z);
    }
}
