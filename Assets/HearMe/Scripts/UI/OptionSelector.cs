using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace HearMe.UI
{
    /// <summary>
    /// Grupo de botones donde solo una opción está activa (selector segmentado).
    /// La opción elegida se resalta en turquesa.
    /// </summary>
    public class OptionSelector : MonoBehaviour
    {
        [SerializeField] private Button[] options = Array.Empty<Button>();
        [SerializeField, Min(0)] private int selectedIndex;

        private readonly List<UnityAction> listeners = new List<UnityAction>();
        private TMP_Text[] labels;

        public event Action<int> SelectionChanged;

        public int SelectedIndex => selectedIndex;
        public int Count => options.Length;

        private void Awake()
        {
            CacheLabels();
        }

        private void OnEnable()
        {
            listeners.Clear();
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                UnityAction action = () => SetSelected(index, notify: true);
                listeners.Add(action);
                if (options[i] != null)
                {
                    options[i].onClick.AddListener(action);
                }
            }

            Refresh();
        }

        private void OnDisable()
        {
            for (int i = 0; i < options.Length && i < listeners.Count; i++)
            {
                if (options[i] != null)
                {
                    options[i].onClick.RemoveListener(listeners[i]);
                }
            }

            listeners.Clear();
        }

        public void SetSelected(int index, bool notify)
        {
            if (options.Length == 0)
            {
                return;
            }

            int clamped = Mathf.Clamp(index, 0, options.Length - 1);
            bool changed = clamped != selectedIndex;
            selectedIndex = clamped;
            Refresh();

            if (notify && changed)
            {
                SelectionChanged?.Invoke(selectedIndex);
            }
        }

        public Button GetOption(int index)
        {
            return index >= 0 && index < options.Length ? options[index] : null;
        }

        private void CacheLabels()
        {
            labels = new TMP_Text[options.Length];
            for (int i = 0; i < options.Length; i++)
            {
                labels[i] = options[i] != null ? options[i].GetComponentInChildren<TMP_Text>(true) : null;
            }
        }

        private void Refresh()
        {
            if (labels == null || labels.Length != options.Length)
            {
                CacheLabels();
            }

            for (int i = 0; i < options.Length; i++)
            {
                Button button = options[i];
                if (button == null)
                {
                    continue;
                }

                bool selected = i == selectedIndex;
                ColorBlock colors = button.colors;
                colors.normalColor = selected ? HearMePalette.Turquoise : HearMePalette.VioletMuted;
                colors.highlightedColor = selected ? HearMePalette.TurquoiseBright : HearMePalette.Violet;
                colors.pressedColor = selected ? HearMePalette.TurquoiseDark : HearMePalette.VioletDeep;
                colors.selectedColor = colors.highlightedColor;
                button.colors = colors;
                // La transición de color solo se reaplica al cambiar de estado (hover, clic):
                // se fuerza el tono nuevo para que la opción elegida se vea al instante.
                if (button.targetGraphic != null)
                {
                    button.targetGraphic.CrossFadeColor(colors.normalColor * colors.colorMultiplier, 0f, true, true);
                }

                if (labels[i] != null)
                {
                    // Sin negrita: el texto seleccionado mantiene el mismo ancho y no se corta.
                    labels[i].color = selected ? HearMePalette.TextOnAccent : HearMePalette.TextPrimary;
                    labels[i].fontStyle = FontStyles.Normal;
                }
            }
        }
    }
}
