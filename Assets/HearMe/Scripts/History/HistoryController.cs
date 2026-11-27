using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HearMe.AI;
using HearMe.Audio;
using HearMe.Core;
using HearMe.Practice;
using HearMe.Results;
using HearMe.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HearMe.History
{
    /// <summary>
    /// Pantalla «Historial de prácticas»: lista de sesiones guardadas en este equipo, detalle con resultados,
    /// análisis y correcciones, reproducción del audio, guion y evolución de la puntuación cuando hay datos reales.
    /// </summary>
    public class HistoryController : MonoBehaviour
    {
        private static readonly string Turquoise = "#" + ColorUtility.ToHtmlStringRGB(HearMePalette.Turquoise);
        private static readonly string Muted = "#" + ColorUtility.ToHtmlStringRGB(HearMePalette.TextMuted);

        [Header("Lista")]
        [SerializeField] private RectTransform listContent;
        [SerializeField] private Button rowTemplate;
        [SerializeField] private TMP_Text emptyLabel;
        [SerializeField] private TMP_Text evolutionLabel;

        [Header("Detalle")]
        [SerializeField] private GameObject detailRoot;
        [SerializeField] private TMP_Text detailTitle;
        [SerializeField] private TMP_Text detailBody;
        [SerializeField] private ScrollRect detailScroll;
        [SerializeField] private Button playButton;
        [SerializeField] private TMP_Text playButtonLabel;
        [SerializeField] private Button scriptButton;
        [SerializeField] private Button deleteButton;
        [SerializeField] private AudioSource audioSource;

        [Header("Confirmación de borrado")]
        [SerializeField] private UIPanel confirmPanel;
        [SerializeField] private TMP_Text confirmText;
        [SerializeField] private Button confirmYesButton;
        [SerializeField] private Button confirmNoButton;

        [SerializeField] private Button backButton;

        private readonly List<Button> rows = new List<Button>();
        private List<PracticeRecord> records = new List<PracticeRecord>();
        private PracticeRecord selected;

        private void OnEnable()
        {
            if (!HasReferences())
            {
                enabled = false;
                return;
            }

            playButton.onClick.AddListener(OnPlay);
            scriptButton.onClick.AddListener(OnScript);
            deleteButton.onClick.AddListener(OnDelete);
            confirmYesButton.onClick.AddListener(OnConfirmDelete);
            confirmNoButton.onClick.AddListener(confirmPanel.Hide);
            backButton.onClick.AddListener(OnBack);
        }

        private void OnDisable()
        {
            if (!HasReferences(logErrors: false))
            {
                return;
            }

            playButton.onClick.RemoveListener(OnPlay);
            scriptButton.onClick.RemoveListener(OnScript);
            deleteButton.onClick.RemoveListener(OnDelete);
            confirmYesButton.onClick.RemoveListener(OnConfirmDelete);
            confirmNoButton.onClick.RemoveListener(confirmPanel.Hide);
            backButton.onClick.RemoveListener(OnBack);
        }

        private void Start()
        {
            rowTemplate.gameObject.SetActive(false);
            Reload();
        }

        private void Update()
        {
            if (selected != null && playButtonLabel != null)
            {
                playButtonLabel.text = audioSource.isPlaying
                    ? HearMeIcons.Label(HearMeIcons.Stop, "Detener audio")
                    : HearMeIcons.Label(HearMeIcons.Headphones, "Escuchar mi audio");
            }
        }

        private void Reload()
        {
            records = PracticeHistory.LoadAll();
            foreach (Button row in rows)
            {
                Destroy(row.gameObject);
            }

            rows.Clear();
            emptyLabel.gameObject.SetActive(records.Count == 0);
            evolutionLabel.text = Evolution(records);

            foreach (PracticeRecord record in records)
            {
                Button row = Instantiate(rowTemplate, listContent);
                row.gameObject.SetActive(true);
                row.name = "Row_" + record.id;
                row.GetComponentInChildren<TMP_Text>().text = RowText(record);
                PracticeRecord captured = record;
                row.onClick.AddListener(() => Select(captured));
                rows.Add(row);
            }

            Select(records.FirstOrDefault());
        }

        private static string RowText(PracticeRecord r)
        {
            string topic = string.IsNullOrWhiteSpace(r.result.topic) ? "Tema sin definir" : ResultsEscape(r.result.topic);
            string score = r.HasScore ? $"<color={Turquoise}><b>{r.overallScore}</b>/100</color>" : $"<color={Muted}>sin análisis</color>";
            string audio = r.hasAudio ? " · con audio" : string.Empty;
            return $"<b>{topic}</b>\n<size=80%><color={Muted}>{r.Date:dd/MM/yyyy HH:mm} · {PracticeFormat.Duration(r.result.durationSeconds)}{audio}</color></size>  <size=80%>{score}</size>";
        }

        /// <summary>Evolución con prácticas analizadas reales (al menos dos); si no hay, lo dice.</summary>
        private static string Evolution(List<PracticeRecord> all)
        {
            List<PracticeRecord> scored = all.Where(r => r.HasScore).OrderBy(r => r.Date).ToList();
            if (scored.Count < 2)
            {
                return all.Count == 0
                    ? "Aún no tienes prácticas guardadas."
                    : "Evolución: necesitas al menos dos prácticas con análisis con IA para comparar.";
            }

            IEnumerable<PracticeRecord> recent = scored.Skip(System.Math.Max(0, scored.Count - 8));
            int delta = scored[scored.Count - 1].overallScore - scored[0].overallScore;
            string trend = delta > 0 ? $"<color={Turquoise}>+{delta}</color>" : delta.ToString();
            string demo = scored.Any(r => r.id != null && r.id.StartsWith("ejemplo-"))
                ? "  <color=#E9A96B>· incluye prácticas de ejemplo (demostración)</color>"
                : string.Empty;
            return $"Evolución de tu puntuación: {string.Join("  →  ", recent.Select(r => r.overallScore))}   ({trend} desde tu primera práctica analizada, {scored.Count} prácticas){demo}";
        }

        private void Select(PracticeRecord record)
        {
            audioSource.Stop();
            selected = record;
            detailRoot.SetActive(record != null);
            if (record == null)
            {
                return;
            }

            for (int i = 0; i < rows.Count; i++)
            {
                ColorBlock colors = rows[i].colors;
                colors.normalColor = records[i] == record ? HearMePalette.VioletDeep : HearMePalette.VioletMuted;
                rows[i].colors = colors;
                rows[i].targetGraphic.CrossFadeColor(colors.normalColor, 0f, true, true);
            }

            detailTitle.text = string.IsNullOrWhiteSpace(record.result.topic) ? "Tema sin definir" : record.result.topic;
            detailBody.text = Detail(record);
            playButton.gameObject.SetActive(record.hasAudio);
            scriptButton.gameObject.SetActive(record.hasScript && record.script != null);
            detailScroll.verticalNormalizedPosition = 1f;
        }

        private static string Detail(PracticeRecord r)
        {
            PracticeResult result = r.result;
            var b = new StringBuilder();
            b.Append($"<color={Muted}>{PracticeFormat.Date(r.Date)}</color>\n");
            b.Append($"<b>Modalidad:</b> {PracticeOptions.GetLabel(result.modality)}   <b>Dificultad:</b> {PracticeOptions.GetLabel(result.difficulty)}\n");
            b.Append($"<b>Duración:</b> {PracticeFormat.Duration(result.durationSeconds)} de {PracticeFormat.Duration(result.TargetSeconds)} · {PracticeFormat.TargetComparison(result)}\n");
            b.Append($"<b>Voz:</b> {ResultsEscape(PracticeFormat.VoiceSummary(result))}\n");

            if (!r.hasAnalysis || r.analysis == null)
            {
                b.Append($"\n<color={Muted}>Esta práctica no tiene análisis con IA.</color>\n");
            }
            else
            {
                SpeechMetricsResult metrics = r.hasTranscription && r.transcription != null
                    ? SpeechMetrics.Compute(r.transcription.transcript, r.transcription.audioSeconds > 0 ? r.transcription.audioSeconds : result.recordedSeconds)
                    : null;
                List<CriterionScore> criteria = SpeechScoring.Criteria(r.analysis, metrics, result);
                int? overall = SpeechScoring.Overall(criteria);
                b.Append($"\n<size=130%><b>Puntuación orientativa: <color={Turquoise}>{(overall.HasValue ? overall.Value.ToString() : "—")}</color>/100</b></size>\n");
                b.Append(AnalysisController.DescribeCriteria(criteria)).Append("\n\n");
                Section(b, "Resumen", AnalysisController.Escape(r.analysis.summary));
                Section(b, "Estructura", AnalysisController.Structure(r.analysis.structure));
                Section(b, "Fortalezas", AnalysisController.Strengths(r.analysis.strengths));
                Section(b, "Aspectos por mejorar", AnalysisController.Bullets(r.analysis.improvements));
                Section(b, "Correcciones", AnalysisController.Corrections(r.analysis.corrections));
                Section(b, "Para tu próxima práctica", AnalysisController.Bullets(r.analysis.nextPractice));
            }

            if (r.hasQuestions && r.questions != null)
            {
                var qa = new StringBuilder();
                int n = 1;
                foreach (QuestionAnswer item in r.questions)
                {
                    if (item?.question == null)
                    {
                        continue;
                    }

                    qa.Append($"<b>{n++}. {AnalysisController.Escape(item.question.question)}</b>\n");
                    if (item.evaluated && item.feedback != null)
                    {
                        qa.Append($"<color={Muted}>Tu respuesta: {AnalysisController.Escape(item.answer)}</color>\n");
                        qa.Append($"Relevancia {item.feedback.relevance} · Claridad {item.feedback.clarity} · Coherencia {item.feedback.coherence} · Argumentación {item.feedback.argumentation}\n\n");
                    }
                    else
                    {
                        qa.Append($"<color={Muted}>Sin responder.</color>\n\n");
                    }
                }

                Section(b, "Preguntas del público", qa.ToString().TrimEnd());
            }

            if (r.hasTranscription && r.transcription != null && !string.IsNullOrWhiteSpace(r.transcription.transcript))
            {
                Section(b, "Transcripción", $"<color={Muted}>{AnalysisController.Escape(r.transcription.transcript)}</color>");
            }

            return b.ToString().TrimEnd();
        }

        private static void Section(StringBuilder b, string title, string body)
        {
            if (!string.IsNullOrWhiteSpace(body))
            {
                b.Append($"<size=115%><b>{title}</b></size>\n{body}\n\n");
            }
        }

        private static string ResultsEscape(string text) => AnalysisController.Escape(text);

        private void OnPlay()
        {
            if (selected == null || !selected.hasAudio)
            {
                return;
            }

            if (audioSource.isPlaying)
            {
                audioSource.Stop();
                return;
            }

            try
            {
                if (audioSource.clip != null)
                {
                    Destroy(audioSource.clip);
                }

                audioSource.clip = WavDecoder.ToClip(File.ReadAllBytes(PracticeHistory.AudioPathOf(selected.id)), selected.id);
                audioSource.Play();
            }
            catch (System.Exception exception)
            {
                Debug.LogError($"[HearMe] No se pudo reproducir el audio: {exception.Message}");
                detailBody.text = $"<color=#FF7A93>No se pudo reproducir el audio de esta práctica.</color>\n\n" + Detail(selected);
            }
        }

        private void OnScript()
        {
            if (selected?.script == null)
            {
                return;
            }

            string path = selected.scriptFile;
            if (string.IsNullOrEmpty(path) || !File.Exists(path) || !path.EndsWith(".docx"))
            {
                path = ScriptExporter.SaveDocx(selected.result.topic, selected.Date, selected.script, PracticeFormat.Date(selected.Date));
                string saved = path;
                PracticeHistory.Update(selected.id, r => r.scriptFile = saved);
                selected.scriptFile = path;
            }

            ScriptExporter.Open(path);
        }

        private void OnDelete()
        {
            if (selected == null)
            {
                return;
            }

            confirmText.text = $"Se borrará la práctica «{selected.result.topic}» del {selected.Date:dd/MM/yyyy HH:mm}" +
                               (selected.hasAudio ? ", incluido su audio" : string.Empty) + ". Esta acción no se puede deshacer.";
            confirmPanel.Show();
        }

        private void OnConfirmDelete()
        {
            confirmPanel.Hide();
            if (selected == null)
            {
                return;
            }

            audioSource.Stop();
            PracticeHistory.Delete(selected.id);
            if (PracticeSessionStore.CurrentRecordId == selected.id)
            {
                PracticeSessionStore.CurrentRecordId = null;
            }

            Reload();
        }

        private void OnBack()
        {
            SceneLoader.Load(SceneNames.MainMenu);
        }

        private bool HasReferences(bool logErrors = true)
        {
            bool ok = listContent != null && rowTemplate != null && emptyLabel != null && evolutionLabel != null && detailRoot != null
                      && detailTitle != null && detailBody != null && detailScroll != null && playButton != null && playButtonLabel != null
                      && scriptButton != null && deleteButton != null && audioSource != null && confirmPanel != null && confirmText != null
                      && confirmYesButton != null && confirmNoButton != null && backButton != null;
            if (!ok && logErrors)
            {
                Debug.LogError("[HearMe] HistoryController tiene referencias sin asignar en el Inspector.", this);
            }

            return ok;
        }
    }
}
