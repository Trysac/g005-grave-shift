using System;
using System.Linq;
using NUnit.Framework;

namespace GraveShift.Core.Tests
{
    public class WaveTests
    {
        static int Cost(WavePlan plan) => plan.Spawns.Sum(s => EnemyCatalog.Of(s.Kind).Cost);

        [Test]
        public void TheBudgetGrowsFasterEveryWave()
        {
            int previousStep = 0;
            for (int wave = 2; wave <= 20; wave++)
            {
                int step = WavePlanner.Budget(wave) - WavePlanner.Budget(wave - 1);
                Assert.That(step, Is.GreaterThanOrEqualTo(previousStep), $"wave {wave}");
                Assert.That(step, Is.GreaterThan(0));
                previousStep = step;
            }
        }

        [Test]
        public void PacksArriveFasterUntilAFloor()
        {
            Assert.That(WavePlanner.PackInterval(2), Is.LessThan(WavePlanner.PackInterval(1)));
            Assert.That(WavePlanner.PackInterval(40), Is.EqualTo(0.3f));
        }

        [Test]
        public void TheFirstWaveIsOnlyWalkers()
        {
            WavePlan plan = WavePlanner.Plan(1, new Random(1));
            Assert.That(plan.Spawns, Is.Not.Empty);
            Assert.That(plan.Spawns.All(s => s.Kind == EnemyKind.Walker));
        }

        [Test]
        public void EachEnemyTypeAppearsInTheWaveThatUnlocksIt()
        {
            foreach (EnemyKind kind in new[] { EnemyKind.Runner, EnemyKind.Spitter, EnemyKind.Bloater })
            {
                int wave = EnemyCatalog.Of(kind).FirstWave;
                for (int seed = 0; seed < 20; seed++)
                {
                    WavePlan plan = WavePlanner.Plan(wave, new Random(seed));
                    Assert.That(plan.Spawns.Any(s => s.Kind == kind), $"{kind} in wave {wave}, seed {seed}");
                    Assert.That(plan.Spawns.All(s => EnemyCatalog.Of(s.Kind).FirstWave <= wave));
                }
            }
        }

        [Test]
        public void WavesSpendTheirBudgetWithoutOverspending()
        {
            for (int wave = 1; wave <= 15; wave++)
            {
                WavePlan plan = WavePlanner.Plan(wave, new Random(wave * 7));
                int cost = Cost(plan);
                int cheapest = EnemyCatalog.Of(EnemyKind.Walker).Cost;
                Assert.That(cost, Is.LessThanOrEqualTo(plan.Budget), $"wave {wave}");
                Assert.That(cost, Is.GreaterThan(plan.Budget - cheapest), $"wave {wave} left budget unspent");
            }
        }

        [Test]
        public void TheLichComesEveryFifthWaveAlone()
        {
            for (int wave = 1; wave <= 15; wave++)
            {
                WavePlan plan = WavePlanner.Plan(wave, new Random(3));
                int liches = plan.Spawns.Count(s => s.Kind == EnemyKind.Lich);
                Assert.That(liches, Is.EqualTo(wave % Tuning.BossEvery == 0 ? 1 : 0), $"wave {wave}");
                Assert.That(plan.HasBoss, Is.EqualTo(liches == 1));
            }
            Assert.That(WavePlanner.Plan(5, new Random(3)).Budget, Is.EqualTo(WavePlanner.Budget(5) / 2), "the boss replaces half the crowd");
        }

        [Test]
        public void SpawnsAreOrderedOnTheSpawnCircleAfterTheIntro()
        {
            WavePlan plan = WavePlanner.Plan(8, new Random(11));
            Assert.That(plan.Spawns.First().Time, Is.GreaterThanOrEqualTo(Tuning.WaveIntroDelay));
            for (int i = 1; i < plan.Spawns.Count; i++)
            {
                Assert.That(plan.Spawns[i].Time, Is.GreaterThan(plan.Spawns[i - 1].Time));
            }
            Assert.That(plan.Spawns.All(s => Math.Abs(s.Position.Length - Tuning.SpawnRadius) < 1e-3f));
        }

        [Test]
        public void TheSameSeedPlansTheSameWave()
        {
            WavePlan a = WavePlanner.Plan(6, new Random(42));
            WavePlan b = WavePlanner.Plan(6, new Random(42));
            Assert.That(a.Spawns.Select(s => (s.Kind, s.Time, s.Angle)), Is.EqualTo(b.Spawns.Select(s => (s.Kind, s.Time, s.Angle))));
        }

        [Test]
        public void EnemiesGetToughterEveryWave()
        {
            Assert.That(EnemyCatalog.HealthAt(EnemyKind.Walker, 1), Is.EqualTo(EnemyCatalog.Of(EnemyKind.Walker).Health));
            Assert.That(EnemyCatalog.HealthAt(EnemyKind.Walker, 11),
                Is.EqualTo(EnemyCatalog.Of(EnemyKind.Walker).Health * (1f + 10 * Tuning.EnemyHealthGrowthPerWave)).Within(1e-3f));
        }
    }
}
