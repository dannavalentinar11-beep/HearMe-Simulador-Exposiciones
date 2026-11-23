/** Error con un mensaje apto para mostrar al estudiante y un código HTTP. */
export class HearMeError extends Error {
  constructor(status, code, message) {
    super(message);
    this.status = status;
    this.code = code;
  }
}

export const notConfigured = () =>
  new HearMeError(503, 'gemini_not_configured',
    'El análisis con IA no está configurado: falta la clave de Gemini en backend/.env.');

/** Traduce los errores de la API de Gemini a mensajes comprensibles (sin exponer detalles internos). */
export function fromGeminiStatus(status, detail = '') {
  if (status === 400 && /api key/i.test(detail)) {
    return new HearMeError(502, 'gemini_bad_key', 'La clave de Gemini no es válida. Revísala en backend/.env.');
  }
  if (status === 401 || status === 403) {
    return new HearMeError(502, 'gemini_bad_key', 'Gemini rechazó la clave. Revisa que sea correcta y esté activa.');
  }
  if (status === 404) {
    return new HearMeError(502, 'gemini_model', 'El modelo de Gemini configurado no existe o no está disponible para tu clave.');
  }
  if (status === 429) {
    return new HearMeError(429, 'gemini_quota', 'Se alcanzó el límite de uso de Gemini. Espera un minuto e inténtalo de nuevo.');
  }
  if (status >= 500) {
    return new HearMeError(502, 'gemini_unavailable', 'Gemini no está disponible en este momento. Inténtalo más tarde.');
  }
  return new HearMeError(502, 'gemini_error', 'Gemini no pudo procesar la solicitud.');
}
