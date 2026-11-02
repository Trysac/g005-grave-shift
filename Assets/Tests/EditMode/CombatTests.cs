using System.Linq;
using NUnit.Framework;

namespace GraveShift.Core.Tests
{
    public class CombatTests
    {
        const float Eps = 1e-4f;

        [Test]
        public void ArmorAbsorbsHalfItsValue()
        {
            float armor = EnemyCatalog.Of(EnemyKind.Bloater).Armor;
            Assert.That(Combat.DamageAfterArmor(Tuning.BulletDamage, armor), Is.EqualTo(Tuning.BulletDamage - armor / 2f));
            Assert.That(Combat.DamageAfterArmor(Tuning.BulletDamage, 0f), Is.EqualTo(Tuning.BulletDamage));
        }

        [Test]
        public void ArmorNeverBlocksMoreThanThreeQuarters()
        {
            Assert.That(Combat.DamageAfterArmor(10f, 100f), Is.EqualTo(2.5f));
            Assert.That(Combat.DamageAfterArmor(0f, 4f), Is.EqualTo(0f));
        }

        [Test]
        public void CirclesOverlapWhenTheirEdgesTouch()
        {
            Assert.That(Combat.Overlaps(Vec2.Zero, 0.5f, new Vec2(1f, 0f), 0.5f), Is.True);
            Assert.That(Combat.Overlaps(Vec2.Zero, 0.5f, new Vec2(1.01f, 0f), 0.5f), Is.False);
        }

        [Test]
        public void BodiesArePushedOutOfGravesAndKeptInsideTheWall()
        {
            Arena arena = Arena.Graveyard();
            Obstacle grave = arena.Obstacles[0];
            Vec2 resolved = arena.Resolve(grave.Center + new Vec2(0.1f, 0f), Tuning.PlayerRadius);
            Assert.That(Vec2.Distance(resolved, grave.Center), Is.EqualTo(grave.Radius + Tuning.PlayerRadius).Within(Eps));

            Vec2 outside = arena.Resolve(new Vec2(40f, 0f), Tuning.PlayerRadius);
            Assert.That(outside.Length, Is.EqualTo(Tuning.ArenaRadius - Tuning.PlayerRadius).Within(Eps));
        }

        [Test]
        public void TheGraveyardLeavesTheCentreAndTheSpawnRingOpen()
        {
            Arena arena = Arena.Graveyard();
            Assert.That(arena.Blocks(Vec2.Zero, Tuning.PlayerRadius), Is.False);
            foreach (Obstacle grave in arena.Obstacles)
            {
                Assert.That(grave.Center.Length + grave.Radius, Is.LessThan(Tuning.SpawnRadius - 1f));
            }
        }

        [Test]
        public void GravesAndTheWallStopBullets()
        {
            Arena arena = Arena.Graveyard();
            Assert.That(arena.Blocks(arena.Obstacles[3].Center, Tuning.EnemyBulletRadius), Is.True);
            Assert.That(arena.Blocks(new Vec2(0f, Tuning.ArenaRadius + 1f), Tuning.BulletRadius), Is.True);
        }

        [Test]
        public void MeleeEnemiesWalkStraightAtThePlayer()
        {
            Vec2 desired = Steering.Desired(Vec2.Zero, new Vec2(0f, 5f), 0f, 1f);
            Assert.That(desired.X, Is.EqualTo(0f).Within(Eps));
            Assert.That(desired.Y, Is.EqualTo(1f).Within(Eps));
        }

        [Test]
        public void RangedEnemiesCloseInBackOffAndCircle()
        {
            float range = EnemyCatalog.Of(EnemyKind.Spitter).PreferredRange;
            var player = new Vec2(0f, 0f);
            Assert.That(Steering.Desired(new Vec2(0f, -range * 2f), player, range, 1f).Y, Is.GreaterThan(0f), "approach from far");
            Assert.That(Steering.Desired(new Vec2(0f, -range * 0.5f), player, range, 1f).Y, Is.LessThan(0f), "back off when close");
            Vec2 circle = Steering.Desired(new Vec2(0f, -range), player, range, 1f);
            Assert.That(Vec2.Dot(circle, new Vec2(0f, 1f)), Is.EqualTo(0f).Within(Eps), "circle at the preferred range");
        }

        [Test]
        public void SeparationPushesAwayFromCloseNeighboursOnly()
        {
            Vec2 push = Steering.Separation(Vec2.Zero, new[] { new Vec2(0.5f, 0f), new Vec2(5f, 0f), Vec2.Zero }, 1f);
            Assert.That(push.X, Is.LessThan(0f));
            Assert.That(push.Y, Is.EqualTo(0f).Within(Eps));
            Assert.That(Steering.Separation(Vec2.Zero, Enumerable.Empty<Vec2>(), 1f), Is.EqualTo(Vec2.Zero));
        }
    }
}
