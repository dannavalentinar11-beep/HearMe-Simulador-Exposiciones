using HearMe.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace HearMe.EditorTools
{
    public enum HearMeButtonStyle
    {
        Primary,
        Secondary,
        Ghost,
    }

    /// <summary>
    /// Fábrica de elementos de interfaz con el estilo de HearMe. Solo se usa en el Editor
    /// para generar escenas; los objetos resultantes quedan editables en el Inspector.
    /// </summary>
    internal static class HearMeUIFactory
    {
        public static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

        // ---------- Escena ----------

        public static Camera CreateUICamera()
        {
            var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            go.tag = "MainCamera";
            var camera = go.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = HearMePalette.NightDeep;
            camera.cullingMask = 0;
            camera.orthographic = true;
            return camera;
        }

        public static void CreateEventSystem()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        public static Canvas CreateCanvas(string name, int sortingOrder = 0)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<AdaptiveCanvasScaler>(); // celulares y tabletas: la interfaz siempre cabe completa
            return canvas;
        }

        // ---------- Layout ----------

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        public static void Stretch(RectTransform rect, float padding = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
        }

        public static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        public static VerticalLayoutGroup AddVerticalLayout(GameObject go, float spacing, RectOffset padding = null,
            TextAnchor alignment = TextAnchor.UpperLeft, bool expandWidth = true)
        {
            var layout = go.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding ?? new RectOffset();
            layout.childAlignment = alignment;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = expandWidth;
            layout.childForceExpandHeight = false;
            return layout;
        }

        public static HorizontalLayoutGroup AddHorizontalLayout(GameObject go, float spacing,
            TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var layout = go.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = alignment;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return layout;
        }

        public static void FitVertically(GameObject go)
        {
            var fitter = go.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        public static LayoutElement SetLayoutSize(GameObject go, float preferredWidth = -1f, float preferredHeight = -1f, float flexibleWidth = -1f)
        {
            var element = go.GetComponent<LayoutElement>();
            if (element == null)
            {
                element = go.AddComponent<LayoutElement>();
            }

            element.preferredWidth = preferredWidth;
            element.preferredHeight = preferredHeight;
            element.flexibleWidth = flexibleWidth;
            if (preferredHeight > 0f)
            {
                element.minHeight = preferredHeight;
            }

            return element;
        }

        // ---------- Gráficos ----------

        public static Image CreateImage(string name, Transform parent, Sprite sprite, Color color, bool sliced = false, bool raycastTarget = false)
        {
            RectTransform rect = CreateRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.raycastTarget = raycastTarget;
            return image;
        }

        /// <summary>
        /// Texto con la tipografía de HearMe: Sora para títulos (negrita de 30 px o más), Inter SemiBold para etiquetas
        /// en negrita e Inter Regular para el resto. La negrita usa el peso real de la fuente, no negrita simulada.
        /// </summary>
        public static TextMeshProUGUI CreateText(string name, Transform parent, string text, float size, Color color,
            FontStyles style = FontStyles.Normal, TextAlignmentOptions alignment = TextAlignmentOptions.Left)
        {
            RectTransform rect = CreateRect(name, parent);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            bool bold = (style & FontStyles.Bold) != 0;
            TMP_FontAsset font = bold ? (size >= 30f ? HearMeFonts.Heading : HearMeFonts.BodySemi) : HearMeFonts.Body;
            if (font != null)
            {
                label.font = font;
                style &= ~FontStyles.Bold;
            }

            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.fontStyle = style;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            return label;
        }

        /// <summary>
        /// Fondo del menú: renderizado del auditorio 3D con un velo azul noche (más opaco a la izquierda, donde va el texto)
        /// y los brillos de la marca. Si no se puede renderizar, usa el fondo común.
        /// </summary>
        public static void CreateHeroBackdrop(Transform root)
        {
            Sprite photo = HearMeMenuBackdrop.GetOrRender();
            if (photo == null)
            {
                CreateBackdrop(root);
                return;
            }

            Image image = CreateImage("AuditoriumPhoto", root, photo, Color.white);
            Stretch(image.rectTransform);
            var fitter = image.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = photo.rect.width / photo.rect.height;

            Image tint = CreateImage("Tint", root, null, HearMePalette.WithAlpha(HearMePalette.NightDeep, 0.66f));
            Stretch(tint.rectTransform);
            Image scrim = CreateImage("Scrim", root, HearMeSpriteGenerator.Scrim, HearMePalette.NightDeep);
            Stretch(scrim.rectTransform);

            Image violetGlow = CreateImage("GlowViolet", root, HearMeSpriteGenerator.Glow, HearMePalette.WithAlpha(HearMePalette.Violet, 0.35f));
            Place(violetGlow.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-200f, -120f), new Vector2(1000f, 1000f));
            Image turquoiseGlow = CreateImage("GlowTurquoise", root, HearMeSpriteGenerator.Glow, HearMePalette.WithAlpha(HearMePalette.Turquoise, 0.16f));
            Place(turquoiseGlow.rectTransform, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(160f, 100f), new Vector2(900f, 900f));
        }

        /// <summary>Fondo común de las pantallas: degradado azul noche con brillos violeta y turquesa.</summary>
        public static void CreateBackdrop(Transform root)
        {
            Image background = CreateImage("Background", root, HearMeSpriteGenerator.Background, Color.white);
            Stretch(background.rectTransform);

            Image violetGlow = CreateImage("GlowViolet", root, HearMeSpriteGenerator.Glow,
                HearMePalette.WithAlpha(HearMePalette.Violet, 0.45f));
            Place(violetGlow.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(-260f, -180f), new Vector2(1100f, 1100f));

            Image turquoiseGlow = CreateImage("GlowTurquoise", root, HearMeSpriteGenerator.Glow,
                HearMePalette.WithAlpha(HearMePalette.Turquoise, 0.18f));
            Place(turquoiseGlow.rectTransform, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f),
                new Vector2(180f, 120f), new Vector2(900f, 900f));
        }

        /// <summary>
        /// Tarjeta «de cristal»: sombra difusa, relleno translúcido, brillo superior y borde fino, con layout vertical.
        /// La imagen devuelta es la raíz (transparente, recibe clics); el aspecto lo dan capas que no afectan al layout.
        /// </summary>
        public static Image CreateCard(string name, Transform parent, RectOffset padding, float spacing)
        {
            Image card = CreateImage(name, parent, HearMeSpriteGenerator.Rounded, new Color(1f, 1f, 1f, 0f), sliced: true, raycastTarget: true);
            AddSurface(card.rectTransform, HearMePalette.WithAlpha(HearMePalette.Night, 0.86f), shadow: true, border: true, sheen: true, pixelsPerUnit: 0.6f);
            AddVerticalLayout(card.gameObject, spacing, padding);
            return card;
        }

        /// <summary>Capas decorativas detrás del contenido (ignoradas por los layouts).</summary>
        public static Image AddSurface(RectTransform target, Color fill, bool shadow, bool border, bool sheen, float pixelsPerUnit = 1f,
            float shadowAlpha = 0.45f, Color? borderColor = null)
        {
            int index = 0;
            if (shadow)
            {
                Image s = Layer("Shadow", target, HearMeSpriteGenerator.Shadow, new Color(0f, 0f, 0f, shadowAlpha), index++);
                float pad = HearMeSpriteGenerator.ShadowPadding;
                s.rectTransform.offsetMin = new Vector2(-pad, -pad - 10f);
                s.rectTransform.offsetMax = new Vector2(pad, pad - 10f);
            }

            Image fillImage = Layer("Fill", target, HearMeSpriteGenerator.Rounded, fill, index++);
            fillImage.pixelsPerUnitMultiplier = pixelsPerUnit;

            // «sheen» se conserva en la firma por compatibilidad: un brillo con borde duro a media altura
            // se veía como un corte en las tarjetas, así que el volumen lo dan solo la sombra y el borde.
            _ = sheen;

            if (border)
            {
                Image line = Layer("Border", target, HearMeSpriteGenerator.Outline, borderColor ?? new Color(1f, 1f, 1f, 0.09f), index);
                line.pixelsPerUnitMultiplier = pixelsPerUnit;
            }

            return fillImage;
        }

        private static Image Layer(string name, RectTransform parent, Sprite sprite, Color color, int siblingIndex)
        {
            Image image = CreateImage(name, parent, sprite, color, sliced: true);
            Stretch(image.rectTransform);
            image.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            image.transform.SetSiblingIndex(siblingIndex);
            return image;
        }

        // ---------- Controles ----------

        public static TMP_InputField CreateInputField(string name, Transform parent, string placeholder, float height = 68f)
        {
            Image background = CreateImage(name, parent, HearMeSpriteGenerator.Rounded, HearMePalette.NightDeep, sliced: true, raycastTarget: true);
            SetLayoutSize(background.gameObject, preferredHeight: height);
            Layer("Border", background.rectTransform, HearMeSpriteGenerator.Outline, new Color(1f, 1f, 1f, 0.12f), 0);
            var input = background.gameObject.AddComponent<TMP_InputField>();

            RectTransform textArea = CreateRect("Text Area", background.transform);
            Stretch(textArea);
            textArea.offsetMin = new Vector2(24f, 8f);
            textArea.offsetMax = new Vector2(-24f, -8f);
            textArea.gameObject.AddComponent<RectMask2D>();

            TextMeshProUGUI placeholderText = CreateText("Placeholder", textArea, placeholder, 26f,
                HearMePalette.WithAlpha(HearMePalette.TextMuted, 0.7f), FontStyles.Italic, TextAlignmentOptions.MidlineLeft);
            placeholderText.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(placeholderText.rectTransform);

            TextMeshProUGUI text = CreateText("Text", textArea, string.Empty, 26f, HearMePalette.TextPrimary,
                alignment: TextAlignmentOptions.MidlineLeft);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = true;
            Stretch(text.rectTransform);

            input.targetGraphic = background;
            input.textViewport = textArea;
            input.textComponent = text;
            input.placeholder = placeholderText;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.customCaretColor = true;
            input.caretColor = HearMePalette.Turquoise;
            input.caretWidth = 2;
            input.selectionColor = HearMePalette.WithAlpha(HearMePalette.Turquoise, 0.35f);
            input.pointSize = 26f;
            if (TMP_Settings.defaultFontAsset != null)
            {
                input.fontAsset = TMP_Settings.defaultFontAsset;
            }

            ColorBlock colors = input.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.88f, 0.9f, 1f);
            colors.selectedColor = new Color(0.88f, 0.9f, 1f);
            colors.pressedColor = new Color(0.8f, 0.82f, 0.95f);
            input.colors = colors;
            return input;
        }

        /// <summary>
        /// Selector segmentado: botones donde solo uno está activo. Con <paramref name="perRow"/> mayor que 0
        /// las opciones se reparten en varias filas (para textos largos).
        /// </summary>
        public static OptionSelector CreateOptionSelector(string name, Transform parent, string[] labels, float height = 60f,
            int perRow = 0, float fontSize = 24f)
        {
            const float gap = 12f;
            int columns = perRow > 0 ? perRow : labels.Length;
            int rows = Mathf.CeilToInt(labels.Length / (float)columns);

            RectTransform root = CreateRect(name, parent);
            AddVerticalLayout(root.gameObject, gap);
            SetLayoutSize(root.gameObject, preferredHeight: rows * height + (rows - 1) * gap);

            var buttons = new Button[labels.Length];
            RectTransform row = null;
            for (int i = 0; i < labels.Length; i++)
            {
                if (i % columns == 0)
                {
                    row = CreateRect($"Row{i / columns}", root);
                    HorizontalLayoutGroup layout = AddHorizontalLayout(row.gameObject, gap);
                    layout.childForceExpandWidth = true;
                    SetLayoutSize(row.gameObject, preferredHeight: height);
                }

                buttons[i] = CreateButton($"Option{i}", row, labels[i], HearMeButtonStyle.Secondary, height);
                buttons[i].GetComponentInChildren<TextMeshProUGUI>().fontSize = fontSize;
                SetLayoutSize(buttons[i].gameObject, preferredHeight: height, flexibleWidth: 1f);
            }

            var selector = root.gameObject.AddComponent<OptionSelector>();
            var serialized = new SerializedObject(selector);
            SerializedProperty array = serialized.FindProperty("options");
            array.arraySize = buttons.Length;
            for (int i = 0; i < buttons.Length; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = buttons[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return selector;
        }

        public static Button CreateButton(string name, Transform parent, string label, HearMeButtonStyle style, float height = 76f)
        {
            Color baseColor;
            Color hoverColor;
            Color pressedColor;
            Color textColor;

            switch (style)
            {
                case HearMeButtonStyle.Primary:
                    baseColor = HearMePalette.Turquoise;
                    hoverColor = HearMePalette.TurquoiseBright;
                    pressedColor = HearMePalette.TurquoiseDark;
                    textColor = HearMePalette.TextOnAccent;
                    break;
                case HearMeButtonStyle.Secondary:
                    baseColor = HearMePalette.VioletMuted;
                    hoverColor = HearMePalette.Violet;
                    pressedColor = HearMePalette.VioletDeep;
                    textColor = HearMePalette.TextPrimary;
                    break;
                default:
                    baseColor = HearMePalette.WithAlpha(HearMePalette.TextPrimary, 0f);
                    hoverColor = HearMePalette.WithAlpha(HearMePalette.TextPrimary, 0.08f);
                    pressedColor = HearMePalette.WithAlpha(HearMePalette.TextPrimary, 0.14f);
                    textColor = HearMePalette.TextMuted;
                    break;
            }

            // Raíz transparente (recibe clics y se escala); el color lo da la capa «Fill», que es el gráfico de la transición.
            Image background = CreateImage(name, parent, HearMeSpriteGenerator.Rounded, new Color(1f, 1f, 1f, 0f), sliced: true, raycastTarget: true);
            Image fillLayer = AddSurface(background.rectTransform, Color.white,
                shadow: style == HearMeButtonStyle.Primary, border: style == HearMeButtonStyle.Secondary,
                sheen: style == HearMeButtonStyle.Primary, shadowAlpha: 0.35f,
                borderColor: new Color(1f, 1f, 1f, 0.10f));
            if (style == HearMeButtonStyle.Primary)
            {
                // Halo turquesa suave bajo el botón principal.
                Image glow = background.transform.Find("Shadow").GetComponent<Image>();
                glow.color = HearMePalette.WithAlpha(HearMePalette.Turquoise, 0.28f);
            }

            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = fillLayer;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = baseColor,
                highlightedColor = hoverColor,
                pressedColor = pressedColor,
                selectedColor = hoverColor,
                disabledColor = HearMePalette.WithAlpha(baseColor, 0.35f),
                colorMultiplier = 1f,
                fadeDuration = 0.12f,
            };

            background.gameObject.AddComponent<UIButtonFeedback>();
            SetLayoutSize(background.gameObject, preferredHeight: height);

            TextMeshProUGUI text = CreateText("Label", background.transform, label, 27f, textColor, FontStyles.Normal, TextAlignmentOptions.Center);
            text.font = style == HearMeButtonStyle.Primary ? HearMeFonts.HeadingSemi : HearMeFonts.BodyMedium;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(text.rectTransform, 8f);
            return button;
        }

        public static Slider CreateSlider(string name, Transform parent)
        {
            Sprite rounded = HearMeSpriteGenerator.Rounded;
            RectTransform root = CreateRect(name, parent);
            SetLayoutSize(root.gameObject, preferredHeight: 40f);
            var slider = root.gameObject.AddComponent<Slider>();

            Image track = CreateImage("Track", root, rounded, HearMePalette.NightDeep, sliced: true);
            track.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            track.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            track.rectTransform.sizeDelta = new Vector2(0f, 14f);
            track.pixelsPerUnitMultiplier = 3f;

            RectTransform fillArea = CreateRect("Fill Area", root);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.sizeDelta = new Vector2(0f, 14f);
            Image fill = CreateImage("Fill", fillArea, rounded, HearMePalette.Turquoise, sliced: true);
            Stretch(fill.rectTransform);
            fill.pixelsPerUnitMultiplier = 3f;

            RectTransform handleArea = CreateRect("Handle Slide Area", root);
            Stretch(handleArea);
            handleArea.offsetMin = new Vector2(16f, 0f);
            handleArea.offsetMax = new Vector2(-16f, 0f);
            Image handle = CreateImage("Handle", handleArea, rounded, HearMePalette.TextPrimary, sliced: true, raycastTarget: true);
            handle.rectTransform.sizeDelta = new Vector2(32f, 0f);
            handle.rectTransform.anchorMin = new Vector2(0f, 0f);
            handle.rectTransform.anchorMax = new Vector2(0f, 1f);
            handle.pixelsPerUnitMultiplier = 1.4f;

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.8f;
            ColorBlock colors = slider.colors;
            colors.highlightedColor = HearMePalette.TurquoiseBright;
            colors.pressedColor = HearMePalette.Turquoise;
            colors.selectedColor = HearMePalette.TurquoiseBright;
            slider.colors = colors;
            return slider;
        }

        public static Toggle CreateToggle(string name, Transform parent, string label)
        {
            Sprite rounded = HearMeSpriteGenerator.Rounded;
            RectTransform root = CreateRect(name, parent);
            SetLayoutSize(root.gameObject, preferredHeight: 52f);
            AddHorizontalLayout(root.gameObject, 18f);
            var toggle = root.gameObject.AddComponent<Toggle>();

            Image box = CreateImage("Box", root, rounded, HearMePalette.NightDeep, sliced: true, raycastTarget: true);
            box.pixelsPerUnitMultiplier = 2f;
            SetLayoutSize(box.gameObject, preferredWidth: 44f, preferredHeight: 44f);
            Image boxBorder = Layer("Border", box.rectTransform, HearMeSpriteGenerator.Outline, new Color(1f, 1f, 1f, 0.22f), 0);
            boxBorder.pixelsPerUnitMultiplier = 2f;

            Image check = CreateImage("Checkmark", box.transform, rounded, HearMePalette.Turquoise, sliced: true);
            check.pixelsPerUnitMultiplier = 3f;
            Stretch(check.rectTransform, 9f);

            TextMeshProUGUI text = CreateText("Label", root, label, 26f, HearMePalette.TextPrimary);
            SetLayoutSize(text.gameObject, flexibleWidth: 1f);

            toggle.targetGraphic = box;
            toggle.graphic = check;
            toggle.isOn = true;
            ColorBlock colors = toggle.colors;
            colors.highlightedColor = new Color(0.85f, 0.85f, 1f);
            colors.selectedColor = new Color(0.85f, 0.85f, 1f);
            toggle.colors = colors;
            return toggle;
        }

        public static NoticeToast CreateToast(Transform parent)
        {
            Image card = CreateImage("NoticeToast", parent, HearMeSpriteGenerator.Rounded, new Color(1f, 1f, 1f, 0f), sliced: true);
            AddSurface(card.rectTransform, HearMePalette.WithAlpha(HearMePalette.NightSurface, 0.97f), shadow: true, border: true, sheen: false);
            Place(card.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(860f, 84f));
            card.gameObject.AddComponent<CanvasGroup>();
            var toast = card.gameObject.AddComponent<NoticeToast>();

            Image accent = CreateImage("Accent", card.transform, HearMeSpriteGenerator.Rounded, HearMePalette.Turquoise, sliced: true);
            accent.pixelsPerUnitMultiplier = 4f;
            Place(accent.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(8f, 44f));

            TextMeshProUGUI message = CreateText("Message", card.transform, "", 24f, HearMePalette.TextPrimary, alignment: TextAlignmentOptions.MidlineLeft);
            Stretch(message.rectTransform);
            message.rectTransform.offsetMin = new Vector2(48f, 8f);
            message.rectTransform.offsetMax = new Vector2(-24f, -8f);

            HearMeSceneUtility.Wire(toast, "messageLabel", message);
            return toast;
        }

        /// <summary>
        /// Crea un panel modal (fondo oscurecido + tarjeta centrada). Devuelve el UIPanel raíz
        /// y, por parámetro, el contenedor del cuerpo con layout vertical.
        /// </summary>
        public static UIPanel CreateModal(string name, Transform parent, string title, Vector2 cardSize, out RectTransform body)
        {
            Image overlay = CreateImage(name, parent, null, HearMePalette.NightOverlay, raycastTarget: true);
            Stretch(overlay.rectTransform);
            overlay.gameObject.AddComponent<CanvasGroup>();
            var panel = overlay.gameObject.AddComponent<UIPanel>();

            Image card = CreateImage("Card", overlay.transform, HearMeSpriteGenerator.Rounded, new Color(1f, 1f, 1f, 0f), sliced: true, raycastTarget: true);
            AddSurface(card.rectTransform, HearMePalette.WithAlpha(HearMePalette.Night, 0.97f), shadow: true, border: true, sheen: true,
                pixelsPerUnit: 0.6f, shadowAlpha: 0.6f);
            Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, cardSize);
            // expandWidth=false: solo los hijos con flexibleWidth=1 ocupan todo el ancho.
            AddVerticalLayout(card.gameObject, 28f, new RectOffset(64, 64, 56, 56), expandWidth: false);

            Image accent = CreateImage("Accent", card.transform, HearMeSpriteGenerator.Rounded, HearMePalette.Turquoise, sliced: true);
            accent.pixelsPerUnitMultiplier = 4f;
            SetLayoutSize(accent.gameObject, preferredWidth: 72f, preferredHeight: 6f, flexibleWidth: 0f);

            TextMeshProUGUI titleText = CreateText("Title", card.transform, title, 46f, HearMePalette.TextPrimary, FontStyles.Bold);
            titleText.textWrappingMode = TextWrappingModes.NoWrap;
            SetLayoutSize(titleText.gameObject, flexibleWidth: 1f);

            body = CreateRect("Body", card.transform);
            AddVerticalLayout(body.gameObject, 22f);
            SetLayoutSize(body.gameObject, flexibleWidth: 1f).flexibleHeight = 1f;

            HearMeSceneUtility.Wire(panel, "startVisible", false);
            HearMeSceneUtility.Wire(panel, "animatedContent", card.rectTransform);
            return panel;
        }

        /// <summary>Texto largo con desplazamiento vertical (rueda del mouse, arrastre o dedo).</summary>
        public static TextMeshProUGUI CreateScrollText(string name, Transform parent, float fontSize, out ScrollRect scroll)
        {
            Image frame = CreateImage(name, parent, HearMeSpriteGenerator.Rounded, HearMePalette.WithAlpha(HearMePalette.NightDeep, 0.8f),
                sliced: true, raycastTarget: true);
            frame.pixelsPerUnitMultiplier = 0.8f;
            scroll = frame.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            RectTransform viewport = CreateRect("Viewport", frame.transform);
            Stretch(viewport, 24f);
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform contentRect = CreateRect("Content", viewport);
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.sizeDelta = Vector2.zero;
            AddVerticalLayout(contentRect.gameObject, 0f);
            FitVertically(contentRect.gameObject);

            TextMeshProUGUI text = CreateText("Text", contentRect, string.Empty, fontSize, HearMePalette.TextSoft);
            scroll.viewport = viewport;
            scroll.content = contentRect;
            return text;
        }

        public static void SelectFirst(GameObject target)
        {
            var eventSystem = Object.FindAnyObjectByType<EventSystem>();
            if (eventSystem != null)
            {
                eventSystem.firstSelectedGameObject = target;
                EditorUtility.SetDirty(eventSystem);
            }
        }
    }
}
