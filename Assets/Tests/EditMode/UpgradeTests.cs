using System;
using System.Linq;
using NUnit.Framework;

namespace GraveShift.Core.Tests
{
    public class UpgradeTests
    {
        [Test]
        public void UpgradesChangeTheStats()
        {
            var stats = new PlayerStats();
            var vitals = new Vitals(stats.MaxHealth);
            var loadout = new Loadout();

            loadout.Take(UpgradeKind.RapidFire, stats, vitals);
            loadout.Take(UpgradeKind.HeavyRounds, stats, vitals);
            loadout.Take(UpgradeKind.TwinShot, stats, vitals);
            loadout.Take(UpgradeKind.PiercingRounds, stats, vitals);
            loadout.Take(UpgradeKind.SwiftBoots, stats, vitals);
            loadout.Take(UpgradeKind.QuickDash, stats, vitals);
            loadout.Take(UpgradeKind.SoulMagnet, stats, vitals);

            Assert.That(stats.FireInterval, Is.EqualTo(Tuning.FireInterval * 0.85f).Within(1e-5f));
            Assert.That(stats.Damage, Is.EqualTo(Tuning.BulletDamage + 4f));
            Assert.That(stats.Multishot, Is.EqualTo(1));
            Assert.That(stats.Pierce, Is.EqualTo(1));
            Assert.That(stats.MoveSpeed, Is.EqualTo(Tuning.PlayerSpeed + 0.6f).Within(1e-5f));
            Assert.That(stats.DashCooldown, Is.EqualTo(Tuning.DashCooldown * 0.8f).Within(1e-5f));
            Assert.That(stats.MagnetRadius, Is.EqualTo(Tuning.MagnetRadius + 1.5f).Within(1e-5f));
            Assert.That(loadout.Total, Is.EqualTo(7));
        }

        [Test]
        public void VitalityAndMendHeal()
        {
            var stats = new PlayerStats();
            var vitals = new Vitals(stats.MaxHealth);
            var loadout = new Loadout();
            vitals.TryHurt(4);

            loadout.Take(UpgradeKind.Vitality, stats, vitals);
            Assert.That(vitals.Max, Is.EqualTo(Tuning.PlayerMaxHealth + 2));
            Assert.That(vitals.Health, Is.EqualTo(Tuning.PlayerMaxHealth - 2));

            loadout.Take(UpgradeKind.Mend, stats, vitals);
            Assert.That(vitals.Health, Is.EqualTo(vitals.Max));
        }

        [Test]
        public void MaxedUpgradesCannotBeTakenOrOffered()
        {
            var stats = new PlayerStats();
            var vitals = new Vitals(stats.MaxHealth);
            var loadout = new Loadout();
            int max = UpgradeCatalog.Of(UpgradeKind.TwinShot).MaxStacks;
            for (int i = 0; i < max; i++)
            {
                Assert.That(loadout.Take(UpgradeKind.TwinShot, stats, vitals), Is.True);
            }
            Assert.That(loadout.Take(UpgradeKind.TwinShot, stats, vitals), Is.False);
            Assert.That(stats.Multishot, Is.EqualTo(max));

            for (int seed = 0; seed < 50; seed++)
            {
                Assert.That(UpgradeCatalog.Offer(new Random(seed), loadout, hurt: true), Has.No.Member(UpgradeKind.TwinShot));
            }
        }

        [Test]
        public void OffersAreDistinctAndMendOnlyWhenHurt()
        {
            var loadout = new Loadout();
            for (int seed = 0; seed < 50; seed++)
            {
                var offer = UpgradeCatalog.Offer(new Random(seed), loadout, hurt: false);
                Assert.That(offer.Count, Is.EqualTo(Tuning.UpgradeChoices));
                Assert.That(offer.Distinct().Count(), Is.EqualTo(offer.Count));
                Assert.That(offer, Has.No.Member(UpgradeKind.Mend));
            }
            bool mendSeen = Enumerable.Range(0, 50).Any(seed =>
                UpgradeCatalog.Offer(new Random(seed), loadout, hurt: true).Contains(UpgradeKind.Mend));
            Assert.That(mendSeen, Is.True);
        }

        [Test]
        public void RerollsGetMoreExpensive()
        {
            Assert.That(UpgradeCatalog.RerollCost(0), Is.EqualTo(Tuning.RerollBaseCost));
            Assert.That(UpgradeCatalog.RerollCost(2), Is.EqualTo(Tuning.RerollBaseCost + 2 * Tuning.RerollCostStep));
        }

        [Test]
        public void EveryUpgradeMaxedAtFullHealth_StillOffersACard()
        {
            var stats = new PlayerStats();
            var vitals = new Vitals(stats.MaxHealth);
            var loadout = new Loadout();
            foreach (Upgrade upgrade in UpgradeCatalog.All.Where(u => u.MaxStacks > 0))
            {
                for (int i = 0; i < upgrade.MaxStacks; i++)
                {
                    loadout.Take(upgrade.Kind, stats, vitals);
                }
            }

            var offer = UpgradeCatalog.Offer(new Random(1), loadout, hurt: vitals.Health < vitals.Max);

            // An empty shop had no card to pick and no way on to the next wave.
            Assert.That(offer, Is.EqualTo(new[] { UpgradeKind.Mend }));
        }
    }
}
