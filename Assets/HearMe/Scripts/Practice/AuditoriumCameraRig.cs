using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HearMe.Practice
{
    /// <summary>
    /// Cámara del auditorio con dos vistas: la del orador (detrás del atril) y la de la sala.
    /// En la vista del orador se puede mirar alrededor manteniendo el clic derecho o deslizando el dedo (celular).
    /// </summary>
    public class AuditoriumCameraRig : MonoBehaviour
    {
        public enum View
        {
            Speaker,
            Hall,
        }

        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Transform speakerAnchor;
        [SerializeField] private Transform hallAnchor;
        [SerializeField, Min(0.1f)] private float smoothing = 4f;

        [Header("Mirar alrededor (vista del orador)")]
        [SerializeField] private float lookSensitivity = 0.12f;
        [SerializeField] private float maxYaw = 55f;
        [SerializeField] private float maxPitch = 20f;
        [SerializeField, Min(0.1f)] private float touchSensitivityMultiplier = 1.5f;

        private bool touchLooking;
        private float yaw;
        private float pitch;

        public View CurrentView { get; private set; } = View.Speaker;

        private void Start()
        {
            if (cameraTransform == null || speakerAnchor == null || hallAnchor == null)
            {
                Debug.LogError("[HearMe] AuditoriumCameraRig tiene referencias sin asignar.", this);
                enabled = false;
                return;
            }

            Transform anchor = CurrentAnchor();
            cameraTransform.SetPositionAndRotation(anchor.position, anchor.rotation);
        }

        public void ToggleView()
        {
            SetView(CurrentView == View.Speaker ? View.Hall : View.Speaker);
        }

        public void SetView(View view)
        {
            CurrentView = view;
            yaw = 0f;
            pitch = 0f;
        }

        private void LateUpdate()
        {
            ReadLookInput();

            Transform anchor = CurrentAnchor();
            Quaternion targetRotation = anchor.rotation * Quaternion.Euler(-pitch, yaw, 0f);
            float t = 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime);
            cameraTransform.position = Vector3.Lerp(cameraTransform.position, anchor.position, t);
            cameraTransform.rotation = Quaternion.Slerp(cameraTransform.rotation, targetRotation, t);
        }

        private void ReadLookInput()
        {
#if ENABLE_INPUT_SYSTEM
            if (CurrentView != View.Speaker)
            {
                touchLooking = false;
                return;
            }

            Vector2 delta = Vector2.zero;
            if (Mouse.current != null && Mouse.current.rightButton.isPressed)
            {
                delta = Mouse.current.delta.ReadValue();
            }
            else
            {
                delta = ReadTouchDelta();
            }

            yaw = Mathf.Clamp(yaw + delta.x * lookSensitivity, -maxYaw, maxYaw);
            pitch = Mathf.Clamp(pitch + delta.y * lookSensitivity, -maxPitch, maxPitch);
#endif
        }

#if ENABLE_INPUT_SYSTEM
        /// <summary>
        /// Celular: deslizar un dedo sobre la escena (no sobre un botón) mueve la mirada.
        /// El desplazamiento se normaliza a la altura de la pantalla para que se sienta igual en cualquier resolución.
        /// </summary>
        private Vector2 ReadTouchDelta()
        {
            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen == null)
            {
                touchLooking = false;
                return Vector2.zero;
            }

            var touch = touchscreen.primaryTouch;
            if (touch.press.wasPressedThisFrame)
            {
                touchLooking = !IsOverUI();
                return Vector2.zero;
            }

            if (!touch.press.isPressed)
            {
                touchLooking = false;
                return Vector2.zero;
            }

            if (!touchLooking)
            {
                return Vector2.zero;
            }

            float screenScale = 1080f / Mathf.Max(1, Screen.height);
            return touch.delta.ReadValue() * screenScale * touchSensitivityMultiplier;
        }

        private static bool IsOverUI()
        {
            EventSystem eventSystem = EventSystem.current;
            return eventSystem != null && eventSystem.IsPointerOverGameObject();
        }
#endif

        private Transform CurrentAnchor()
        {
            return CurrentView == View.Speaker ? speakerAnchor : hallAnchor;
        }
    }
}
