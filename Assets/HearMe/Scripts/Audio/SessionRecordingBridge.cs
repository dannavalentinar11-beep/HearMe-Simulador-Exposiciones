using HearMe.Practice;
using HearMe.UI;
using UnityEngine;

namespace HearMe.Audio
{
    /// <summary>
    /// Une la sesión de exposición con el micrófono: graba al iniciar (si el estudiante aceptó),
    /// apaga el micrófono en pausa, lo reanuda al continuar y entrega el audio al finalizar.
    /// </summary>
    public class SessionRecordingBridge : MonoBehaviour
    {
        [SerializeField] private PracticeSessionController session;
        [SerializeField] private MicrophoneRecorder recorder;
        [SerializeField] private AuditoriumHUDController hud;

        private PracticeSessionState previous = PracticeSessionState.Ready;
        private bool requested;

        /// <summary>El estudiante aceptó grabar en la preparación de esta práctica.</summary>
        public bool RecordingRequested => requested;

        public void SetRecordingRequested(bool value)
        {
            requested = value;
        }

        private void OnEnable()
        {
            if (session == null || recorder == null || hud == null)
            {
                Debug.LogError("[HearMe] SessionRecordingBridge tiene referencias sin asignar en el Inspector.", this);
                enabled = false;
                return;
            }

            session.StateChanged += OnStateChanged;
            recorder.ErrorRaised += OnRecorderMessage;
            recorder.WarningRaised += OnRecorderMessage;
        }

        private void OnDisable()
        {
            if (session == null || recorder == null)
            {
                return;
            }

            session.StateChanged -= OnStateChanged;
            recorder.ErrorRaised -= OnRecorderMessage;
            recorder.WarningRaised -= OnRecorderMessage;
        }

        private void OnStateChanged(PracticeSessionState state)
        {
            switch (state)
            {
                case PracticeSessionState.Running when previous == PracticeSessionState.Ready:
                    if (requested)
                    {
                        recorder.BeginRecording(); // Si falla, informa el error y la sesión sigue sin grabación.
                    }

                    break;
                case PracticeSessionState.Running when previous == PracticeSessionState.Paused:
                    recorder.ResumeRecording();
                    break;
                case PracticeSessionState.Paused:
                    recorder.PauseRecording();
                    break;
                case PracticeSessionState.Finished:
                    StoreRecording();
                    break;
            }

            previous = state;
        }

        private void StoreRecording()
        {
            PracticeResult result = PracticeSessionStore.LastResult;
            VoiceRecording recording = requested ? recorder.StopRecording() : null;
            if (result == null)
            {
                return;
            }

            if (!requested)
            {
                result.voiceStatus = VoiceCaptureStatus.NotRequested;
                return;
            }

            if (recording == null)
            {
                result.voiceStatus = VoiceCaptureStatus.Unavailable;
                return;
            }

            result.voiceStatus = recording.Interrupted ? VoiceCaptureStatus.Interrupted : VoiceCaptureStatus.Recorded;
            result.recordedSeconds = recording.DurationSeconds;
            result.speakingSeconds = recording.Activity.speakingSeconds;
            result.longSilenceCount = recording.Activity.longSilenceCount;
            result.longestSilenceSeconds = recording.Activity.longestSilenceSeconds;
            result.voiceSignalDetected = recording.Activity.hasSignal;
            PracticeSessionStore.SetRecording(recording);
        }

        private void OnRecorderMessage(string message)
        {
            hud.ShowNotice(message);
        }

        private void OnDestroy()
        {
            if (recorder != null && recorder.CurrentMode != MicrophoneRecorder.Mode.Off)
            {
                recorder.StopRecording();
            }
        }
    }
}
