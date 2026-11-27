using HearMe.Core;
using HearMe.Practice;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HearMe.Results
{
    /// <summary>
    /// Pantalla de resultados: muestra solo datos reales registrados por el temporizador
    /// (tema, duración, fecha, estado y pausas). Los indicadores de voz e IA se muestran como
    /// "no disponibles" porque pertenecen a fases posteriores del proyecto.
    /// </summary>
    public class PracticeResultsController : MonoBehaviour
    {
        [Header("Resumen")]
        [SerializeField] private TMP_Text topicLabel;
        [SerializeField] private TMP_Text modalityLabel;
        [SerializeField] private TMP_Text difficultyLabel;
        [SerializeField] private TMP_Text dateLabel;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private TMP_Text voiceLabel;

        [Header("Duración")]
        [SerializeField] private TMP_Text durationLabel;
        [SerializeField] private TMP_Text targetLabel;
        [SerializeField] private TMP_Text comparisonLabel;
        [SerializeField] private TMP_Text pausesLabel;

        [Header("Acciones")]
        [SerializeField] private Button menuButton;
        [SerializeField] private Button againButton;
        [SerializeField] private Button historyButton;

        private void OnEnable()
        {
            if (!HasReferences())
            {
                enabled = false;
                return;
            }

            menuButton.onClick.AddListener(OnMenu);
            againButton.onClick.AddListener(OnAgain);
            if (historyButton != null)
            {
                historyButton.onClick.AddListener(OnHistory);
            }
        }

        private void OnDisable()
        {
            if (!HasReferences(logErrors: false))
            {
                return;
            }

            menuButton.onClick.RemoveListener(OnMenu);
            againButton.onClick.RemoveListener(OnAgain);
            if (historyButton != null)
            {
                historyButton.onClick.RemoveListener(OnHistory);
            }
        }

        private void Start()
        {
            PracticeResult result = PracticeSessionStore.LastResult;
            if (result == null)
            {
                ShowEmpty();
                return;
            }

            topicLabel.text = string.IsNullOrEmpty(result.topic) ? "Tema sin definir" : result.topic;
            modalityLabel.text = PracticeOptions.GetLabel(result.modality);
            difficultyLabel.text = PracticeOptions.GetLabel(result.difficulty);
            dateLabel.text = PracticeFormat.Date(result.StartedAt);
            statusLabel.text = "Finalizada por el estudiante";
            durationLabel.text = PracticeFormat.Duration(result.durationSeconds);
            targetLabel.text = $"Objetivo: {PracticeFormat.Duration(result.TargetSeconds)}";
            comparisonLabel.text = PracticeFormat.TargetComparison(result);
            pausesLabel.text = result.pauseCount == 0
                ? "Sin pausas"
                : $"{result.pauseCount} pausa(s) · {PracticeFormat.Duration(result.pausedSeconds)} en pausa";
            if (voiceLabel != null)
            {
                voiceLabel.text = PracticeFormat.VoiceSummary(result);
            }

            if (PracticeSessionStore.IsDemo)
            {
                // Datos de demostración: se rotulan para no confundirlos con una práctica real.
                statusLabel.text = DemoExample.Notice;
                if (voiceLabel != null)
                {
                    voiceLabel.text = "Ejemplo: " + voiceLabel.text;
                }
            }

            SaveToHistory(result);
        }

        /// <summary>Guarda la práctica (y el audio, si el estudiante lo permitió) en el historial de este equipo.</summary>
        private static void SaveToHistory(PracticeResult result)
        {
            if (!string.IsNullOrEmpty(PracticeSessionStore.CurrentRecordId))
            {
                return; // Ya se guardó (por ejemplo, al volver desde el análisis).
            }

            try
            {
                HearMe.History.PracticeRecord record = HearMe.History.PracticeHistory.CreateFor(result);
                HearMe.Audio.VoiceRecording recording = PracticeSessionStore.LastRecording;
                if (recording != null && HearMe.Audio.VoiceConsent.SaveAudio)
                {
                    HearMe.History.PracticeHistory.SaveAudio(record.id, recording);
                    record.hasAudio = true;
                }

                HearMe.History.PracticeHistory.Save(record);
                PracticeSessionStore.CurrentRecordId = record.id;
                Debug.Log($"[HearMe] Práctica guardada en el historial ({record.id}{(record.hasAudio ? ", con audio" : string.Empty)}).");
            }
            catch (System.Exception exception)
            {
                Debug.LogError($"[HearMe] No se pudo guardar la práctica en el historial: {exception.Message}");
            }
        }

        private void ShowEmpty()
        {
            topicLabel.text = "No hay una sesión registrada";
            modalityLabel.text = "—";
            difficultyLabel.text = "—";
            dateLabel.text = "—";
            statusLabel.text = "Sin datos: completa una práctica para ver tus resultados";
            durationLabel.text = "--:--";
            targetLabel.text = string.Empty;
            comparisonLabel.text = string.Empty;
            pausesLabel.text = string.Empty;
            if (voiceLabel != null)
            {
                voiceLabel.text = "—";
            }
        }

        private void OnMenu()
        {
            SceneLoader.Load(SceneNames.MainMenu);
        }

        private void OnHistory()
        {
            SceneLoader.Load(SceneNames.History);
        }

        private void OnAgain()
        {
            SceneLoader.Load(SceneNames.PracticeSetup);
        }

        private bool HasReferences(bool logErrors = true)
        {
            bool ok = topicLabel != null && modalityLabel != null && difficultyLabel != null && dateLabel != null
                      && statusLabel != null && durationLabel != null && targetLabel != null
                      && comparisonLabel != null && pausesLabel != null && menuButton != null && againButton != null;
            if (!ok && logErrors)
            {
                Debug.LogError("[HearMe] PracticeResultsController tiene referencias sin asignar en el Inspector.", this);
            }

            return ok;
        }
    }
}
