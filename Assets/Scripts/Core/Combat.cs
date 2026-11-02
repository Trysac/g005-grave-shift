using System;
using System.Collections.Generic;

namespace GraveShift.Core
{
    public static class Combat
    {
        /// <summary>
        /// Damage left after armour. Keeps the prototype's rule (armour absorbs half its value)
        /// but a hit always deals at least a quarter of its damage, so armour never makes an
        /// enemy immune.
        /// </summary>
        public static float DamageAfterArmor(float damage, float armor)
        {
            if (damage <= 0f)
            {
                return 0f;
            }
            return Math.Max(damage - Math.Max(armor, 0f) / 2f, damage * 0.25f);
        }

        public static bool Overlaps(Vec2 a, float radiusA, Vec2 b, float radiusB)
        {
            float reach = radiusA + radiusB;
            return (a - b).LengthSquared <= reach * reach;
        }
    }

    /// <summary>A round obstacle on the floor (a tombstone, a crypt pillar).</summary>
    public readonly struct Obstacle
    {
        public Obstacle(Vec2 center, float radius)
        {
            Center = center;
            Radius = radius;
        }

        public Vec2 Center { get; }
        public float Radius { get; }
    }

    /// <summary>The circular graveyard: its wall and the graves standing in it.</summary>
    public sealed class Arena
    {
        public Arena(float radius, IReadOnlyList<Obstacle> obstacles)
        {
            Radius = radius;
            Obstacles = obstacles ?? Array.Empty<Obstacle>();
        }

        public float Radius { get; }
        public IReadOnlyList<Obstacle> Obstacles { get; }

        /// <summary>
        /// The standard layout: two staggered rings of graves, leaving the centre and the edge
        /// open so the player always has room to dodge.
        /// </summary>
        public static Arena Graveyard()
        {
            var graves = new List<Obstacle>();
            for (int i = 0; i < 6; i++)
            {
                graves.Add(new Obstacle(Vec2.FromAngle(Patterns.Tau * i / 6f + 0.3f) * 5.2f, 0.55f));
            }
            for (int i = 0; i < 8; i++)
            {
                graves.Add(new Obstacle(Vec2.FromAngle(Patterns.Tau * i / 8f + 0.05f) * 9f, 0.6f));
            }
            return new Arena(Tuning.ArenaRadius, graves);
        }

        /// <summary>Pushes a body of the given radius out of every grave and back inside the wall.</summary>
        public Vec2 Resolve(Vec2 position, float radius)
        {
            foreach (Obstacle grave in Obstacles)
            {
                Vec2 away = position - grave.Center;
                float reach = grave.Radius + radius;
                float distance = away.Length;
                if (distance < reach)
                {
                    Vec2 normal = distance > 1e-4f ? away / distance : new Vec2(1f, 0f);
                    position = grave.Center + normal * reach;
                }
            }
            float limit = Radius - radius;
            return position.Length > limit ? position.Normalized * limit : position;
        }

        /// <summary>True when a bullet at this point is inside a grave or beyond the wall.</summary>
        public bool Blocks(Vec2 point, float radius)
        {
            if (point.Length > Radius + 0.5f)
            {
                return true;
            }
            foreach (Obstacle grave in Obstacles)
            {
                if (Combat.Overlaps(point, radius, grave.Center, grave.Radius))
                {
                    return true;
                }
            }
            return false;
        }
    }

    public static class Steering
    {
        /// <summary>
        /// The direction an enemy wants to walk: straight at the player, or for ranged enemies,
        /// in until <paramref name="preferredRange"/>, back off when crowded and circle in between.
        /// <paramref name="circleSign"/> (+1 or -1) picks the circling direction.
        /// </summary>
        public static Vec2 Desired(Vec2 self, Vec2 player, float preferredRange, float circleSign)
        {
            Vec2 toPlayer = player - self;
            float distance = toPlayer.Length;
            if (distance < 1e-4f)
            {
                return Vec2.Zero;
            }
            Vec2 forward = toPlayer / distance;
            if (preferredRange <= 0f)
            {
                return forward;
            }
            var tangent = new Vec2(-forward.Y, forward.X) * Math.Sign(circleSign == 0f ? 1f : circleSign);
            if (distance > preferredRange * 1.15f)
            {
                return (forward + tangent * 0.25f).Normalized;
            }
            if (distance < preferredRange * 0.75f)
            {
                return (-forward + tangent * 0.4f).Normalized;
            }
            return tangent;
        }

        /// <summary>A push away from neighbours closer than <paramref name="spacing"/>, so packs spread out.</summary>
        public static Vec2 Separation(Vec2 self, IEnumerable<Vec2> neighbours, float spacing)
        {
            Vec2 push = Vec2.Zero;
            foreach (Vec2 other in neighbours)
            {
                Vec2 away = self - other;
                float distance = away.Length;
                if (distance > 1e-4f && distance < spacing)
                {
                    push += away / distance * (1f - distance / spacing);
                }
            }
            return push;
        }
    }
}
