using HearMe.AI;
using HearMe.Audio;
using HearMe.Practice;
using HearMe.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HearMe.Results
{
    /// <summary>
    /// Tarjeta «Tu voz con IA» de la pantalla de resultados: comprueba el servidor, pide consentimiento,
    /// envía el audio para transcribirlo con Gemini y muestra métricas calculadas en el equipo
    /// (palabras por minuto, muletillas, silencios). Si algo no está disponible lo dice; nunca simula respuestas.
    /// </summary>
    public class AiTranscriptionController : MonoBehaviour
    {
        [Header("Tarjeta")]
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private TMP_Text metricsLabel;
        [SerializeField] private Button transcribeButton;
        [SerializeField] private TMP_Text transcribeButtonLabel;
        [SerializeField] private Button transcriptButton;
        [SerializeField] private Button analysisButton;
        [SerializeField] private Button demoButton; // Opcional: abre datos de DEMOSTRACIÓN rotulados.

        [Header("Consentimiento")]
        [SerializeField] private UIPanel consentPanel;
        [SerializeField] private TMP_Text consentText;
        [SerializeField] private Button consentAcceptButton;
        [SerializeField] private Button consentCancelButton;

        [Header("Transcripción")]
        [SerializeField] private UIPanel transcriptPanel;
        [SerializeField] private TMP_Text transcriptText;
        [SerializeField] private Button transcriptCloseButton;

        private bool busy;

        private void OnEnable()
        {
            if (!HasReferences())
            {
                enabled = false;
                return;
            }

            transcribeButton.onClick.AddListener(OnTranscribeClicked);
            transcriptButton.onClick.AddListener(transcriptPanel.Show);
            analysisButton.onClick.AddListener(OpenAnalysis);
            if (demoButton != null)
            {
                demoButton.onClick.AddListener(OpenDemo);
            }
            consentAcceptButton.onClick.AddListener(OnConsentAccepted);
            consentCancelButton.onClick.AddListener(consentPanel.Hide);
            transcriptCloseButton.onClick.AddListener(transcriptPanel.Hide);
        }

        private void OnDisable()
        {
            if (!HasReferences(logErrors: false))
            {
                return;
            }

            transcribeButton.onClick.RemoveListener(OnTranscribeClicked);
            transcriptButton.onClick.RemoveListener(transcriptPanel.Show);
            analysisButton.onClick.RemoveListener(OpenAnalysis);
            if (demoButton != null)
            {
                demoButton.onClick.RemoveListener(OpenDemo);
            }
            consentAcceptButton.onClick.RemoveListener(OnConsentAccepted);
            consentCancelButton.onClick.RemoveListener(consentPanel.Hide);
            transcriptCloseButton.onClick.RemoveListener(transcriptPanel.Hide);
        }

        private async void Start()
        {
            consentText.text = VoiceConsent.AiUploadExplanation;
            transcriptButton.gameObject.SetActive(false);
            analysisButton.gameObject.SetActive(false);
            metricsLabel.text = string.Empty;
            ShowDemoButton(false);

            PracticeResult result = PracticeSessionStore.LastResult;
            if (PracticeSessionStore.LastTranscription != null && result != null)
            {
                ShowTranscription(PracticeSessionStore.LastTranscription, result);
                return;
            }

            if (result == null || PracticeSessionStore.LastRecording == null)
            {
                SetButton(false, "Transcribir y medir mi discurso");
                SetStatus(result == null
                        ? "Completa una práctica para analizar tu voz."
                        : "No disponible: esta práctica no tiene grabación de voz. Activa «Grabar mi voz» en la preparación de tu próxima práctica.",
                    HearMePalette.TextMuted);
                ShowDemoButton(true);
                return;
            }

            await CheckServerAsync();
        }

        private async Awaitable CheckServerAsync()
        {
            SetButton(false, "Transcribir y medir mi discurso");
            SetStatus(HearMe.Core.WebPlatform.IsWeb
                    ? "Conectando con el servidor de IA en línea… La primera vez puede tardar hasta 1 minuto mientras se activa."
                    : "Comprobando el servidor de HearMe…", HearMePalette.TextMuted);
            ApiResult<HealthResponse> health = await HearMeApiClient.HealthAsync();
            if (this == null)
            {
                return; // La escena se cerró mientras esperaba.
            }

            if (!health.Success)
            {
                SetStatus($"Análisis con IA no disponible. {health.ErrorMessage}", HearMePalette.Warning);
                ShowDemoButton(true);
                SetButton(true, "Volver a comprobar");
                return;
            }

            if (!health.Data.geminiConfigured)
            {
                SetStatus($"Análisis con IA no disponible: {health.Data.message} Consulta backend/README.md.", HearMePalette.Warning);
                ShowDemoButton(true);
                SetButton(true, "Volver a comprobar");
                return;
            }

            SetStatus($"Listo para transcribir tu exposición con Gemini ({health.Data.model}). Te pediremos autorización antes de enviar el audio.",
                HearMePalette.TextSoft);
            SetButton(true, "Transcribir y medir mi discurso");
            ready = true;
        }

        private bool ready;

        private async void OnTranscribeClicked()
        {
            if (busy)
            {
                return;
            }

            if (!ready)
            {
                await CheckServerAsync();
                return;
            }

            consentPanel.Show();
        }

        private async void OnConsentAccepted()
        {
            consentPanel.Hide();
            VoiceRecording recording = PracticeSessionStore.LastRecording;
            PracticeResult result = PracticeSessionStore.LastResult;
            if (busy || recording == null || result == null)
            {
                return;
            }

            busy = true;
            SetButton(false, "Transcribiendo…");
            SetStatus("Enviando el audio y transcribiendo con Gemini… Puede tardar hasta un minuto.", HearMePalette.TextSoft);

            byte[] wav = WavEncoder.Encode(recording.Samples, recording.SampleRate);
            ApiResult<TranscriptionResponse> response = await HearMeApiClient.TranscribeAsync(wav);
            busy = false;
            if (this == null)
            {
                return;
            }

            if (!response.Success)
            {
                SetStatus($"No se pudo transcribir: {response.ErrorMessage}", HearMePalette.Error);
                SetButton(true, "Reintentar");
                return;
            }

            // El audio ya no hace falta en memoria (si se eligió guardarlo, la copia está en el historial).
            PracticeSessionStore.SetRecording(null);
            PracticeSessionStore.SetTranscription(response.Data);
            HearMe.History.PracticeHistory.Update(PracticeSessionStore.CurrentRecordId, r =>
            {
                r.hasTranscription = true;
                r.transcription = response.Data;
            });
            ShowTranscription(response.Data, result);
            Debug.Log($"[HearMe] Transcripción recibida ({response.Data.model}): {(response.Data.speechDetected ? "con voz" : "sin voz")}.");
        }

        private void ShowTranscription(TranscriptionResponse transcription, PracticeResult result)
        {
            transcribeButton.gameObject.SetActive(false);
            string model = string.IsNullOrEmpty(transcription.model) ? "Gemini" : transcription.model.Replace("models/", "");
            if (!transcription.speechDetected || string.IsNullOrWhiteSpace(transcription.transcript))
            {
                SetStatus($"Gemini ({model}) no detectó voz inteligible en la grabación.", HearMePalette.Warning);
                metricsLabel.text = "Ritmo y muletillas: no disponibles (no hay texto para medir).";
                return;
            }

            SpeechMetricsResult metrics = SpeechMetrics.Compute(transcription.transcript, transcription.audioSeconds > 0 ? transcription.audioSeconds : result.recordedSeconds);
            string silences = result.voiceSignalDetected
                ? $"Silencios de 3 s o más: {result.longSilenceCount}."
                : "Silencios: no disponibles.";
            metricsLabel.text = $"Palabras: {metrics.Words}.\n{SpeechMetrics.DescribePace(metrics.WordsPerMinute)}\n" +
                                $"{SpeechMetrics.DescribeFillers(metrics)}\n{silences}";
            if (PracticeSessionStore.IsDemo)
            {
                SetStatus("DEMOSTRACIÓN: transcripción de ejemplo. No es tu voz ni la generó Gemini; sirve para conocer las pantallas de análisis, preguntas e historial.", HearMePalette.Warning);
            }
            else
            {
                SetStatus($"Transcripción lista con Gemini ({model}). Guardada en tu historial. " +
                          "Ritmo y muletillas se calculan en tu equipo con reglas sobre el texto (aproximado).", HearMePalette.TextMuted);
            }
            transcriptText.text = transcription.transcript;
            transcriptButton.gameObject.SetActive(true);
            analysisButton.gameObject.SetActive(true);
        }

        private void OpenAnalysis()
        {
            HearMe.Core.SceneLoader.Load(HearMe.Core.SceneNames.Analysis);
        }

        /// <summary>Carga datos de DEMOSTRACIÓN rotulados (no generados por Gemini) y abre el análisis.</summary>
        private void OpenDemo()
        {
            DemoExample.Load();
            HearMe.Core.SceneLoader.Load(HearMe.Core.SceneNames.Analysis);
        }

        private void ShowDemoButton(bool visible)
        {
            if (demoButton != null)
            {
                demoButton.gameObject.SetActive(visible);
            }
        }

        private void SetStatus(string message, Color color)
        {
            statusLabel.text = message;
            statusLabel.color = color;
        }

        private void SetButton(bool interactable, string label)
        {
            transcribeButton.gameObject.SetActive(true);
            transcribeButton.interactable = interactable;
            transcribeButtonLabel.text = HearMeIcons.Label(label.StartsWith("Volver") || label.StartsWith("Reintentar") ? HearMeIcons.Refresh : HearMeIcons.Waveform, label);
        }

        private bool HasReferences(bool logErrors = true)
        {
            bool ok = statusLabel != null && metricsLabel != null && transcribeButton != null && transcribeButtonLabel != null
                      && transcriptButton != null && analysisButton != null && consentPanel != null && consentText != null && consentAcceptButton != null
                      && consentCancelButton != null && transcriptPanel != null && transcriptText != null && transcriptCloseButton != null;
            if (!ok && logErrors)
            {
                Debug.LogError("[HearMe] AiTranscriptionController tiene referencias sin asignar en el Inspector.", this);
            }

            return ok;
        }
    }
}
