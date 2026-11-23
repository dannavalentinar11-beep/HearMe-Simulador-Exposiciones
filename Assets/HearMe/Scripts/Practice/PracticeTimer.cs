namespace HearMe.Practice
{
    /// <summary>
    /// Cronómetro de la exposición. Recibe el tiempo actual desde fuera (segundos), lo que lo hace
    /// independiente de Time.timeScale y fácil de probar.
    /// </summary>
    public class PracticeTimer
    {
        private double accumulatedRunning;
        private double runningSince;
        private double accumulatedPaused;
        private double pausedSince;

        public bool IsRunning { get; private set; }
        public bool IsPaused { get; private set; }
        public bool HasStarted { get; private set; }
        public int PauseCount { get; private set; }

        public void Start(double now)
        {
            if (HasStarted)
            {
                return;
            }

            HasStarted = true;
            IsRunning = true;
            runningSince = now;
        }

        public void Pause(double now)
        {
            if (!IsRunning)
            {
                return;
            }

            accumulatedRunning += now - runningSince;
            IsRunning = false;
            IsPaused = true;
            pausedSince = now;
            PauseCount++;
        }

        public void Resume(double now)
        {
            if (!IsPaused)
            {
                return;
            }

            accumulatedPaused += now - pausedSince;
            IsPaused = false;
            IsRunning = true;
            runningSince = now;
        }

        /// <summary>Detiene el cronómetro; el tiempo deja de avanzar.</summary>
        public void Stop(double now)
        {
            if (IsRunning)
            {
                accumulatedRunning += now - runningSince;
            }
            else if (IsPaused)
            {
                accumulatedPaused += now - pausedSince;
            }

            IsRunning = false;
            IsPaused = false;
        }

        /// <summary>Segundos de exposición (sin contar las pausas).</summary>
        public double ElapsedSeconds(double now)
        {
            return IsRunning ? accumulatedRunning + (now - runningSince) : accumulatedRunning;
        }

        public double PausedSeconds(double now)
        {
            return IsPaused ? accumulatedPaused + (now - pausedSince) : accumulatedPaused;
        }
    }
}
