using System.Collections.Generic;
using System.Text;
using HearMe.AI;
using HearMe.Core;
using HearMe.Practice;
using HearMe.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HearMe.Results
{
    /// <summary>
    /// Pantalla «Análisis de tu exposición»: pide el análisis al servidor (Gemini sobre la transcripción)
    /// y lo presenta junto con las métricas medidas en el equipo. Las secciones sin datos se ocultan o se
    /// marcan «No disponible»; nunca se muestran resultados simulados.
    /// </summary>
    public class AnalysisController : MonoBehaviour
    {
        private static readonly string Turquoise = "#" + ColorUtility.ToHtmlStringRGB(HearMePalette.Turquoise);
        private static readonly string Muted = "#" + ColorUtility.ToHtmlStringRGB(HearMePalette.TextMuted);
        private static readonly string Warning = "#" + ColorUtility.ToHtmlStringRGB(HearMePalette.Warning);

        [Header("Encabezado y estado")]
        [SerializeField] private TMP_Text topicLabel;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button backButton;
        [SerializeField] private GameObject scrollRoot;

        [Header("Evaluación")]
        [SerializeField] private TMP_Text overallScoreLabel;
        [SerializeField] private TMP_Text criteriaLabel;

        [Header("Secciones (tarjeta + cuerpo)")]
        [SerializeField] private TMP_Text overviewBody;
        [SerializeField] private TMP_Text structureBody;
        [SerializeField] private GameObject strengthsCard;
        [SerializeField] private TMP_Text strengthsBody;
        [SerializeField] private GameObject improvementsCard;
        [SerializeField] private TMP_Text improvementsBody;
        [SerializeField] private GameObject correctionsCard;
        [SerializeField] private TMP_Text correctionsBody;
        [SerializeField] private GameObject nextCard;
        [SerializeField] private TMP_Text nextBody;
        [SerializeField] private TMP_Text footerLabel;

        private bool busy;

        private void OnEnable()
        {
            if (!HasReferences())
            {
                enabled = false;
                return;
            }

            retryButton.onClick.AddListener(OnRetry);
            backButton.onClick.AddListener(OnBack);
        }

        private void OnDisable()
        {
            if (!HasReferences(logErrors: false))
            {
                return;
            }

            retryButton.onClick.RemoveListener(OnRetry);
            backButton.onClick.RemoveListener(OnBack);
        }

        private async void Start()
        {
            PracticeResult result = PracticeSessionStore.LastResult;
            topicLabel.text = result != null && !string.IsNullOrEmpty(result.topic) ? result.topic : "Sin práctica registrada";
            retryButton.gameObject.SetActive(false);

            if (PracticeSessionStore.LastAnalysis != null && result != null)
            {
                Render(PracticeSessionStore.LastAnalysis, result);
                return;
            }

            TranscriptionResponse transcription = PracticeSessionStore.LastTranscription;
            if (result == null || transcription == null || !transcription.speechDetected)
            {
                ShowStatus("No hay una transcripción para analizar. Vuelve a resultados y usa «Transcribir y medir mi discurso».", HearMePalette.TextMuted);
                return;
            }

            await RequestAsync(result, transcription);
        }

        private async void OnRetry()
        {
            if (!busy && PracticeSessionStore.LastResult != null && PracticeSessionStore.LastTranscription != null)
            {
                await RequestAsync(PracticeSessionStore.LastResult, PracticeSessionStore.LastTranscription);
            }
        }

        private async Awaitable RequestAsync(PracticeResult result, TranscriptionResponse transcription)
        {
            busy = true;
            retryButton.gameObject.SetActive(false);
            ShowStatus("Analizando tu exposición con Gemini… Puede tardar hasta un minuto.", HearMePalette.TextSoft);

            var request = new AnalysisRequest
            {
                topic = result.topic,
                modality = result.modality.ToString(),
                difficulty = PracticeOptions.GetLabel(result.difficulty),
                targetSeconds = (float)result.TargetSeconds,
                durationSeconds = (float)result.durationSeconds,
                transcript = transcription.transcript,
            };

            ApiResult<AnalysisResponse> response = await HearMeApiClient.AnalyzeAsync(request);
            busy = false;
            if (this == null)
            {
                return;
            }

            if (!response.Success)
            {
                ShowStatus($"No se pudo completar el análisis: {response.ErrorMessage}", response.ErrorCode == "insufficient_speech" ? HearMePalette.Warning : HearMePalette.Error);
                retryButton.gameObject.SetActive(response.ErrorCode != "insufficient_speech");
                return;
            }

            PracticeSessionStore.SetAnalysis(response.Data);
            Render(response.Data, result);
        }

        private void ShowStatus(string message, Color color)
        {
            scrollRoot.SetActive(false);
            statusLabel.gameObject.SetActive(true);
            statusLabel.text = message;
            statusLabel.color = color;
        }

        // ---------- Presentación ----------

        private void Render(AnalysisResponse analysis, PracticeResult result)
        {
            statusLabel.gameObject.SetActive(false);
            scrollRoot.SetActive(true);

            TranscriptionResponse transcription = PracticeSessionStore.LastTranscription;
            double seconds = transcription != null && transcription.audioSeconds > 0 ? transcription.audioSeconds : result.recordedSeconds;
            SpeechMetricsResult metrics = transcription != null ? SpeechMetrics.Compute(transcription.transcript, seconds) : null;

            List<CriterionScore> criteria = SpeechScoring.Criteria(analysis, metrics, result);
            int? overall = SpeechScoring.Overall(criteria);
            overallScoreLabel.text = overall.HasValue ? $"{overall.Value}<size=40%><color={Muted}> /100</color></size>" : "—";
            criteriaLabel.text = DescribeCriteria(criteria);

            overviewBody.text = Overview(analysis, result, metrics);
            structureBody.text = Structure(analysis.structure);
            Fill(strengthsCard, strengthsBody, Strengths(analysis.strengths));
            Fill(improvementsCard, improvementsBody, Bullets(analysis.improvements));
            Fill(correctionsCard, correctionsBody, Corrections(analysis.corrections));
            Fill(nextCard, nextBody, Bullets(analysis.nextPractice));

            string model = string.IsNullOrEmpty(analysis.model) ? "Gemini" : analysis.model.Replace("models/", "");
            footerLabel.text = $"Análisis generado por Gemini ({model}) a partir de tu transcripción. Ritmo, muletillas y tiempo se " +
                               "calculan en tu equipo con fórmulas fijas. Es una orientación para practicar: no es una evaluación académica " +
                               "oficial ni una medición científica de tu capacidad para hablar en público.";
        }

        private static string DescribeCriteria(IEnumerable<CriterionScore> criteria)
        {
            var builder = new StringBuilder();
            foreach (CriterionScore c in criteria)
            {
                string score = c.Score.HasValue ? $"<color={Turquoise}><b>{c.Score.Value}</b></color>" : $"<color={Muted}>No disponible</color>";
                string source = c.Source == "IA" ? "IA" : "medido";
                builder.Append($"<b>{c.Name}</b>  {score}  <size=75%><color={Muted}>({source})</color></size>\n");
                builder.Append($"<size=85%><color={Muted}>{Escape(c.Explanation)}</color></size>\n");
            }

            return builder.ToString().TrimEnd();
        }

        private static string Overview(AnalysisResponse analysis, PracticeResult result, SpeechMetricsResult metrics)
        {
            var builder = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(analysis.summary))
            {
                builder.Append(Escape(analysis.summary)).Append("\n\n");
            }

            builder.Append($"<b>Tema:</b> {Escape(result.topic)}\n");
            builder.Append($"<b>Modalidad:</b> {PracticeOptions.GetLabel(result.modality)}   <b>Dificultad:</b> {PracticeOptions.GetLabel(result.difficulty)}\n");
            builder.Append($"<b>Tiempo objetivo:</b> {PracticeFormat.Duration(result.TargetSeconds)}   <b>Tiempo real:</b> {PracticeFormat.Duration(result.durationSeconds)}\n");
            builder.Append($"<b>Fecha:</b> {PracticeFormat.Date(result.StartedAt)}");
            if (metrics != null)
            {
                builder.Append($"\n<b>Palabras:</b> {metrics.Words}   <b>Silencios de 3 s o más:</b> {(result.voiceSignalDetected ? result.longSilenceCount.ToString() : "no disponible")}");
            }

            return builder.ToString();
        }

        private static string Structure(StructureAnalysis structure)
        {
            if (structure == null)
            {
                return $"<color={Muted}>No disponible.</color>";
            }

            var builder = new StringBuilder();
            Part(builder, "Introducción", structure.introduction);
            Part(builder, "Desarrollo", structure.development);
            Part(builder, "Conclusión", structure.conclusion);
            if (!string.IsNullOrWhiteSpace(structure.coherence))
            {
                builder.Append($"<b>Coherencia entre ideas</b>\n{Escape(structure.coherence)}");
            }

            return builder.ToString().TrimEnd();
        }

        private static void Part(StringBuilder builder, string name, StructurePart part)
        {
            if (part == null)
            {
                return;
            }

            string state = part.present ? $"<color={Turquoise}>Se identificó</color>" : $"<color={Warning}>No se identificó</color>";
            builder.Append($"<b>{name}</b>  {state}\n");
            if (!string.IsNullOrWhiteSpace(part.comment))
            {
                builder.Append(Escape(part.comment)).Append('\n');
            }

            if (!string.IsNullOrWhiteSpace(part.quote))
            {
                builder.Append($"<i><color={Muted}>Dijiste: «{Escape(part.quote)}»</color></i>\n");
            }

            builder.Append('\n');
        }

        private static string Strengths(Strength[] strengths)
        {
            if (strengths == null || strengths.Length == 0)
            {
                return null;
            }

            var builder = new StringBuilder();
            foreach (Strength s in strengths)
            {
                if (string.IsNullOrWhiteSpace(s?.text))
                {
                    continue;
                }

                builder.Append($"•  {Escape(s.text)}\n");
                if (!string.IsNullOrWhiteSpace(s.quote))
                {
                    builder.Append($"<i><color={Muted}>    «{Escape(s.quote)}»</color></i>\n");
                }
            }

            return builder.Length == 0 ? null : builder.ToString().TrimEnd();
        }

        private static string Corrections(Correction[] corrections)
        {
            if (corrections == null || corrections.Length == 0)
            {
                return null;
            }

            var builder = new StringBuilder();
            int index = 1;
            foreach (Correction c in corrections)
            {
                if (string.IsNullOrWhiteSpace(c?.issue))
                {
                    continue;
                }

                builder.Append($"<b><color={Turquoise}>{index++}.</color> {Escape(c.issue)}</b>\n");
                if (!string.IsNullOrWhiteSpace(c.originalQuote))
                {
                    builder.Append($"<i><color={Muted}>Dijiste: «{Escape(c.originalQuote)}»</color></i>\n");
                }

                if (!string.IsNullOrWhiteSpace(c.why))
                {
                    builder.Append($"<b>Por qué mejorarlo:</b> {Escape(c.why)}\n");
                }

                if (!string.IsNullOrWhiteSpace(c.how))
                {
                    builder.Append($"<b>Cómo corregirlo:</b> {Escape(c.how)}\n");
                }

                if (!string.IsNullOrWhiteSpace(c.improvedVersion))
                {
                    string label = string.IsNullOrWhiteSpace(c.originalQuote) ? "Ejemplo de cómo decirlo" : "Podrías decir";
                    builder.Append($"<b>{label}:</b> <color={Turquoise}>«{Escape(c.improvedVersion)}»</color>\n");
                }

                builder.Append('\n');
            }

            return builder.Length == 0 ? null : builder.ToString().TrimEnd();
        }

        private static string Bullets(string[] items)
        {
            if (items == null)
            {
                return null;
            }

            var builder = new StringBuilder();
            foreach (string item in items)
            {
                if (!string.IsNullOrWhiteSpace(item))
                {
                    builder.Append($"•  {Escape(item)}\n");
                }
            }

            return builder.Length == 0 ? null : builder.ToString().TrimEnd();
        }

        private static void Fill(GameObject card, TMP_Text body, string text)
        {
            card.SetActive(!string.IsNullOrEmpty(text));
            body.text = text ?? string.Empty;
        }

        /// <summary>Evita que el texto del modelo se interprete como etiquetas de formato.</summary>
        private static string Escape(string text) => string.IsNullOrEmpty(text) ? string.Empty : text.Replace("<", "‹").Replace(">", "›");

        private void OnBack()
        {
            SceneLoader.Load(SceneNames.Results);
        }

        private bool HasReferences(bool logErrors = true)
        {
            bool ok = topicLabel != null && statusLabel != null && retryButton != null && backButton != null && scrollRoot != null
                      && overallScoreLabel != null && criteriaLabel != null && overviewBody != null && structureBody != null
                      && strengthsCard != null && strengthsBody != null && improvementsCard != null && improvementsBody != null
                      && correctionsCard != null && correctionsBody != null && nextCard != null && nextBody != null && footerLabel != null;
            if (!ok && logErrors)
            {
                Debug.LogError("[HearMe] AnalysisController tiene referencias sin asignar en el Inspector.", this);
            }

            return ok;
        }
    }
}
