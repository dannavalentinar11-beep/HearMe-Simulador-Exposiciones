using System;
using HearMe.Results;
using HearMe.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HearMe.EditorTools
{
    /// <summary>
    /// Genera la escena «Análisis de tu exposición» (Assets/HearMe/Scenes/Analysis.unity): puntuación orientativa,
    /// criterios, resumen, estructura, fortalezas, aspectos por mejorar, correcciones y próxima práctica.
    /// Menú: HearMe > Construir escena > 5. Análisis con IA.
    /// </summary>
    internal static class AnalysisSceneBuilder
    {
        private const int BuildIndex = 4;

        [MenuItem("HearMe/Construir escena/5. Análisis con IA", priority = 5)]
        private static void BuildFromMenu()
        {
            if (HearMeSceneUtility.ConfirmOverwrite(HearMeEditorPaths.AnalysisScene))
            {
                BuildWithoutPrompt();
            }
        }

        internal static void BuildWithoutPrompt(Action onDone = null)
        {
            HearMeProjectSetup.EnsureFolders();
            HearMeProjectSetup.EnsureTmpThen(() =>
            {
                Build();
                onDone?.Invoke();
            });
        }

        private static void Build()
        {
            Debug.Log("[HearMe] Generando escena Analysis...");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            HearMeUIFactory.CreateUICamera();
            HearMeUIFactory.CreateEventSystem();
            Canvas canvas = HearMeUIFactory.CreateCanvas("AnalysisCanvas");
            Transform root = canvas.transform;
            HearMeUIFactory.CreateBackdrop(root);

            var controller = new GameObject("AnalysisController").AddComponent<AnalysisController>();

            // Encabezado.
            RectTransform header = HearMeUIFactory.CreateRect("Header", root);
            HearMeUIFactory.Place(header, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(120f, -56f), new Vector2(1200f, 0f));
            HearMeUIFactory.AddVerticalLayout(header.gameObject, 6f);
            HearMeUIFactory.FitVertically(header.gameObject);
            TextMeshProUGUI eyebrow = HearMeUIFactory.CreateText("Eyebrow", header, "ANÁLISIS CON IA", 20f, HearMePalette.Turquoise, FontStyles.Bold);
            eyebrow.characterSpacing = 12f;
            HearMeUIFactory.CreateText("Title", header, "Analicemos cómo lo hiciste", 48f, HearMePalette.TextPrimary, FontStyles.Bold);
            TextMeshProUGUI topic = HearMeUIFactory.CreateText("Topic", header, "—", 24f, HearMePalette.TextMuted);
            topic.textWrappingMode = TextWrappingModes.NoWrap;
            topic.overflowMode = TextOverflowModes.Ellipsis;

            Button back = HearMeUIFactory.CreateButton("BackButton", root, HearMeIcons.Label(HearMeIcons.Back, "Volver a resultados"), HearMeButtonStyle.Secondary, 72f);
            HearMeUIFactory.Place((RectTransform)back.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-120f, -70f), new Vector2(320f, 72f));
            Button questions = HearMeUIFactory.CreateButton("QuestionsButton", root, HearMeIcons.Label(HearMeIcons.Groups, "Preguntas del público"), HearMeButtonStyle.Primary, 72f);
            HearMeUIFactory.Place((RectTransform)questions.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-460f, -70f), new Vector2(380f, 72f));

            // Estado (cargando / error) centrado.
            RectTransform statusBox = HearMeUIFactory.CreateRect("StatusBox", root);
            HearMeUIFactory.Place(statusBox, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(1200f, 0f));
            HearMeUIFactory.AddVerticalLayout(statusBox.gameObject, 28f, alignment: TextAnchor.UpperCenter, expandWidth: false);
            HearMeUIFactory.FitVertically(statusBox.gameObject);
            TextMeshProUGUI status = HearMeUIFactory.CreateText("Status", statusBox, "—", 30f, HearMePalette.TextSoft, alignment: TextAlignmentOptions.Center);
            HearMeUIFactory.SetLayoutSize(status.gameObject, preferredWidth: 1200f);
            Button retry = HearMeUIFactory.CreateButton("RetryButton", statusBox, HearMeIcons.Label(HearMeIcons.Refresh, "Reintentar"), HearMeButtonStyle.Primary, 72f);
            HearMeUIFactory.SetLayoutSize(retry.gameObject, preferredWidth: 280f, preferredHeight: 72f, flexibleWidth: 0f);

            // Contenido con desplazamiento.
            RectTransform content = BuildScroll(root, out GameObject scrollRoot);

            RectTransform topRow = HearMeUIFactory.CreateRect("ScoreRow", content);
            HorizontalLayoutGroup rowLayout = HearMeUIFactory.AddHorizontalLayout(topRow.gameObject, 24f, TextAnchor.UpperLeft);
            rowLayout.childForceExpandHeight = true;

            Image scoreCard = HearMeUIFactory.CreateCard("ScoreCard", topRow, new RectOffset(44, 44, 36, 36), 8f);
            HearMeUIFactory.SetLayoutSize(scoreCard.gameObject, preferredWidth: 480f, flexibleWidth: 0f).minWidth = 480f;
            TextMeshProUGUI scoreCaption = HearMeUIFactory.CreateText("Caption", scoreCard.transform, "PUNTUACIÓN ORIENTATIVA", 18f, HearMePalette.TextMuted, FontStyles.Bold);
            scoreCaption.characterSpacing = 8f;
            // Anillo de puntuación: pista violeta + relleno radial turquesa + número al centro.
            RectTransform ringBox = HearMeUIFactory.CreateRect("ScoreRingBox", scoreCard.transform);
            HearMeUIFactory.SetLayoutSize(ringBox.gameObject, preferredWidth: 280f, preferredHeight: 280f, flexibleWidth: 0f);
            Image track = HearMeUIFactory.CreateImage("RingTrack", ringBox, HearMeSpriteGenerator.Ring, HearMePalette.VioletMuted);
            HearMeUIFactory.Place(track.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260f, 260f));
            Image ring = HearMeUIFactory.CreateImage("ScoreRing", ringBox, HearMeSpriteGenerator.Ring, HearMePalette.Turquoise);
            HearMeUIFactory.Place(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260f, 260f));
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = true;
            ring.fillAmount = 0f;
            TextMeshProUGUI score = HearMeUIFactory.CreateText("OverallScore", ringBox, "—", 96f, HearMePalette.TextPrimary, FontStyles.Bold,
                TextAlignmentOptions.Center);
            score.textWrappingMode = TextWrappingModes.NoWrap;
            HearMeUIFactory.Place(score.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260f, 140f));
            HearMeUIFactory.CreateText("Note", scoreCard.transform,
                "Promedio de los criterios que se pudieron medir. Un criterio «No disponible» no suma ni resta.", 20f, HearMePalette.TextMuted);

            Image criteriaCard = HearMeUIFactory.CreateCard("CriteriaCard", topRow, new RectOffset(44, 44, 36, 36), 14f);
            HearMeUIFactory.SetLayoutSize(criteriaCard.gameObject, flexibleWidth: 1f);
            HearMeUIFactory.CreateText("Title", criteriaCard.transform, "Evaluación por criterio", 30f, HearMePalette.TextPrimary, FontStyles.Bold);
            TextMeshProUGUI criteria = HearMeUIFactory.CreateText("Criteria", criteriaCard.transform, "—", 23f, HearMePalette.TextPrimary);
            criteria.lineSpacing = 6f;

            TextMeshProUGUI overview = Section(content, "OverviewCard", "Resumen general", out _);
            TextMeshProUGUI structure = Section(content, "StructureCard", "Estructura del discurso", out _);
            TextMeshProUGUI strengths = Section(content, "StrengthsCard", "Fortalezas", out GameObject strengthsCard);
            TextMeshProUGUI improvements = Section(content, "ImprovementsCard", "Aspectos por mejorar", out GameObject improvementsCard);
            TextMeshProUGUI corrections = Section(content, "CorrectionsCard", "Correcciones personalizadas", out GameObject correctionsCard);
            TextMeshProUGUI next = Section(content, "NextPracticeCard", "Para tu próxima práctica", out GameObject nextCard);

            // Guion mejorado opcional y descargable.
            TextMeshProUGUI scriptBody = Section(content, "ScriptCard", "Guion mejorado (opcional)", out GameObject scriptCard);
            RectTransform scriptButtons = HearMeUIFactory.CreateRect("ScriptButtons", scriptCard.transform);
            HorizontalLayoutGroup scriptRow = HearMeUIFactory.AddHorizontalLayout(scriptButtons.gameObject, 16f);
            scriptRow.childForceExpandWidth = false;
            HearMeUIFactory.SetLayoutSize(scriptButtons.gameObject, preferredHeight: 68f, flexibleWidth: 1f);
            Button generate = HearMeUIFactory.CreateButton("ScriptGenerateButton", scriptButtons, HearMeIcons.Label(HearMeIcons.Sparkle, "Generar guion mejorado"), HearMeButtonStyle.Primary, 68f);
            HearMeUIFactory.SetLayoutSize(generate.gameObject, preferredWidth: 380f, preferredHeight: 68f, flexibleWidth: 0f);
            Button download = HearMeUIFactory.CreateButton("ScriptDownloadButton", scriptButtons, HearMeIcons.Label(HearMeIcons.Download, "Descargar en Word (.docx)"), HearMeButtonStyle.Primary, 68f);
            HearMeUIFactory.SetLayoutSize(download.gameObject, preferredWidth: 380f, preferredHeight: 68f, flexibleWidth: 0f);
            Button folder = HearMeUIFactory.CreateButton("ScriptFolderButton", scriptButtons, HearMeIcons.Label(HearMeIcons.Folder, "Abrir carpeta de guiones"), HearMeButtonStyle.Secondary, 68f);
            HearMeUIFactory.SetLayoutSize(folder.gameObject, preferredWidth: 380f, preferredHeight: 68f, flexibleWidth: 0f);

            TextMeshProUGUI footer = HearMeUIFactory.CreateText("Footer", content, "—", 19f, HearMePalette.TextMuted);
            footer.margin = new Vector4(8f, 0f, 8f, 24f);

            HearMeSceneUtility.Wire(controller, "topicLabel", topic);
            HearMeSceneUtility.Wire(controller, "statusLabel", status);
            HearMeSceneUtility.Wire(controller, "retryButton", retry);
            HearMeSceneUtility.Wire(controller, "backButton", back);
            HearMeSceneUtility.Wire(controller, "questionsButton", questions);
            HearMeSceneUtility.Wire(controller, "scrollRoot", scrollRoot);
            HearMeSceneUtility.Wire(controller, "overallScoreLabel", score);
            HearMeSceneUtility.Wire(controller, "scoreRing", ring);
            HearMeSceneUtility.Wire(controller, "criteriaLabel", criteria);
            HearMeSceneUtility.Wire(controller, "overviewBody", overview);
            HearMeSceneUtility.Wire(controller, "structureBody", structure);
            HearMeSceneUtility.Wire(controller, "strengthsCard", strengthsCard);
            HearMeSceneUtility.Wire(controller, "strengthsBody", strengths);
            HearMeSceneUtility.Wire(controller, "improvementsCard", improvementsCard);
            HearMeSceneUtility.Wire(controller, "improvementsBody", improvements);
            HearMeSceneUtility.Wire(controller, "correctionsCard", correctionsCard);
            HearMeSceneUtility.Wire(controller, "correctionsBody", corrections);
            HearMeSceneUtility.Wire(controller, "nextCard", nextCard);
            HearMeSceneUtility.Wire(controller, "nextBody", next);
            HearMeSceneUtility.Wire(controller, "footerLabel", footer);
            HearMeSceneUtility.Wire(controller, "scriptBody", scriptBody);
            HearMeSceneUtility.Wire(controller, "scriptGenerateButton", generate);
            HearMeSceneUtility.Wire(controller, "scriptDownloadButton", download);
            HearMeSceneUtility.Wire(controller, "scriptFolderButton", folder);
            HearMeUIFactory.SelectFirst(back.gameObject);

            HearMeSceneUtility.SaveScene(scene, HearMeEditorPaths.AnalysisScene);
            HearMeSceneUtility.AddToBuild(HearMeEditorPaths.AnalysisScene, BuildIndex);
            Debug.Log($"[HearMe] Escena Analysis generada y agregada al build (posición {BuildIndex}).");
        }

        private static RectTransform BuildScroll(Transform root, out GameObject scrollRoot)
        {
            RectTransform area = HearMeUIFactory.CreateRect("ScrollArea", root);
            HearMeUIFactory.Stretch(area);
            area.offsetMin = new Vector2(120f, 32f);
            area.offsetMax = new Vector2(-120f, -230f);
            var scroll = area.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            // Imagen invisible para recibir el arrastre del mouse o del dedo.
            area.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);

            RectTransform viewport = HearMeUIFactory.CreateRect("Viewport", area);
            HearMeUIFactory.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = HearMeUIFactory.CreateRect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            HearMeUIFactory.AddVerticalLayout(content.gameObject, 24f);
            HearMeUIFactory.FitVertically(content.gameObject);

            scroll.viewport = viewport;
            scroll.content = content;
            scrollRoot = area.gameObject;
            return content;
        }

        private static TextMeshProUGUI Section(Transform content, string name, string title, out GameObject card)
        {
            Image image = HearMeUIFactory.CreateCard(name, content, new RectOffset(44, 44, 32, 36), 14f);
            HearMeUIFactory.CreateText("Title", image.transform, title, 30f, HearMePalette.TextPrimary, FontStyles.Bold);
            TextMeshProUGUI body = HearMeUIFactory.CreateText("Body", image.transform, "—", 23f, HearMePalette.TextSoft);
            body.lineSpacing = 6f;
            card = image.gameObject;
            return body;
        }
    }
}
