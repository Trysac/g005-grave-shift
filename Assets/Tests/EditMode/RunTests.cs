using System.Collections.Generic;
using NUnit.Framework;

namespace GraveShift.Core.Tests
{
    public class ScoreBoardTests
    {
        [Test]
        public void QuickKillsRaiseTheMultiplier()
        {
            var board = new ScoreBoard(new MemoryBestScoreStore());
            board.BeginRun();
            int total = 0;
            for (int i = 0; i < Tuning.KillsPerMultiplierStep; i++)
            {
                total += board.AddKill(10);
            }
            Assert.That(total, Is.EqualTo(10 * Tuning.KillsPerMultiplierStep), "the first kills are worth base points");
            Assert.That(board.Multiplier, Is.EqualTo(2));
            Assert.That(board.AddKill(10), Is.EqualTo(20));
            Assert.That(board.Kills, Is.EqualTo(Tuning.KillsPerMultiplierStep + 1));
        }

        [Test]
        public void TheMultiplierIsCapped()
        {
            var board = new ScoreBoard(new MemoryBestScoreStore());
            board.BeginRun();
            for (int i = 0; i < 200; i++)
            {
                board.AddKill(1);
            }
            Assert.That(board.Multiplier, Is.EqualTo(Tuning.MaxMultiplier));
            Assert.That(board.BestMultiplier, Is.EqualTo(Tuning.MaxMultiplier));
        }

        [Test]
        public void TheComboDropsAfterAQuietSpellOrAHit()
        {
            var board = new ScoreBoard(new MemoryBestScoreStore());
            board.BeginRun();
            for (int i = 0; i < Tuning.KillsPerMultiplierStep; i++)
            {
                board.AddKill(1);
            }
            board.Tick(Tuning.ComboWindow * 0.9f);
            Assert.That(board.Multiplier, Is.EqualTo(2));
            board.Tick(Tuning.ComboWindow * 0.2f);
            Assert.That(board.Multiplier, Is.EqualTo(1));

            for (int i = 0; i < Tuning.KillsPerMultiplierStep; i++)
            {
                board.AddKill(1);
            }
            board.BreakCombo();
            Assert.That(board.Multiplier, Is.EqualTo(1));
        }

        [Test]
        public void CoinsAreSpentOnlyWhenAffordable()
        {
            var board = new ScoreBoard(new MemoryBestScoreStore());
            board.BeginRun();
            board.AddCoins(7);
            Assert.That(board.TrySpend(8), Is.False);
            Assert.That(board.TrySpend(5), Is.True);
            Assert.That(board.Coins, Is.EqualTo(2));
        }

        [Test]
        public void ABetterRunIsSavedAsTheNewBest()
        {
            var store = new MemoryBestScoreStore(best: 50);
            var board = new ScoreBoard(store);
            Assert.That(board.Best, Is.EqualTo(50));

            board.BeginRun();
            board.AddKill(30);
            board.EndRun();
            Assert.That(board.IsNewBest, Is.False);
            Assert.That(store.SaveCount, Is.EqualTo(0));

            board.BeginRun();
            board.AddKill(30);
            board.AddBonus(board.WaveClearBonus(1));
            board.EndRun();
            Assert.That(board.IsNewBest, Is.True);
            Assert.That(board.Best, Is.EqualTo(30 + Tuning.WaveClearBonusPerWave));
            Assert.That(store.LoadBest(), Is.EqualTo(board.Best));
        }
    }

    public class RunFlowTests
    {
        [Test]
        public void ARunGoesFromWaveToShopToTheNextWave()
        {
            var flow = new RunFlow();
            var seen = new List<RunPhase>();
            flow.PhaseChanged += seen.Add;
            flow.StartRun();
            Assert.That(flow.Wave, Is.EqualTo(1));
            Assert.That(flow.ClearWave(), Is.True);
            flow.Tick(Tuning.WaveClearDelay);
            Assert.That(flow.Phase, Is.EqualTo(RunPhase.Intermission));
            Assert.That(flow.NextWave(), Is.True);
            Assert.That(flow.Wave, Is.EqualTo(2));
            Assert.That(seen, Is.EqualTo(new[] { RunPhase.Playing, RunPhase.WaveCleared, RunPhase.Intermission, RunPhase.Playing }));
        }

        [Test]
        public void DyingShowsTheResultsAfterABeat()
        {
            var flow = new RunFlow();
            flow.StartRun();
            Assert.That(flow.Die(), Is.True);
            flow.Tick(Tuning.DeathDelay * 0.5f);
            Assert.That(flow.Phase, Is.EqualTo(RunPhase.Dying));
            Assert.That(flow.IsSimulating, Is.True, "enemies keep moving while the player falls");
            flow.Tick(Tuning.DeathDelay * 0.5f);
            Assert.That(flow.Phase, Is.EqualTo(RunPhase.GameOver));
        }

        [Test]
        public void RestartingDuringTheDeathBeatStartsACleanRun()
        {
            var flow = new RunFlow();
            flow.StartRun();
            flow.ClearWave();
            flow.Tick(Tuning.WaveClearDelay);
            flow.NextWave();
            flow.Die();
            flow.Tick(Tuning.DeathDelay * 0.9f);
            flow.StartRun();
            flow.Tick(Tuning.DeathDelay);
            Assert.That(flow.Phase, Is.EqualTo(RunPhase.Playing));
            Assert.That(flow.Wave, Is.EqualTo(1));
        }

        [Test]
        public void LeavingForTheTitleDuringTheShopBeatStaysOnTheTitle()
        {
            var flow = new RunFlow();
            flow.StartRun();
            flow.ClearWave();
            flow.Tick(Tuning.WaveClearDelay * 0.5f);
            flow.ToTitle();
            flow.Tick(Tuning.WaveClearDelay);
            Assert.That(flow.Phase, Is.EqualTo(RunPhase.Title));
        }

        [Test]
        public void PauseFreezesTheBeatAndResumesWhereItWas()
        {
            var flow = new RunFlow();
            flow.StartRun();
            flow.ClearWave();
            flow.Tick(Tuning.WaveClearDelay * 0.5f);
            Assert.That(flow.TogglePause(), Is.True);
            flow.Tick(10f);
            Assert.That(flow.Phase, Is.EqualTo(RunPhase.Paused));
            flow.TogglePause();
            Assert.That(flow.Phase, Is.EqualTo(RunPhase.WaveCleared));
            Assert.That(flow.PhaseTime, Is.EqualTo(Tuning.WaveClearDelay * 0.5f).Within(1e-5f));
        }

        [Test]
        public void IllegalTransitionsAreRefused()
        {
            var flow = new RunFlow();
            Assert.That(flow.TogglePause(), Is.False, "nothing to pause on the title");
            Assert.That(flow.ClearWave(), Is.False);
            Assert.That(flow.NextWave(), Is.False);
            Assert.That(flow.Die(), Is.False);
            flow.StartRun();
            flow.Die();
            Assert.That(flow.TogglePause(), Is.False, "no pausing while falling");
            Assert.That(flow.Die(), Is.False);
        }

        [Test]
        public void MenusIgnoreInputForAMoment()
        {
            var flow = new RunFlow();
            flow.StartRun();
            flow.Die();
            flow.Tick(Tuning.DeathDelay);
            Assert.That(flow.AcceptsMenuInput, Is.False);
            flow.Tick(Tuning.MenuInputDelay);
            Assert.That(flow.AcceptsMenuInput, Is.True);
        }
    }
}
