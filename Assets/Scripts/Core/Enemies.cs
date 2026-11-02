using System;
using System.Collections.Generic;

namespace GraveShift.Core
{
    public enum EnemyKind
    {
        /// <summary>Shambling zombie that walks straight at the player.</summary>
        Walker,
        /// <summary>Fast, fragile ghoul.</summary>
        Runner,
        /// <summary>Keeps its distance and spits aimed fans of bile.</summary>
        Spitter,
        /// <summary>Slow armoured corpse that pulses rings of bullets and bursts when it dies.</summary>
        Bloater,
        /// <summary>The boss every fifth wave: spirals and rings of cursed fire.</summary>
        Lich,
    }

    public enum AttackShape
    {
        None,
        /// <summary>A fan aimed at the player.</summary>
        Spread,
        /// <summary>Evenly spaced bullets all around.</summary>
        Ring,
        /// <summary>A rotating ring fired in quick volleys.</summary>
        Spiral,
    }

    /// <summary>One way an enemy shoots. <see cref="Windup"/> is the telegraph before each volley.</summary>
    public sealed class AttackPattern
    {
        public static readonly AttackPattern None = new AttackPattern(AttackShape.None, 0f, 0, 0f, 0f, 0f);

        public AttackPattern(AttackShape shape, float interval, int bullets, float angleDegrees, float bulletSpeed, float windup)
        {
            Shape = shape;
            Interval = interval;
            Bullets = bullets;
            AngleDegrees = angleDegrees;
            BulletSpeed = bulletSpeed;
            Windup = windup;
        }

        public AttackShape Shape { get; }

        /// <summary>Seconds between volleys.</summary>
        public float Interval { get; }

        public int Bullets { get; }

        /// <summary>Total arc for a spread, turn per volley for a spiral, unused for a ring.</summary>
        public float AngleDegrees { get; }

        public float BulletSpeed { get; }

        public float Windup { get; }

        /// <summary>The bullet directions of volley number <paramref name="volley"/> aimed at <paramref name="aim"/>.</summary>
        public Vec2[] Directions(Vec2 aim, int volley)
        {
            switch (Shape)
            {
                case AttackShape.Spread:
                    return Patterns.Spread(aim, Bullets, Patterns.Radians(AngleDegrees));
                case AttackShape.Ring:
                    // Every other ring is offset by half a step so the safe gaps move.
                    float half = (volley & 1) == 1 ? Patterns.Tau / Math.Max(Bullets, 1) / 2f : 0f;
                    return Patterns.Ring(Bullets, aim.Angle + half);
                case AttackShape.Spiral:
                    return Patterns.Spiral(volley, Bullets, Patterns.Radians(AngleDegrees));
                default:
                    return Array.Empty<Vec2>();
            }
        }
    }

    public sealed class EnemyStats
    {
        public EnemyKind Kind { get; set; }
        public string Name { get; set; }
        public float Health { get; set; }
        public float Speed { get; set; }
        public float Radius { get; set; }
        public float Armor { get; set; }
        public int ContactDamage { get; set; }
        public int Score { get; set; }
        public int Coins { get; set; }

        /// <summary>What the enemy costs from a wave's budget.</summary>
        public int Cost { get; set; }

        /// <summary>The first wave the enemy can appear in.</summary>
        public int FirstWave { get; set; }

        /// <summary>Distance the enemy tries to keep from the player; 0 walks into contact.</summary>
        public float PreferredRange { get; set; }

        public AttackPattern Attack { get; set; } = AttackPattern.None;
        public AttackPattern SecondaryAttack { get; set; } = AttackPattern.None;

        /// <summary>Bullets released in a ring when the enemy dies.</summary>
        public int DeathRing { get; set; }
        public float DeathRingSpeed { get; set; }

        public bool IsBoss => Kind == EnemyKind.Lich;
    }

    public static class EnemyCatalog
    {
        static readonly Dictionary<EnemyKind, EnemyStats> Stats = new Dictionary<EnemyKind, EnemyStats>
        {
            [EnemyKind.Walker] = new EnemyStats
            {
                Kind = EnemyKind.Walker, Name = "Walker", Health = 30f, Speed = 2.3f, Radius = 0.48f,
                ContactDamage = 1, Score = 10, Coins = 1, Cost = 2, FirstWave = 1,
            },
            [EnemyKind.Runner] = new EnemyStats
            {
                Kind = EnemyKind.Runner, Name = "Ghoul", Health = 16f, Speed = 4.6f, Radius = 0.38f,
                ContactDamage = 1, Score = 15, Coins = 1, Cost = 3, FirstWave = 2,
            },
            [EnemyKind.Spitter] = new EnemyStats
            {
                Kind = EnemyKind.Spitter, Name = "Spitter", Health = 42f, Speed = 1.9f, Radius = 0.52f,
                ContactDamage = 1, Score = 25, Coins = 2, Cost = 5, FirstWave = 3, PreferredRange = 7f,
                Attack = new AttackPattern(AttackShape.Spread, 2.3f, 3, 34f, 6.5f, 0.45f),
            },
            [EnemyKind.Bloater] = new EnemyStats
            {
                Kind = EnemyKind.Bloater, Name = "Bloater", Health = 95f, Speed = 1.25f, Radius = 0.78f, Armor = 6f,
                ContactDamage = 2, Score = 40, Coins = 3, Cost = 8, FirstWave = 4,
                Attack = new AttackPattern(AttackShape.Ring, 3.2f, 12, 0f, 4.4f, 0.6f),
                DeathRing = 16, DeathRingSpeed = 5f,
            },
            [EnemyKind.Lich] = new EnemyStats
            {
                Kind = EnemyKind.Lich, Name = "The Lich", Health = 950f, Speed = 1.35f, Radius = 1.05f, Armor = 4f,
                ContactDamage = 2, Score = 500, Coins = 15, Cost = 0, FirstWave = Tuning.BossEvery, PreferredRange = 5.5f,
                Attack = new AttackPattern(AttackShape.Spiral, 0.16f, 3, 13f, 5.2f, 0f),
                SecondaryAttack = new AttackPattern(AttackShape.Ring, 3.6f, 22, 0f, 4f, 0.7f),
                DeathRing = 32, DeathRingSpeed = 6f,
            },
        };

        public static IEnumerable<EnemyKind> Kinds => Stats.Keys;

        public static EnemyStats Of(EnemyKind kind) => Stats[kind];

        /// <summary>Health of an enemy in the given wave: every wave makes the dead a little tougher.</summary>
        public static float HealthAt(EnemyKind kind, int wave) =>
            Stats[kind].Health * (1f + Tuning.EnemyHealthGrowthPerWave * Math.Max(wave - 1, 0));
    }
}
