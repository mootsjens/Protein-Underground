using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>An upright box nobody can see through: a town wall, a hedge or the body of a house.</summary>
    public readonly struct SolidBox
    {
        readonly Vector3 m_Center, m_Half;
        readonly float m_Sin, m_Cos;

        public SolidBox(Vector3 center, Vector3 size, float yaw)
        {
            // What stands on the ground goes on into it: the far end of a shadow is looked for just below the road.
            var foot = center.y - size.y * .5f;
            if (foot < .2f && foot > -1f)
            {
                center.y -= (foot + 1f) * .5f;
                size.y += foot + 1f;
            }
            m_Center = center;
            m_Half = size * .5f;
            m_Sin = Mathf.Sin(yaw * Mathf.Deg2Rad);
            m_Cos = Mathf.Cos(yaw * Mathf.Deg2Rad);
        }

        /// <summary>The box is somewhere on the straight line between the eye and the point. From inside you see right through its walls.</summary>
        public bool Between(Vector3 eye, Vector3 point)
        {
            float x = eye.x - m_Center.x, z = eye.z - m_Center.z, dx = point.x - eye.x, dz = point.z - eye.z;
            float enter = 0f, leave = 1f;
            // Seen from the box, which may be turned.
            return Slab(x * m_Cos - z * m_Sin, dx * m_Cos - dz * m_Sin, m_Half.x, ref enter, ref leave)
                && Slab(x * m_Sin + z * m_Cos, dx * m_Sin + dz * m_Cos, m_Half.z, ref enter, ref leave)
                && Slab(eye.y - m_Center.y, point.y - eye.y, m_Half.y, ref enter, ref leave)
                && enter > 0f;
        }

        static bool Slab(float from, float way, float half, ref float enter, ref float leave)
        {
            if (way > -1e-6f && way < 1e-6f) return from >= -half && from <= half;
            float a = (-half - from) / way, b = (half - from) / way;
            if (a > b) (a, b) = (b, a);
            if (a > enter) enter = a;
            if (b < leave) leave = b;
            return enter <= leave;
        }
    }

    /// <summary>
    /// Can any of a person be seen from here (pure)? What one solid box hides is a convex space, so when it hides every corner
    /// of the room somebody takes up, it hides all of them. Two boxes that each hide a half don't count: then they're drawn.
    /// </summary>
    public static class Sightlines
    {
        /// <summary>The room around the feet: enough for a fall, spread arms, a tall hat and whatever they carry.</summary>
        public const float Reach = 2f, Tall = 2.8f;
        /// <summary>A little past the render pipeline's shadow distance (50 m).</summary>
        public const float ShadowRange = 56f;
        /// <summary>The body and the far end of its shadow.</summary>
        public const int Corners = 12;
        /// <summary>One pixel from corner to corner is a dot of about half a pixel.</summary>
        const float k_Pixels = 1f, k_Smallest = .03f;
        /// <summary>A height inside the ground, and a little more than half the width of a shaft that goes through it.</summary>
        const float k_Under = -1f, k_Shaft = 1.2f;

        /// <summary>The smallest part (corner to corner, metres) that still covers a pixel or so from this far away. Everything close by counts.</summary>
        public static float SmallestSeen(float distance, float fieldOfView, int screenHeight)
        {
            var pixel = 2f * Mathf.Tan(fieldOfView * .5f * Mathf.Deg2Rad) * Mathf.Max(0f, distance - Reach) / Mathf.Max(1, screenHeight);
            var size = pixel * k_Pixels;
            return size < k_Smallest ? 0f : size;
        }

        /// <summary>The corners of the room somebody takes up. With a sun (the way its light goes), also where their shadow ends.</summary>
        public static int Outline(Vector3 feet, Vector3? sun, Vector3[] into)
        {
            var count = 0;
            for (var x = -1; x <= 1; x += 2)
            for (var z = -1; z <= 1; z += 2)
            {
                into[count++] = feet + new Vector3(x * Reach, 0f, z * Reach);
                into[count++] = feet + new Vector3(x * Reach, Tall, z * Reach);
            }
            if (sun is not { } light || light.y > -.01f) return count;
            // Down to just under the ground: the road isn't flat everywhere.
            for (var i = 1; i < 8; i += 2)
                into[count++] = into[i] + light * ((Tall + .5f) / -light.y);
            return count;
        }

        /// <summary>One of the boxes hides every corner. <paramref name="last"/> is the box that did it, tried first the next time.</summary>
        public static bool Hidden(Vector3 eye, Vector3[] corners, int count, List<SolidBox> boxes, ref int last)
        {
            if (last >= 0 && last < boxes.Count && Hides(boxes[last], eye, corners, count)) return true;
            for (var i = 0; i < boxes.Count; i++)
            {
                if (i == last || !Hides(boxes[i], eye, corners, count)) continue;
                last = i;
                return true;
            }
            last = -1;
            return false;
        }

        static bool Hides(in SolidBox box, Vector3 eye, Vector3[] corners, int count)
        {
            for (var i = 0; i < count; i++)
                if (!box.Between(eye, corners[i])) return false;
            return true;
        }

        /// <summary>The ground is between them: one is in the sewers and the other isn't, and no line of sight goes through a grate.</summary>
        public static bool GroundBetween(Vector3 eye, Vector3[] corners)
        {
            if (eye.y < k_Under == corners[0].y < k_Under) return false;
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            for (var i = 0; i < 8; i++)
            {
                var through = Vector3.LerpUnclamped(eye, corners[i], (k_Under - eye.y) / (corners[i].y - eye.y));
                min = Vector2.Min(min, new Vector2(through.x, through.z));
                max = Vector2.Max(max, new Vector2(through.x, through.z));
            }
            for (var i = 0; i < Sewers.Grates.Length; i++)
            {
                var grate = Sewers.GratePoint(i);
                if (grate.x > min.x - k_Shaft && grate.x < max.x + k_Shaft && grate.z > min.y - k_Shaft && grate.z < max.y + k_Shaft) return false;
            }
            return true;
        }
    }
}
