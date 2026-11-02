using System.Collections;
using GraveShift.Core;
using GraveShift.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GraveShift.Tests
{
    /// <summary>
    /// The run's flow in the real scene: title, play, pause, shop, death and results, and that
    /// nothing a finished run scheduled can pop up over a restarted run or the title.
    /// </summary>
    public class RunFlowTests
    {
        GameDirector director;

        IEnumerator Load()
        {
            SceneManager.LoadScene("Graveyard");
            yield return null;
            yield return null;
            director = Object.FindAnyObjectByType<GameDirector>();
            Assert.That(director, Is.Not.Null);
            director.UseMemoryStore();
            director.Seed(1);
            Assert.That(director.Phase, Is.EqualTo(RunPhase.Title));
        }

        IEnumerator Play()
        {
            director.StartRun();
            director.ScriptedInput = true;
            yield return null;
            Assert.That(director.Phase, Is.EqualTo(RunPhase.Playing));
            Assert.That(director.Wave, Is.EqualTo(1));
        }

        IEnumerator WaitFor(RunPhase phase, float timeout)
        {
            float start = Time.realtimeSinceStartup;
            while (director.Phase != phase && Time.realtimeSinceStartup - start < timeout)
            {
                yield return null;
            }
            Assert.That(director.Phase, Is.EqualTo(phase));
        }

        IEnumerator WaitForFirstEnemy()
        {
            float start = Time.realtimeSinceStartup;
            while (director.Enemies.Count == 0 && Time.realtimeSinceStartup - start < Tuning.WaveIntroDelay + 3f)
            {
                yield return null;
            }
            Assert.That(director.Enemies.Count, Is.GreaterThan(0));
        }

        [UnityTest]
        public IEnumerator PauseFreezesTheWaveAndResumeContinuesIt()
        {
            yield return Load();
            yield return Play();
            yield return WaitForFirstEnemy();
            director.TogglePause();
            Assert.That(director.Phase, Is.EqualTo(RunPhase.Paused));
            Vec2 before = director.Enemies[0].Position;
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(director.Enemies[0].Position, Is.EqualTo(before), "the dead do not move while paused");

            director.TogglePause();
            Assert.That(director.Phase, Is.EqualTo(RunPhase.Playing));
            Assert.That(director.Wave, Is.EqualTo(1));
            Assert.That(director.Enemies.Count, Is.GreaterThan(0), "resuming does not restart the wave");
        }

        [UnityTest]
        public IEnumerator ClearingAWaveOpensTheShopAndAnUpgradeStartsTheNextWave()
        {
            yield return Load();
            yield return Play();
            yield return WaitForFirstEnemy();
            director.ClearWaveNow();
            yield return WaitFor(RunPhase.WaveCleared, 1f); // after the kill's hit-stop
            Assert.That(director.Board.Score, Is.GreaterThan(0));
            yield return WaitFor(RunPhase.Intermission, Tuning.WaveClearDelay + 1f);
            Assert.That(director.Offer.Count, Is.EqualTo(Tuning.UpgradeChoices));

            director.ChooseUpgrade(0);
            Assert.That(director.Phase, Is.EqualTo(RunPhase.Playing));
            Assert.That(director.Wave, Is.EqualTo(2));
            Assert.That(director.Loadout.Total, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator FallingShowsTheResultsAndSavesTheBest()
        {
            yield return Load();
            yield return Play();
            yield return WaitForFirstEnemy();
            director.ClearWaveNow();
            int score = director.Board.Score;
            director.KillPlayerNow();
            Assert.That(director.Phase, Is.EqualTo(RunPhase.Dying));
            yield return WaitFor(RunPhase.GameOver, Tuning.DeathDelay + 1f);
            Assert.That(director.Board.Best, Is.EqualTo(director.Board.Score));
            Assert.That(director.Board.Score, Is.GreaterThanOrEqualTo(score));
            Assert.That(director.Board.IsNewBest, Is.True);
        }

        [UnityTest]
        public IEnumerator RestartingDuringTheFall_StartsACleanRun()
        {
            yield return Load();
            yield return Play();
            yield return WaitForFirstEnemy();
            director.KillPlayerNow();
            yield return new WaitForSecondsRealtime(Tuning.DeathDelay * 0.5f);
            director.StartRun(); // what "Restart" does
            yield return new WaitForSecondsRealtime(Tuning.DeathDelay + 0.5f);
            Assert.That(director.Phase, Is.EqualTo(RunPhase.Playing), "the results of the previous run popped over the new one");
            Assert.That(director.Vitals.Health, Is.EqualTo(Tuning.PlayerMaxHealth));
            Assert.That(director.Board.Score, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator MainMenuFromThePauseDuringTheShopBeat_StaysOnTheTitle()
        {
            yield return Load();
            yield return Play();
            yield return WaitForFirstEnemy();
            director.ClearWaveNow();
            yield return WaitFor(RunPhase.WaveCleared, 1f);
            director.TogglePause();
            Assert.That(director.Phase, Is.EqualTo(RunPhase.Paused));
            director.ToTitle(); // what "Main menu" in the pause menu does
            yield return new WaitForSecondsRealtime(Tuning.WaveClearDelay + 0.5f);
            Assert.That(director.Phase, Is.EqualTo(RunPhase.Title), "the shop opened over the title");
            Assert.That(director.Enemies.Count, Is.EqualTo(0));
            Assert.That(director.HostileShots, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator TheDeadHurtOnContactAndTheDashDodgesThem()
        {
            yield return Load();
            yield return Play();
            director.PlacePlayer(new Vec2(0f, -1f), new Vec2(0f, 1f));
            director.SpawnNow(EnemyKind.Walker, new Vec2(0f, -1.3f));
            yield return null;
            yield return null;
            Assert.That(director.Vitals.Health, Is.EqualTo(Tuning.PlayerMaxHealth - 1));
            yield return null;
            Assert.That(director.Vitals.Health, Is.EqualTo(Tuning.PlayerMaxHealth - 1), "i-frames after a hit");

            director.ClearWaveNow();
            yield return WaitFor(RunPhase.Intermission, Tuning.WaveClearDelay + 1f);
            director.ChooseUpgrade(0);
            int health = director.Vitals.Health;
            yield return new WaitForSecondsRealtime(Tuning.HitInvulnerability);
            Assert.That(director.TryDash(new Vec2(1f, 0f)), Is.True);
            director.SpawnNow(EnemyKind.Walker, director.PlayerPosition + new Vec2(0.3f, 0f));
            yield return null;
            Assert.That(director.Vitals.Health, Is.EqualTo(health), "dashing makes the player untouchable");
        }

        [UnityTest]
        public IEnumerator TwinShotFiresTwoBulletsPerShot()
        {
            yield return Load();
            yield return Play();
            director.Loadout.Take(UpgradeKind.TwinShot, director.Stats, director.Vitals);
            director.ScriptedAim = new Vec2(0f, 1f);
            director.ScriptedFire = true;
            yield return null;
            director.ScriptedFire = false;
            Assert.That(director.PlayerShots, Is.EqualTo(1 + director.Stats.Multishot));
        }
    }
}
