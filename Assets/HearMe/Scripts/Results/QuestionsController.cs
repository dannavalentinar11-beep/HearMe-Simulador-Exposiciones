using System.Collections.Generic;
using System.Text;
using HearMe.AI;
using HearMe.Core;
using HearMe.History;
using HearMe.Practice;
using HearMe.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HearMe.Results
{
    /// <summary>
    /// Pantalla «Preguntas del público»: Gemini formula de 3 a 5 preguntas a partir de la transcripción real,
    /// el estudiante responde por escrito y Gemini evalúa cada respuesta (relevancia, claridad, coherencia y
    /// argumentación) con aspectos correctos, incompletos, errores, recomendaciones y una respuesta mejorada.
    /// Si el servidor no está disponible lo informa; nunca muestra preguntas ni evaluaciones simuladas.
    /// </summary>
    public class QuestionsController : MonoBehaviour
    {
        private static readonly string Teal = "#" + ColorUtility.ToHtmlStringRGB(HearMePalette.Turquoise);
        private static readonly string Muted = "#" + ColorUtility.ToHtmlStringRGB(HearMePalette.TextMuted);
        private static readonly string Amber = "#" + ColorUtility.ToHtmlStringRGB(HearMePalette.Warning);

        [SerializeField] private TMP_Text topicLabel;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button backButton;
        [SerializeField] private GameObject workArea;

        [Header("Lista de preguntas")]
        [SerializeField] private RectTransform listContent;
        [SerializeField] private Button questionTemplate;

        [Header("Pregunta seleccionada")]
        [SerializeField] private TMP_Text questionLabel;
        [SerializeField] private TMP_Text metaLabel;
        [SerializeField] private TMP_InputField answerInput;
        [SerializeField] private Button evaluateButton;
        [SerializeField] private TMP_Text evaluateButtonLabel;
        [SerializeField] private TMP_Text feedbackBody;
        [SerializeField] private ScrollRect feedbackScroll;

        private readonly List<Button> rows = new List<Button>();
        private QuestionAnswer[] items;
        private int selected = -1;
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
            evaluateButton.onClick.AddListener(OnEvaluate);
        }

        private void OnDisable()
        {
            if (!HasReferences(logErrors: false))
            {
                return;
            }

            retryButton.onClick.RemoveListener(OnRetry);
            backButton.onClick.RemoveListener(OnBack);
            evaluateButton.onClick.RemoveListener(OnEvaluate);
        }

        private async void Start()
        {
            questionTemplate.gameObject.SetActive(false);
            PracticeResult result = PracticeSessionStore.LastResult;
            topicLabel.text = result != null && !string.IsNullOrEmpty(result.topic) ? result.topic : "Sin práctica registrada";

            if (PracticeSessionStore.IsDemo)
            {
                topicLabel.text = DemoExample.Notice + "  ·  " + topicLabel.text;
            }

            if (PracticeSessionStore.LastQuestions != null)
            {
                Show(PracticeSessionStore.LastQuestions);
                return;
            }

            TranscriptionResponse transcription = PracticeSessionStore.LastTranscription;
            if (result == null || transcription == null || !transcription.speechDetected)
            {
                ShowStatus("No hay una transcripción de tu exposición. Vuelve a resultados y usa «Transcribir y medir mi discurso».", HearMePalette.TextMuted, false);
                return;
            }

            await RequestQuestionsAsync(result, transcription);
        }

        private async void OnRetry()
        {
            if (!busy && PracticeSessionStore.LastResult != null && PracticeSessionStore.LastTranscription != null)
            {
                await RequestQuestionsAsync(PracticeSessionStore.LastResult, PracticeSessionStore.LastTranscription);
            }
        }

        private async Awaitable RequestQuestionsAsync(PracticeResult result, TranscriptionResponse transcription)
        {
            busy = true;
            ShowStatus("Gemini está preparando preguntas a partir de tu exposición…", HearMePalette.TextSoft, false);
            ApiResult<QuestionsResponse> response = await HearMeApiClient.QuestionsAsync(new QuestionsRequest
            {
                topic = result.topic,
                difficulty = result.difficulty.ToString(),
                transcript = transcription.transcript,
            });
            busy = false;
            if (this == null)
            {
                return;
            }

            if (!response.Success)
            {
                ShowStatus($"No se pudieron generar las preguntas: {response.ErrorMessage}", HearMePalette.Warning, response.ErrorCode != "insufficient_speech");
                return;
            }

            var list = new List<QuestionAnswer>();
            foreach (AudienceQuestion question in response.Data.questions)
            {
                list.Add(new QuestionAnswer { question = question });
            }

            PracticeSessionStore.LastQuestions = list.ToArray();
            SaveToHistory();
            Show(PracticeSessionStore.LastQuestions);
        }

        private void ShowStatus(string message, Color color, bool canRetry)
        {
            workArea.SetActive(false);
            statusLabel.gameObject.SetActive(true);
            statusLabel.text = message;
            statusLabel.color = color;
            retryButton.gameObject.SetActive(canRetry);
        }

        private void Show(QuestionAnswer[] questions)
        {
            items = questions;
            statusLabel.gameObject.SetActive(false);
            retryButton.gameObject.SetActive(false);
            workArea.SetActive(true);

            foreach (Button row in rows)
            {
                Destroy(row.gameObject);
            }

            rows.Clear();
            for (int i = 0; i < items.Length; i++)
            {
                Button row = Instantiate(questionTemplate, listContent);
                row.gameObject.SetActive(true);
                row.name = $"Question{i + 1}";
                int index = i;
                row.onClick.AddListener(() => Select(index));
                rows.Add(row);
            }

            RefreshRows();
            Select(0);
        }

        private void RefreshRows()
        {
            for (int i = 0; i < rows.Count; i++)
            {
                QuestionAnswer item = items[i];
                string state = item.evaluated
                    ? $"<color={Teal}>{HearMeIcons.Label(HearMeIcons.Check, "Evaluada")}</color>"
                    : $"<color={Muted}>Sin responder</color>";
                rows[i].GetComponentInChildren<TMP_Text>().text =
                    $"<b>Pregunta {i + 1}</b>  <size=80%><color={Muted}>{Level(item.question.level)}</color></size>\n<size=80%>{state}</size>";
                ColorBlock colors = rows[i].colors;
                colors.normalColor = i == selected ? HearMePalette.VioletDeep : HearMePalette.VioletMuted;
                rows[i].colors = colors;
                rows[i].targetGraphic.CrossFadeColor(colors.normalColor, 0f, true, true);
            }
        }

        private void Select(int index)
        {
            if (items == null || index < 0 || index >= items.Length)
            {
                return;
            }

            selected = index;
            QuestionAnswer item = items[index];
            questionLabel.text = AnalysisController.Escape(item.question.question);
            metaLabel.text = $"{Level(item.question.level)} · Evalúa: {AnalysisController.Escape(item.question.focus)}" +
                             (string.IsNullOrWhiteSpace(item.question.basedOn) ? string.Empty : $" · Basada en: «{AnalysisController.Escape(item.question.basedOn)}»");
            answerInput.SetTextWithoutNotify(item.answer ?? string.Empty);
            feedbackBody.text = item.evaluated && item.feedback != null
                ? Feedback(item.feedback)
                : $"<color={Muted}>Escribe tu respuesta como si contestaras en voz alta al público y pulsa «Evaluar mi respuesta».</color>";
            feedbackScroll.verticalNormalizedPosition = 1f;
            evaluateButton.interactable = !busy;
            evaluateButtonLabel.text = HearMeIcons.Label(HearMeIcons.Sparkle, item.evaluated ? "Evaluar de nuevo" : "Evaluar mi respuesta");
            RefreshRows();
        }

        private async void OnEvaluate()
        {
            PracticeResult result = PracticeSessionStore.LastResult;
            TranscriptionResponse transcription = PracticeSessionStore.LastTranscription;
            if (busy || items == null || selected < 0 || result == null || transcription == null)
            {
                return;
            }

            int index = selected;
            QuestionAnswer item = items[index];
            item.answer = answerInput.text;
            busy = true;
            evaluateButton.interactable = false;
            feedbackBody.text = $"<color={Muted}>Gemini está evaluando tu respuesta…</color>";

            ApiResult<AnswerFeedback> response = await HearMeApiClient.AnswerAsync(new AnswerRequest
            {
                topic = result.topic,
                transcript = transcription.transcript,
                question = item.question.question,
                answer = item.answer,
            });
            busy = false;
            if (this == null)
            {
                return;
            }

            evaluateButton.interactable = true;
            if (!response.Success)
            {
                feedbackBody.text = $"<color={Amber}>No se pudo evaluar la respuesta: {AnalysisController.Escape(response.ErrorMessage)}</color>";
                return;
            }

            item.feedback = response.Data;
            item.evaluated = true;
            SaveToHistory();
            if (selected == index)
            {
                Select(index);
            }
            else
            {
                RefreshRows();
            }
        }

        private static string Feedback(AnswerFeedback f)
        {
            var b = new StringBuilder();
            b.Append($"<b>Relevancia</b> <color={Teal}>{f.relevance}</color>   <b>Claridad</b> <color={Teal}>{f.clarity}</color>   " +
                     $"<b>Coherencia</b> <color={Teal}>{f.coherence}</color>   <b>Argumentación</b> <color={Teal}>{f.argumentation}</color>\n\n");
            if (!string.IsNullOrWhiteSpace(f.summary))
            {
                b.Append(AnalysisController.Escape(f.summary)).Append("\n\n");
            }

            Section(b, "Aspectos correctos", f.correct);
            Section(b, "Aspectos incompletos", f.incomplete);
            Section(b, "Errores conceptuales", f.conceptualErrors);
            Section(b, "Recomendaciones", f.recommendations);
            if (!string.IsNullOrWhiteSpace(f.improvedAnswer))
            {
                b.Append($"<b>Una respuesta mejorada podría ser</b>\n<color={Teal}>«{AnalysisController.Escape(f.improvedAnswer)}»</color>\n\n");
            }

            b.Append($"<size=80%><color={Muted}>Evaluación orientativa generada por Gemini a partir de tu respuesta escrita.</color></size>");
            return b.ToString();
        }

        private static void Section(StringBuilder b, string title, string[] items)
        {
            string body = AnalysisController.Bullets(items);
            if (!string.IsNullOrEmpty(body))
            {
                b.Append($"<b>{title}</b>\n{body}\n\n");
            }
        }

        private static string Level(string level) => string.IsNullOrWhiteSpace(level) ? "Pregunta" : $"Nivel {level}";

        private static void SaveToHistory()
        {
            QuestionAnswer[] snapshot = PracticeSessionStore.LastQuestions;
            PracticeHistory.Update(PracticeSessionStore.CurrentRecordId, r =>
            {
                r.hasQuestions = snapshot != null && snapshot.Length > 0;
                r.questions = snapshot;
            });
        }

        private void OnBack()
        {
            SceneLoader.Load(SceneNames.Analysis);
        }

        private bool HasReferences(bool logErrors = true)
        {
            bool ok = topicLabel != null && statusLabel != null && retryButton != null && backButton != null && workArea != null
                      && listContent != null && questionTemplate != null && questionLabel != null && metaLabel != null
                      && answerInput != null && evaluateButton != null && evaluateButtonLabel != null && feedbackBody != null && feedbackScroll != null;
            if (!ok && logErrors)
            {
                Debug.LogError("[HearMe] QuestionsController tiene referencias sin asignar en el Inspector.", this);
            }

            return ok;
        }
    }
}
