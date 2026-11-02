using System;

namespace GraveShift.Core
{
    /// <summary>The player's upgradable numbers, starting from <see cref="Tuning"/>.</summary>
    public sealed class PlayerStats
    {
        public int MaxHealth { get; set; } = Tuning.PlayerMaxHealth;
        public float MoveSpeed { get; set; } = Tuning.PlayerSpeed;
        public float FireInterval { get; set; } = Tuning.FireInterval;
        public float Damage { get; set; } = Tuning.BulletDamage;
        public float BulletSpeed { get; set; } = Tuning.BulletSpeed;

        /// <summary>Extra bullets fanned around the aimed one.</summary>
        public int Multishot { get; set; }

        /// <summary>Enemies a bullet passes through before it stops.</summary>
        public int Pierce { get; set; }

        public float DashCooldown { get; set; } = Tuning.DashCooldown;
        public float MagnetRadius { get; set; } = Tuning.MagnetRadius;
    }

    /// <summary>Health with invulnerability windows after a hit and during a dash.</summary>
    public sealed class Vitals
    {
        public Vitals(int max)
        {
            Max = Math.Max(max, 1);
            Health = Max;
        }

        public int Health { get; private set; }
        public int Max { get; private set; }
        public float InvulnerableFor { get; private set; }
        public bool IsInvulnerable => InvulnerableFor > 0f;
        public bool IsDead => Health <= 0;

        /// <summary>Applies a hit unless invulnerable or dead. A hit grants the post-hit i-frames.</summary>
        public bool TryHurt(int damage)
        {
            if (damage <= 0 || IsDead || IsInvulnerable)
            {
                return false;
            }
            Health = Math.Max(Health - damage, 0);
            if (!IsDead)
            {
                InvulnerableFor = Tuning.HitInvulnerability;
            }
            return true;
        }

        public void Heal(int amount) => Health = Math.Min(Health + Math.Max(amount, 0), Max);

        public void RaiseMax(int amount, int heal)
        {
            Max += Math.Max(amount, 0);
            Heal(heal);
        }

        /// <summary>Extends (never shortens) the current invulnerability.</summary>
        public void GrantInvulnerability(float seconds) => InvulnerableFor = Math.Max(InvulnerableFor, seconds);

        public void Tick(float dt) => InvulnerableFor = Math.Max(InvulnerableFor - dt, 0f);
    }

    /// <summary>The dodge: a fixed-length burst of speed, then a cooldown.</summary>
    public sealed class Dash
    {
        float cooldownLength = Tuning.DashCooldown;

        public float TimeLeft { get; private set; }
        public float CooldownLeft { get; private set; }
        public Vec2 Direction { get; private set; }
        public bool IsActive => TimeLeft > 0f;
        public bool IsReady => CooldownLeft <= 1e-4f && !IsActive;

        /// <summary>0 right after a dash, 1 when the next one is ready.</summary>
        public float Readiness => cooldownLength <= 0f ? 1f : 1f - Math.Min(CooldownLeft / cooldownLength, 1f);

        public Vec2 Velocity => IsActive ? Direction * Tuning.DashSpeed : Vec2.Zero;

        /// <summary>Starts a dash along <paramref name="direction"/> and grants its i-frames.</summary>
        public bool TryStart(Vec2 direction, float cooldown, Vitals vitals)
        {
            if (!IsReady || direction.LengthSquared < 1e-6f)
            {
                return false;
            }
            Direction = direction.Normalized;
            TimeLeft = Tuning.DashDuration;
            cooldownLength = cooldown;
            CooldownLeft = cooldown + Tuning.DashDuration;
            vitals?.GrantInvulnerability(Tuning.DashInvulnerability);
            return true;
        }

        public void Tick(float dt)
        {
            TimeLeft = Math.Max(TimeLeft - dt, 0f);
            CooldownLeft = Math.Max(CooldownLeft - dt, 0f);
        }
    }

    /// <summary>A repeating trigger: fires at most once per interval while held.</summary>
    public sealed class Trigger
    {
        float wait;

        /// <summary>Advances time and returns how many shots the held trigger releases this step.</summary>
        public int Tick(float dt, bool held, float interval)
        {
            interval = Math.Max(interval, 0.02f);
            wait -= dt;
            if (!held)
            {
                wait = Math.Max(wait, 0f);
                return 0;
            }
            int shots = 0;
            while (wait <= 0f)
            {
                shots++;
                wait += interval;
            }
            return shots;
        }

        public void Reset() => wait = 0f;
    }
}
