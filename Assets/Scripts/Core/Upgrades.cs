using System;
using System.Collections.Generic;
using System.Linq;

namespace GraveShift.Core
{
    public enum UpgradeKind
    {
        RapidFire,
        HeavyRounds,
        TwinShot,
        PiercingRounds,
        SwiftBoots,
        Vitality,
        QuickDash,
        SoulMagnet,
        Mend,
    }

    public sealed class Upgrade
    {
        public Upgrade(UpgradeKind kind, string title, string description, int maxStacks)
        {
            Kind = kind;
            Title = title;
            Description = description;
            MaxStacks = maxStacks;
        }

        public UpgradeKind Kind { get; }
        public string Title { get; }
        public string Description { get; }

        /// <summary>How many times it can be taken in one run; 0 means without limit.</summary>
        public int MaxStacks { get; }
    }

    /// <summary>The upgrades taken in this run, and the effect of taking one.</summary>
    public sealed class Loadout
    {
        readonly Dictionary<UpgradeKind, int> stacks = new Dictionary<UpgradeKind, int>();

        public int StacksOf(UpgradeKind kind) => stacks.TryGetValue(kind, out int count) ? count : 0;

        public int Total => stacks.Values.Sum();

        public bool CanTake(UpgradeKind kind)
        {
            int max = UpgradeCatalog.Of(kind).MaxStacks;
            return max == 0 || StacksOf(kind) < max;
        }

        /// <summary>Applies an upgrade to the stats and vitals; false when it is already maxed.</summary>
        public bool Take(UpgradeKind kind, PlayerStats stats, Vitals vitals)
        {
            if (!CanTake(kind))
            {
                return false;
            }
            stacks[kind] = StacksOf(kind) + 1;
            switch (kind)
            {
                case UpgradeKind.RapidFire:
                    stats.FireInterval *= 0.85f;
                    break;
                case UpgradeKind.HeavyRounds:
                    stats.Damage += 4f;
                    break;
                case UpgradeKind.TwinShot:
                    stats.Multishot += 1;
                    break;
                case UpgradeKind.PiercingRounds:
                    stats.Pierce += 1;
                    break;
                case UpgradeKind.SwiftBoots:
                    stats.MoveSpeed += 0.6f;
                    break;
                case UpgradeKind.Vitality:
                    stats.MaxHealth += 2;
                    vitals.RaiseMax(2, 2);
                    break;
                case UpgradeKind.QuickDash:
                    stats.DashCooldown *= 0.8f;
                    break;
                case UpgradeKind.SoulMagnet:
                    stats.MagnetRadius += 1.5f;
                    break;
                case UpgradeKind.Mend:
                    vitals.Heal(vitals.Max);
                    break;
            }
            return true;
        }
    }

    public static class UpgradeCatalog
    {
        public static readonly IReadOnlyList<Upgrade> All = new[]
        {
            new Upgrade(UpgradeKind.RapidFire, "Rapid Fire", "Shoot 15% faster.", 5),
            new Upgrade(UpgradeKind.HeavyRounds, "Heavy Rounds", "+4 damage per bullet.", 5),
            new Upgrade(UpgradeKind.TwinShot, "Twin Shot", "One more bullet per shot.", 3),
            new Upgrade(UpgradeKind.PiercingRounds, "Piercing Rounds", "Bullets pass through one more enemy.", 3),
            new Upgrade(UpgradeKind.SwiftBoots, "Swift Boots", "Move 10% faster.", 4),
            new Upgrade(UpgradeKind.Vitality, "Vitality", "+2 max health, and heal 2.", 4),
            new Upgrade(UpgradeKind.QuickDash, "Quick Dash", "Dash recharges 20% faster.", 3),
            new Upgrade(UpgradeKind.SoulMagnet, "Soul Magnet", "Pull coins from further away.", 3),
            new Upgrade(UpgradeKind.Mend, "Mend", "Heal to full health.", 0),
        };

        public static Upgrade Of(UpgradeKind kind) => All.First(u => u.Kind == kind);

        /// <summary>
        /// Up to <paramref name="count"/> different upgrades the player can still take, in random order.
        /// Mend is only offered when the player is hurt, or when nothing else is
        /// left, so the shop always has a card that leads on to the next wave.
        /// </summary>
        public static IReadOnlyList<UpgradeKind> Offer(Random random, Loadout loadout, bool hurt, int count = Tuning.UpgradeChoices)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }
            List<UpgradeKind> pool = All.Select(u => u.Kind)
                .Where(k => loadout.CanTake(k) && (k != UpgradeKind.Mend || hurt))
                .ToList();
            if (pool.Count == 0 && count > 0)
            {
                return new[] { UpgradeKind.Mend };
            }
            var offer = new List<UpgradeKind>();
            while (offer.Count < count && pool.Count > 0)
            {
                int index = random.Next(pool.Count);
                offer.Add(pool[index]);
                pool.RemoveAt(index);
            }
            return offer;
        }

        /// <summary>Coins to reroll the offer after <paramref name="rerollsSoFar"/> rerolls in this intermission.</summary>
        public static int RerollCost(int rerollsSoFar) => Tuning.RerollBaseCost + Tuning.RerollCostStep * Math.Max(rerollsSoFar, 0);
    }
}
