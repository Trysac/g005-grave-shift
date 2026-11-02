namespace GraveShift.Core
{
    /// <summary>
    /// Every number that shapes how the game plays, in one place. The game and the tests both
    /// read these, so a tuning change is covered by the same tests that ship with it.
    /// Distances are in metres, times in seconds.
    /// </summary>
    public static class Tuning
    {
        // Arena
        public const float ArenaRadius = 13f;
        public const float SpawnRadius = 12.4f;

        // Player
        public const int PlayerMaxHealth = 6;
        public const float PlayerRadius = 0.42f;
        public const float PlayerSpeed = 6.2f;
        public const float HitInvulnerability = 1.1f;

        // Dash: a short burst of speed with a slightly longer window of invulnerability.
        public const float DashSpeed = 21f;
        public const float DashDuration = 0.17f;
        public const float DashInvulnerability = 0.3f;
        public const float DashCooldown = 0.85f;

        // Player weapon
        public const float FireInterval = 0.15f;
        public const float BulletDamage = 10f;
        public const float BulletSpeed = 19f;
        public const float BulletRange = 15f;
        public const float BulletRadius = 0.16f;
        public const float MultishotSpacingDegrees = 7f;

        // Enemy bullets
        public const float EnemyBulletRadius = 0.2f;
        public const float EnemyBulletLifetime = 7f;

        // Scoring
        public const float ComboWindow = 2.4f;
        public const int KillsPerMultiplierStep = 6;
        public const int MaxMultiplier = 5;
        public const int WaveClearBonusPerWave = 100;

        // Pickups
        public const float PickupRadius = 0.5f;
        public const float MagnetRadius = 2.6f;
        public const float HeartDropChance = 0.05f;
        public const float PickupLifetime = 12f;

        // Shop between waves
        public const int UpgradeChoices = 3;
        public const int RerollBaseCost = 5;
        public const int RerollCostStep = 5;

        // Waves
        public const int BossEvery = 5;
        public const float EnemyHealthGrowthPerWave = 0.09f;

        // Flow
        public const float WaveIntroDelay = 1.6f;
        public const float WaveClearDelay = 1.2f;
        public const float DeathDelay = 1.8f;
        public const float MenuInputDelay = 0.7f;
    }
}
