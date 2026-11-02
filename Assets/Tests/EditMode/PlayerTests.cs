using NUnit.Framework;

namespace GraveShift.Core.Tests
{
    public class PlayerTests
    {
        [Test]
        public void AHitCostsHealthAndGrantsInvulnerability()
        {
            var vitals = new Vitals(Tuning.PlayerMaxHealth);
            Assert.That(vitals.TryHurt(1), Is.True);
            Assert.That(vitals.Health, Is.EqualTo(Tuning.PlayerMaxHealth - 1));
            Assert.That(vitals.InvulnerableFor, Is.EqualTo(Tuning.HitInvulnerability));

            Assert.That(vitals.TryHurt(1), Is.False, "i-frames ignore the next hit");
            vitals.Tick(Tuning.HitInvulnerability);
            Assert.That(vitals.TryHurt(2), Is.True);
            Assert.That(vitals.Health, Is.EqualTo(Tuning.PlayerMaxHealth - 3));
        }

        [Test]
        public void DeathIsFinal()
        {
            var vitals = new Vitals(2);
            vitals.TryHurt(5);
            Assert.That(vitals.IsDead, Is.True);
            Assert.That(vitals.Health, Is.EqualTo(0));
            Assert.That(vitals.TryHurt(1), Is.False);
        }

        [Test]
        public void HealingStopsAtTheMaximum()
        {
            var vitals = new Vitals(6);
            vitals.TryHurt(3);
            vitals.Heal(10);
            Assert.That(vitals.Health, Is.EqualTo(6));
            vitals.RaiseMax(2, 1);
            Assert.That(vitals.Max, Is.EqualTo(8));
            Assert.That(vitals.Health, Is.EqualTo(7));
        }

        [Test]
        public void ADashMovesFastBrieflyAndProtectsALittleLonger()
        {
            var vitals = new Vitals(Tuning.PlayerMaxHealth);
            var dash = new Dash();
            Assert.That(dash.TryStart(new Vec2(0f, 3f), Tuning.DashCooldown, vitals), Is.True);
            Assert.That(dash.Velocity.Y, Is.EqualTo(Tuning.DashSpeed).Within(1e-4f));
            Assert.That(vitals.InvulnerableFor, Is.EqualTo(Tuning.DashInvulnerability));
            Assert.That(Tuning.DashInvulnerability, Is.GreaterThan(Tuning.DashDuration));

            dash.Tick(Tuning.DashDuration);
            vitals.Tick(Tuning.DashDuration);
            Assert.That(dash.IsActive, Is.False);
            Assert.That(vitals.IsInvulnerable, Is.True, "i-frames outlast the dash itself");
            Assert.That(vitals.TryHurt(1), Is.False);
        }

        [Test]
        public void DashesWaitForTheCooldown()
        {
            var dash = new Dash();
            dash.TryStart(new Vec2(1f, 0f), Tuning.DashCooldown, null);
            dash.Tick(Tuning.DashDuration + Tuning.DashCooldown * 0.5f);
            Assert.That(dash.TryStart(new Vec2(1f, 0f), Tuning.DashCooldown, null), Is.False);
            Assert.That(dash.Readiness, Is.EqualTo(0.5f).Within(1e-3f));
            dash.Tick(Tuning.DashCooldown * 0.5f);
            Assert.That(dash.TryStart(new Vec2(1f, 0f), Tuning.DashCooldown, null), Is.True);
        }

        [Test]
        public void ADashNeedsADirection()
        {
            Assert.That(new Dash().TryStart(Vec2.Zero, Tuning.DashCooldown, null), Is.False);
        }

        [Test]
        public void AHeldTriggerFiresOncePerInterval()
        {
            var trigger = new Trigger();
            Assert.That(trigger.Tick(0.01f, true, Tuning.FireInterval), Is.EqualTo(1), "the first shot is instant");
            Assert.That(trigger.Tick(Tuning.FireInterval * 0.5f, true, Tuning.FireInterval), Is.EqualTo(0));
            Assert.That(trigger.Tick(Tuning.FireInterval * 2f, true, Tuning.FireInterval), Is.EqualTo(2));
            Assert.That(trigger.Tick(1f, false, Tuning.FireInterval), Is.EqualTo(0));
            Assert.That(trigger.Tick(0.01f, true, Tuning.FireInterval), Is.EqualTo(1), "a fresh press fires at once");
        }
    }
}
