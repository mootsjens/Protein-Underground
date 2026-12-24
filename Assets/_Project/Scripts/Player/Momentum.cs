using UnityEngine;

namespace ProteinUnderground.Player
{
    /// <summary>
    /// Body weight for whoever is walking around on their own feet. The first steps, turns and sidesteps are quick, because a
    /// sidestep has to beat a flying officer. The weight is in getting from a walk up to a sprint, and in coming to a stop.
    /// </summary>
    public struct Momentum
    {
        /// <summary>Seconds from walking pace to flat out, however fast that is for this player.</summary>
        public const float BuildUp = .5f;
        // Metres per second, per second.
        const float Push = 100, Brake = 32, Air = 18;

        /// <summary>Over the ground, in the world.</summary>
        public Vector3 Velocity;

        /// <summary>Speeds up, turns or slows down for one frame, and returns how far that carries you.</summary>
        /// <param name="wanted">Where the player wants to go, at the speed they'd have in the end.</param>
        /// <param name="walk">Up to this speed there is no build-up.</param>
        /// <param name="grounded">In the air there's little to push against.</param>
        public Vector3 Step(Vector3 wanted, float walk, bool grounded, float dt)
        {
            float top = wanted.magnitude;
            if (top > walk)
            {
                // Build on the speed they really have in this direction, so a sharp turn or a wall starts it over.
                var way = wanted / top;
                float pace = Mathf.Max(walk, Vector3.Dot(Velocity, way)) + (top - walk) / BuildUp * dt;
                wanted = way * Mathf.Min(top, pace);
            }
            var before = Velocity;
            Velocity = Vector3.MoveTowards(before, wanted, (!grounded ? Air : Slowing(before, wanted) ? Brake : Push) * dt);
            return (before + Velocity) * (.5f * dt);
        }

        /// <summary>Something was in the way: drop the speed that went into it, and keep what slides past.</summary>
        public void Blocked(Vector3 meant, Vector3 moved, float dt)
        {
            if (dt <= 0) return;
            var lost = meant - moved;
            lost.y = 0;
            var left = Velocity - lost / dt;
            if (left.sqrMagnitude < Velocity.sqrMagnitude) Velocity = left;
        }

        // Letting go, or easing off in the same direction. A turn is not slowing down.
        static bool Slowing(Vector3 velocity, Vector3 wanted)
        {
            float to = wanted.magnitude, from = velocity.magnitude;
            return to < from && Vector3.Dot(velocity, wanted) >= .8f * to * from;
        }
    }
}
