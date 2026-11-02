using System;

namespace GraveShift.Core
{
    /// <summary>Bullet pattern maths: every pattern is a set of unit directions on the floor.</summary>
    public static class Patterns
    {
        public const float Tau = (float)(Math.PI * 2.0);

        public static float Radians(float degrees) => degrees * (float)(Math.PI / 180.0);

        /// <summary><paramref name="count"/> directions evenly around a circle, the first at <paramref name="offset"/> radians.</summary>
        public static Vec2[] Ring(int count, float offset = 0f)
        {
            if (count <= 0)
            {
                return Array.Empty<Vec2>();
            }
            var directions = new Vec2[count];
            for (int i = 0; i < count; i++)
            {
                directions[i] = Vec2.FromAngle(offset + Tau * i / count);
            }
            return directions;
        }

        /// <summary>
        /// A fan of <paramref name="count"/> directions centred on <paramref name="aim"/>, spanning
        /// <paramref name="arc"/> radians from the first to the last. One bullet goes straight at the aim.
        /// </summary>
        public static Vec2[] Spread(Vec2 aim, int count, float arc)
        {
            if (count <= 0)
            {
                return Array.Empty<Vec2>();
            }
            Vec2 forward = aim.LengthSquared > 1e-8f ? aim.Normalized : new Vec2(1f, 0f);
            var directions = new Vec2[count];
            if (count == 1)
            {
                directions[0] = forward;
                return directions;
            }
            float step = arc / (count - 1);
            for (int i = 0; i < count; i++)
            {
                directions[i] = forward.Rotated(-arc / 2f + step * i);
            }
            return directions;
        }

        /// <summary>
        /// One volley of a rotating spiral: <paramref name="arms"/> evenly spaced directions, all
        /// turned by <paramref name="turnPerVolley"/> radians for each volley already fired.
        /// </summary>
        public static Vec2[] Spiral(int volley, int arms, float turnPerVolley) => Ring(arms, volley * turnPerVolley);

        /// <summary>Directions for the player's gun: the aim plus <paramref name="extra"/> bullets fanned around it.</summary>
        public static Vec2[] Volley(Vec2 aim, int extra) =>
            Spread(aim, 1 + Math.Max(extra, 0), Radians(Tuning.MultishotSpacingDegrees) * Math.Max(extra, 0));
    }
}
