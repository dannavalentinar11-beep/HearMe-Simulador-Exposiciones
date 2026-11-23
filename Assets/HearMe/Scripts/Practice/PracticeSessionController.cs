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
        private readonly PracticeTimer timer = new PracticeTimer();
        private DateTime startedAt;

        public event Action<PracticeSessionState> StateChanged;

        public PracticeSessionState State { get; private set; } = PracticeSessionState.Ready;
        public double ElapsedSeconds => timer.ElapsedSeconds(Now);
        public double TargetSeconds => PracticeSessionStore.ActiveConfig.targetMinutes * 60.0;
        public int PauseCount => timer.PauseCount;

        private static double Now => Time.realtimeSinceStartupAsDouble;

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
