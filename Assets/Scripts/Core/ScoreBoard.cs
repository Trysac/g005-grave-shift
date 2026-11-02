using System;

namespace GraveShift.Core
{
    /// <summary>Where the best score survives between sessions.</summary>
    public interface IBestScoreStore
    {
        int LoadBest();

        void SaveBest(int score);
    }

    /// <summary>Keeps the best score in memory only (tests and screenshots).</summary>
    public sealed class MemoryBestScoreStore : IBestScoreStore
    {
        int best;

        public MemoryBestScoreStore(int best = 0) => this.best = best;

        public int SaveCount { get; private set; }

        public int LoadBest() => best;

        public void SaveBest(int score)
        {
            best = score;
            SaveCount++;
        }
    }

    /// <summary>
    /// Score, coins and the kill combo of the current run, plus the persisted best score.
    /// Kills in quick succession raise a multiplier; getting hurt or a quiet
    /// <see cref="Tuning.ComboWindow"/> resets it.
    /// </summary>
    public sealed class ScoreBoard
    {
        readonly IBestScoreStore store;
        int comboKills;

        public ScoreBoard(IBestScoreStore store)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            Best = Math.Max(store.LoadBest(), 0);
        }

        public int Score { get; private set; }
        public int Best { get; private set; }
        public int Kills { get; private set; }
        public int Coins { get; private set; }
        public int Multiplier { get; private set; } = 1;
        public int BestMultiplier { get; private set; } = 1;

        /// <summary>Seconds left before the combo drops.</summary>
        public float ComboTimeLeft { get; private set; }

        public bool IsNewBest { get; private set; }

        public void BeginRun()
        {
            Score = 0;
            Kills = 0;
            Coins = 0;
            comboKills = 0;
            Multiplier = 1;
            BestMultiplier = 1;
            ComboTimeLeft = 0f;
            IsNewBest = false;
        }

        /// <summary>Counts a kill and returns the points it was worth after the multiplier.</summary>
        public int AddKill(int baseScore)
        {
            int points = Math.Max(baseScore, 0) * Multiplier;
            Score += points;
            Kills++;
            comboKills++;
            Multiplier = Math.Min(1 + comboKills / Tuning.KillsPerMultiplierStep, Tuning.MaxMultiplier);
            BestMultiplier = Math.Max(BestMultiplier, Multiplier);
            ComboTimeLeft = Tuning.ComboWindow;
            return points;
        }

        public void AddBonus(int points) => Score += Math.Max(points, 0);

        public int WaveClearBonus(int wave) => Tuning.WaveClearBonusPerWave * Math.Max(wave, 1);

        public void AddCoins(int amount) => Coins += Math.Max(amount, 0);

        public bool TrySpend(int amount)
        {
            if (amount < 0 || amount > Coins)
            {
                return false;
            }
            Coins -= amount;
            return true;
        }

        public void BreakCombo()
        {
            comboKills = 0;
            Multiplier = 1;
            ComboTimeLeft = 0f;
        }

        public void Tick(float dt)
        {
            if (ComboTimeLeft <= 0f)
            {
                return;
            }
            ComboTimeLeft -= dt;
            if (ComboTimeLeft <= 0f)
            {
                BreakCombo();
            }
        }

        /// <summary>Ends the run and saves the score when it beats the best.</summary>
        public void EndRun()
        {
            if (Score > Best)
            {
                Best = Score;
                IsNewBest = true;
                store.SaveBest(Best);
            }
        }
    }
}
