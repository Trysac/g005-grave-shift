using System.Linq;
using NUnit.Framework;

namespace GraveShift.Core.Tests
{
    public class PatternTests
    {
        const float Eps = 1e-4f;

        [Test]
        public void RingSpacesUnitDirectionsEvenly()
        {
            Vec2[] ring = Patterns.Ring(12, 0.4f);

            Assert.That(ring.Length, Is.EqualTo(12));
            Assert.That(ring.All(d => System.Math.Abs(d.Length - 1f) < Eps));
            Vec2 sum = ring.Aggregate(Vec2.Zero, (a, b) => a + b);
            Assert.That(sum.Length, Is.LessThan(Eps), "an even ring has no net direction");
            Assert.That(ring[0].Angle, Is.EqualTo(0.4f).Within(Eps));
            float step = Patterns.Tau / 12f;
            for (int i = 1; i < ring.Length; i++)
            {
                float cos = Vec2.Dot(ring[i - 1], ring[i]);
                Assert.That(cos, Is.EqualTo((float)System.Math.Cos(step)).Within(Eps));
            }
        }

        [Test]
        public void EmptyPatternsHaveNoBullets()
        {
            Assert.That(Patterns.Ring(0), Is.Empty);
            Assert.That(Patterns.Spread(new Vec2(1f, 0f), 0, 1f), Is.Empty);
        }

        [Test]
        public void SpreadIsCentredOnTheAimAndSpansTheArc()
        {
            var aim = new Vec2(0f, 2f);
            float arc = Patterns.Radians(EnemyCatalog.Of(EnemyKind.Spitter).Attack.AngleDegrees);
            Vec2[] fan = Patterns.Spread(aim, 3, arc);

            Assert.That(fan.Length, Is.EqualTo(3));
            Assert.That(fan[1].X, Is.EqualTo(0f).Within(Eps));
            Assert.That(fan[1].Y, Is.EqualTo(1f).Within(Eps));
            float outer = (float)System.Math.Acos(Vec2.Dot(fan[0], fan[2]));
            Assert.That(outer, Is.EqualTo(arc).Within(Eps));
            Assert.That(fan[0].X, Is.EqualTo(-fan[2].X).Within(Eps), "the fan is symmetric");
        }

        [Test]
        public void ASingleBulletSpreadGoesStraightAtTheAim()
        {
            Vec2[] fan = Patterns.Spread(new Vec2(3f, 4f), 1, 2f);
            Assert.That(fan[0].X, Is.EqualTo(0.6f).Within(Eps));
            Assert.That(fan[0].Y, Is.EqualTo(0.8f).Within(Eps));
        }

        [Test]
        public void SpiralTurnsEveryVolley()
        {
            AttackPattern spiral = EnemyCatalog.Of(EnemyKind.Lich).Attack;
            Vec2[] first = spiral.Directions(Vec2.Zero, 0);
            Vec2[] fourth = spiral.Directions(Vec2.Zero, 3);

            Assert.That(first.Length, Is.EqualTo(spiral.Bullets));
            Assert.That(fourth[0].Angle - first[0].Angle, Is.EqualTo(Patterns.Radians(spiral.AngleDegrees) * 3f).Within(Eps));
        }

        [Test]
        public void AlternateRingsShiftTheirGaps()
        {
            AttackPattern ring = EnemyCatalog.Of(EnemyKind.Bloater).Attack;
            var aim = new Vec2(1f, 0f);
            float even = ring.Directions(aim, 0)[0].Angle;
            float odd = ring.Directions(aim, 1)[0].Angle;
            Assert.That(odd - even, Is.EqualTo(Patterns.Tau / ring.Bullets / 2f).Within(Eps));
        }

        [Test]
        public void TheGunFansExtraBulletsAroundTheAim()
        {
            Assert.That(Patterns.Volley(new Vec2(1f, 0f), 0).Length, Is.EqualTo(1));
            Vec2[] twin = Patterns.Volley(new Vec2(1f, 0f), 2);
            Assert.That(twin.Length, Is.EqualTo(3));
            Assert.That(twin[1].Angle, Is.EqualTo(0f).Within(Eps));
            Assert.That(twin[2].Angle, Is.EqualTo(Patterns.Radians(Tuning.MultishotSpacingDegrees)).Within(Eps));
        }
    }
}
