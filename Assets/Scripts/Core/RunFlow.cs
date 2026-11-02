using System;

namespace GraveShift.Core
{
    public enum RunPhase
    {
        Title,
        Playing,
        /// <summary>The last enemy of a wave fell; the shop opens after a short beat.</summary>
        WaveCleared,
        /// <summary>The shop between waves: pick one upgrade.</summary>
        Intermission,
        Paused,
        /// <summary>The player fell; the results screen follows after a short beat.</summary>
        Dying,
        GameOver,
    }

    /// <summary>
    /// The screens of a run and the timed beats between them. Every delayed transition lives
    /// here as a timer that any new phase resets, so a result screen can never pop up over a
    /// run that was restarted (or left for the title) during the delay.
    /// </summary>
    public sealed class RunFlow
    {
        RunPhase pausedFrom;
        float pausedPhaseTime;

        public RunPhase Phase { get; private set; } = RunPhase.Title;
        public int Wave { get; private set; }

        /// <summary>Seconds spent in the current phase (paused time does not count).</summary>
        public float PhaseTime { get; private set; }

        public event Action<RunPhase> PhaseChanged;

        public bool IsSimulating => Phase == RunPhase.Playing || Phase == RunPhase.WaveCleared || Phase == RunPhase.Dying;

        /// <summary>Menus ignore keys for a moment so a key held during play cannot pick for the player.</summary>
        public bool AcceptsMenuInput => PhaseTime >= Tuning.MenuInputDelay;

        public void StartRun()
        {
            Wave = 1;
            Enter(RunPhase.Playing);
        }

        public void ToTitle()
        {
            Wave = 0;
            Enter(RunPhase.Title);
        }

        public bool TogglePause()
        {
            switch (Phase)
            {
                case RunPhase.Playing:
                case RunPhase.WaveCleared:
                case RunPhase.Intermission:
                    pausedFrom = Phase;
                    pausedPhaseTime = PhaseTime;
                    Enter(RunPhase.Paused);
                    return true;
                case RunPhase.Paused:
                    Enter(pausedFrom);
                    PhaseTime = pausedPhaseTime;
                    return true;
                default:
                    return false;
            }
        }

        public bool ClearWave()
        {
            if (Phase != RunPhase.Playing)
            {
                return false;
            }
            Enter(RunPhase.WaveCleared);
            return true;
        }

        public bool NextWave()
        {
            if (Phase != RunPhase.Intermission)
            {
                return false;
            }
            Wave++;
            Enter(RunPhase.Playing);
            return true;
        }

        public bool Die()
        {
            if (Phase != RunPhase.Playing && Phase != RunPhase.WaveCleared)
            {
                return false;
            }
            Enter(RunPhase.Dying);
            return true;
        }

        public void Tick(float dt)
        {
            if (Phase == RunPhase.Paused)
            {
                return;
            }
            PhaseTime += dt;
            if (Phase == RunPhase.WaveCleared && PhaseTime >= Tuning.WaveClearDelay)
            {
                Enter(RunPhase.Intermission);
            }
            else if (Phase == RunPhase.Dying && PhaseTime >= Tuning.DeathDelay)
            {
                Enter(RunPhase.GameOver);
            }
        }

        void Enter(RunPhase phase)
        {
            Phase = phase;
            PhaseTime = 0f;
            PhaseChanged?.Invoke(phase);
        }
    }
}
