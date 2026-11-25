using System;
using HearMe.Core;
using UnityEngine;

namespace HearMe.Practice
{
    /// <summary>
    /// Controla la sesión de exposición en el auditorio: iniciar, pausar, continuar y finalizar.
    /// Al finalizar guarda el <see cref="PracticeResult"/> y abre la escena de resultados.
    /// </summary>
    public class PracticeSessionController : MonoBehaviour
    {
        /// <summary>Segundos antes del objetivo en los que se avisa al estudiante.</summary>
        public const double WarningBeforeTargetSeconds = 30.0;

        [Tooltip("Público que aplaude al finalizar (opcional).")]
        [SerializeField] private AudienceController audience;

        [Tooltip("Segundos de aplauso antes de abrir los resultados.")]
        [SerializeField, Min(0f)] private float applauseSeconds = 2.2f;

        private readonly PracticeTimer timer = new PracticeTimer();
        private DateTime startedAt;
        private bool warningRaised;
        private bool targetRaised;

        public event Action<PracticeSessionState> StateChanged;

        /// <summary>Quedan 30 s para el tiempo objetivo (se emite una vez por sesión).</summary>
        public event Action RemainingWarning;

        /// <summary>Se alcanzó el tiempo objetivo. La sesión sigue: el estudiante decide si continuar o finalizar.</summary>
        public event Action TargetReached;

        public PracticeSessionState State { get; private set; } = PracticeSessionState.Ready;
        public double ElapsedSeconds => timer.ElapsedSeconds(Now);
        public double TargetSeconds => PracticeSessionStore.ActiveConfig.targetMinutes * 60.0;
        public double RemainingSeconds => TargetSeconds - ElapsedSeconds;
        public bool IsOvertime => State != PracticeSessionState.Ready && RemainingSeconds < 0;
        public int PauseCount => timer.PauseCount;

        // Tiempo real. Si se graba un video a cuadros fijos (Time.captureDeltaTime), se usa el reloj de juego
        // para que el temporizador del video coincida con lo que se ve.
        private static double Now => Time.captureDeltaTime > 0f ? Time.unscaledTimeAsDouble : Time.realtimeSinceStartupAsDouble;

        private void Update()
        {
            if (State != PracticeSessionState.Running)
            {
                return;
            }

            double remaining = RemainingSeconds;
            if (!warningRaised && remaining <= WarningBeforeTargetSeconds && remaining > 0 && TargetSeconds > WarningBeforeTargetSeconds)
            {
                warningRaised = true;
                RemainingWarning?.Invoke();
            }

            if (!targetRaised && remaining <= 0)
            {
                targetRaised = true;
                warningRaised = true;
                Debug.Log($"[HearMe] Tiempo objetivo alcanzado ({PracticeFormat.Duration(TargetSeconds)}). La sesión continúa.");
                TargetReached?.Invoke();
            }
        }

        public void StartSession()
        {
            if (State != PracticeSessionState.Ready)
            {
                return;
            }

            startedAt = DateTime.Now;
            timer.Start(Now);
            SetState(PracticeSessionState.Running);
        }

        public void Pause()
        {
            if (State != PracticeSessionState.Running)
            {
                return;
            }

            timer.Pause(Now);
            SetState(PracticeSessionState.Paused);
        }

        public void Resume()
        {
            if (State != PracticeSessionState.Paused)
            {
                return;
            }

            timer.Resume(Now);
            SetState(PracticeSessionState.Running);
        }

        public void TogglePause()
        {
            if (State == PracticeSessionState.Running)
            {
                Pause();
            }
            else if (State == PracticeSessionState.Paused)
            {
                Resume();
            }
        }

        /// <summary>Finaliza la sesión, guarda el resultado y abre la pantalla de resultados.</summary>
        public void Finish()
        {
            if (State != PracticeSessionState.Running && State != PracticeSessionState.Paused)
            {
                return;
            }

            double now = Now;
            timer.Stop(now);
            PracticeConfig config = PracticeSessionStore.ActiveConfig;
            var result = new PracticeResult
            {
                topic = config.topic?.Trim(),
                modality = config.modality,
                difficulty = config.difficulty,
                targetMinutes = config.targetMinutes,
                durationSeconds = timer.ElapsedSeconds(now),
                pausedSeconds = timer.PausedSeconds(now),
                pauseCount = timer.PauseCount,
                startedAtTicks = startedAt.Ticks,
                finishedAtTicks = DateTime.Now.Ticks,
            };

            PracticeSessionStore.SetResult(result);
            SetState(PracticeSessionState.Finished);
            Debug.Log($"[HearMe] Sesión finalizada: {PracticeFormat.Duration(result.durationSeconds)} de exposición, {result.pauseCount} pausa(s).");

            if (audience != null && applauseSeconds > 0f)
            {
                audience.Applaud();
                StartCoroutine(OpenResultsAfter(applauseSeconds));
            }
            else
            {
                OpenResults();
            }
        }

        private System.Collections.IEnumerator OpenResultsAfter(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            OpenResults();
        }

        private static void OpenResults()
        {
            if (!SceneLoader.Load(SceneNames.Results))
            {
                Debug.LogWarning("[HearMe] La escena de resultados no está en el build.");
            }
        }

        private void SetState(PracticeSessionState state)
        {
            State = state;
            StateChanged?.Invoke(state);
        }
    }
}
