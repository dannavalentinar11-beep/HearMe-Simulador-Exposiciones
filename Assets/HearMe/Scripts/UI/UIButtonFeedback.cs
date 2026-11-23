using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HearMe.UI
{
    /// <summary>
    /// Respuesta de escala para botones (hover, presionado, selección con teclado).
    /// Complementa la transición de color del componente Button.
    /// </summary>
    [RequireComponent(typeof(Selectable))]
    public class UIButtonFeedback : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler
    {
        [SerializeField] private float hoverScale = 1.035f;
        [SerializeField] private float pressedScale = 0.97f;
        [SerializeField] private float speed = 16f;

        private Selectable selectable;
        private Vector3 baseScale;
        private bool hovered;
        private bool pressed;
        private bool selected;

        private void Awake()
        {
            selectable = GetComponent<Selectable>();
            baseScale = transform.localScale;
        }

        private void OnDisable()
        {
            hovered = pressed = selected = false;
            transform.localScale = baseScale;
        }

        private void Update()
        {
            float target = 1f;
            if (selectable.IsInteractable())
            {
                if (pressed)
                {
                    target = pressedScale;
                }
                else if (hovered || selected)
                {
                    target = hoverScale;
                }
            }

            Vector3 goal = baseScale * target;
            transform.localScale = Vector3.Lerp(transform.localScale, goal, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));
        }

        public void OnPointerEnter(PointerEventData eventData) => hovered = true;

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            pressed = false;
        }

        public void OnPointerDown(PointerEventData eventData) => pressed = true;

        public void OnPointerUp(PointerEventData eventData) => pressed = false;

        public void OnSelect(BaseEventData eventData) => selected = true;

        public void OnDeselect(BaseEventData eventData) => selected = false;
    }
}
