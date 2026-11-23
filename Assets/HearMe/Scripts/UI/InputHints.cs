using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HearMe.UI
{
    /// <summary>
    /// Indica si el estudiante usa pantalla táctil (celular/tableta) para mostrar instrucciones adecuadas
    /// en lugar de atajos de teclado y mouse.
    /// </summary>
    public static class InputHints
    {
        public static bool IsTouchDevice
        {
            get
            {
                if (Application.isMobilePlatform)
                {
                    return true;
                }
#if ENABLE_INPUT_SYSTEM
                return Touchscreen.current != null && Mouse.current == null;
#else
                return false;
#endif
            }
        }
    }
}
