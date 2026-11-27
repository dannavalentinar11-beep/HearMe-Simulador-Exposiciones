import { HearMeError } from './errors.js';

/**
 * Acceso desde internet (solo cuando el servidor se publica, p. ej. en Render):
 * - CORS: solo los orígenes de ALLOWED_ORIGINS (la página web de HearMe) pueden llamar al servidor.
 * - Límite de uso: protege la cuota de Gemini de la dueña de la clave. Cada llamada a la IA cuenta;
 *   hay un máximo por persona (dirección IP) por hora y un máximo total por día.
 * En el equipo del estudiante (sin ALLOWED_ORIGINS) no cambia nada.
 */
export function corsMiddleware(allowedOrigins) {
  const allowed = new Set(allowedOrigins);
  return (req, res, next) => {
    const origin = req.headers.origin;
    if (origin && allowed.has(origin)) {
      res.setHeader('Access-Control-Allow-Origin', origin);
      res.setHeader('Vary', 'Origin');
      res.setHeader('Access-Control-Allow-Methods', 'GET, POST, OPTIONS');
      res.setHeader('Access-Control-Allow-Headers', 'Content-Type');
      res.setHeader('Access-Control-Max-Age', '600');
    }

    if (req.method === 'OPTIONS') {
      return res.sendStatus(origin && allowed.has(origin) ? 204 : 403);
    }

    return next();
  };
}

export function usageLimiter({ perIpPerHour, perDay, now = () => Date.now() }) {
  const perIp = new Map(); // ip -> marcas de tiempo de la última hora
  let day = dayKey(now());
  let dayCount = 0;

  return (req, _res, next) => {
    const t = now();
    if (dayKey(t) !== day) {
      day = dayKey(t);
      dayCount = 0;
    }

    if (perDay > 0 && dayCount >= perDay) {
      return next(new HearMeError(429, 'daily_limit', 'Se alcanzó el límite diario de análisis con IA de la versión web. Vuelve a intentarlo mañana o usa la versión para Windows.'));
    }

    const ip = req.ip || 'desconocida';
    const recent = (perIp.get(ip) || []).filter((stamp) => t - stamp < 60 * 60 * 1000);
    if (perIpPerHour > 0 && recent.length >= perIpPerHour) {
      perIp.set(ip, recent);
      return next(new HearMeError(429, 'rate_limited', 'Usaste el máximo de análisis con IA por hora en la versión web. Espera un rato y vuelve a intentarlo.'));
    }

    recent.push(t);
    perIp.set(ip, recent);
    dayCount += 1;
    return next();
  };
}

const dayKey = (t) => new Date(t).toISOString().slice(0, 10);
