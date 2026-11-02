using System;
using System.Collections.Generic;
using System.Linq;

namespace GraveShift.Core
{
    /// <summary>One enemy to raise: what, when (seconds after the wave starts) and where on the spawn circle.</summary>
    public readonly struct SpawnOrder
    {
        public SpawnOrder(EnemyKind kind, float time, float angle)
        {
            Kind = kind;
            Time = time;
            Angle = angle;
        }

        public EnemyKind Kind { get; }
        public float Time { get; }

        /// <summary>Radians around the arena centre.</summary>
        public float Angle { get; }

        public Vec2 Position => Vec2.FromAngle(Angle) * Tuning.SpawnRadius;
    }

    public sealed class WavePlan
    {
        public WavePlan(int number, int budget, IReadOnlyList<SpawnOrder> spawns)
        {
            Number = number;
            Budget = budget;
            Spawns = spawns;
        }

        public int Number { get; }
        public int Budget { get; }
        public IReadOnlyList<SpawnOrder> Spawns { get; }
        public bool HasBoss => Spawns.Any(s => EnemyCatalog.Of(s.Kind).IsBoss);
    }

    /// <summary>
    /// Builds each wave from a budget that grows faster than linearly. Enemy types unlock wave by
    /// wave (and always appear in the wave that unlocks them), the boss comes every
    /// <see cref="Tuning.BossEvery"/> waves, and spawns arrive in small packs from one side.
    /// </summary>
    public static class WavePlanner
    {
        static readonly Dictionary<EnemyKind, int> Weights = new Dictionary<EnemyKind, int>
        {
            [EnemyKind.Walker] = 6,
            [EnemyKind.Runner] = 4,
            [EnemyKind.Spitter] = 3,
            [EnemyKind.Bloater] = 2,
        };

        public static int Budget(int wave)
        {
            int n = Math.Max(wave, 1) - 1;
            return 8 + 5 * n + n * n / 2;
        }

        /// <summary>Seconds between packs: shorter every wave, never below 0.3 s.</summary>
        public static float PackInterval(int wave) => Math.Max(0.3f, 1.3f - 0.075f * (Math.Max(wave, 1) - 1));

        public static bool IsBossWave(int wave) => wave > 0 && wave % Tuning.BossEvery == 0;

        public static WavePlan Plan(int wave, Random random)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }
            wave = Math.Max(wave, 1);
            bool boss = IsBossWave(wave);
            int budget = boss ? Budget(wave) / 2 : Budget(wave);

            var picks = new List<EnemyKind>();
            int remaining = budget;
            List<EnemyKind> unlocked = Weights.Keys.Where(k => EnemyCatalog.Of(k).FirstWave <= wave).ToList();
            foreach (EnemyKind fresh in unlocked.Where(k => EnemyCatalog.Of(k).FirstWave == wave))
            {
                picks.Add(fresh);
                remaining -= EnemyCatalog.Of(fresh).Cost;
            }
            while (true)
            {
                List<EnemyKind> affordable = unlocked.Where(k => EnemyCatalog.Of(k).Cost <= remaining).ToList();
                if (affordable.Count == 0)
                {
                    break;
                }
                EnemyKind kind = Weighted(affordable, random);
                picks.Add(kind);
                remaining -= EnemyCatalog.Of(kind).Cost;
            }
            Shuffle(picks, random);

            var spawns = new List<SpawnOrder>();
            float time = Tuning.WaveIntroDelay;
            if (boss)
            {
                spawns.Add(new SpawnOrder(EnemyKind.Lich, time, (float)(Math.PI / 2)));
                time += 2.5f;
            }
            int index = 0;
            while (index < picks.Count)
            {
                int pack = Math.Min(random.Next(1, 5), picks.Count - index);
                float side = (float)(random.NextDouble() * Patterns.Tau);
                for (int i = 0; i < pack; i++)
                {
                    float jitter = (float)(random.NextDouble() - 0.5) * 0.5f;
                    spawns.Add(new SpawnOrder(picks[index + i], time + i * 0.22f, side + jitter));
                }
                index += pack;
                time += PackInterval(wave) * (1f + 0.5f * pack);
            }
            return new WavePlan(wave, budget, spawns);
        }

        static EnemyKind Weighted(List<EnemyKind> kinds, Random random)
        {
            int total = kinds.Sum(k => Weights[k]);
            int roll = random.Next(total);
            foreach (EnemyKind kind in kinds)
            {
                roll -= Weights[kind];
                if (roll < 0)
                {
                    return kind;
                }
            }
            return kinds[kinds.Count - 1];
        }

        static void Shuffle<T>(IList<T> items, Random random)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (items[i], items[j]) = (items[j], items[i]);
            }
        }
    }
}
