import express from 'express';
import { config, isGeminiConfigured } from './config.js';
import { corsMiddleware, usageLimiter } from './publicAccess.js';
import { HearMeError } from './errors.js';
import { resolveModel } from './gemini/client.js';
import { transcribe } from './services/transcription.js';
import { analyze } from './services/analysis.js';
import { generateScript } from './services/script.js';
import { evaluateAnswer, generateQuestions } from './services/questions.js';

/** Crea la aplicación Express (separada del arranque para poder probarla). */
export function createApp(options = {}) {
  const app = express();
  app.disable('x-powered-by');

  // Publicado en internet: solo la página web de HearMe puede llamarlo y el uso de la IA tiene límite.
  const allowedOrigins = options.allowedOrigins ?? config.allowedOrigins;
  const isPublicServer = allowedOrigins.length > 0;
  let limit = (_req, _res, next) => next();
  if (isPublicServer) {
    app.set('trust proxy', 1); // Detrás del proxy del servicio de alojamiento: usa la IP real del visitante.
    app.use(corsMiddleware(allowedOrigins));
    limit = usageLimiter({
      perIpPerHour: options.limitPerIpPerHour ?? config.limitPerIpPerHour,
      perDay: options.limitPerDay ?? config.limitPerDay,
    });
  }

  // Estado del servidor: Unity lo consulta para saber si puede ofrecer el análisis con IA.
  app.get('/api/health', async (_req, res) => {
    if (!isGeminiConfigured()) {
      return res.json({ ok: true, geminiConfigured: false, model: null, message: 'Falta la clave de Gemini en backend/.env.', publicServer: isPublicServer });
    }

    try {
      const model = await resolveModel();
      return res.json({ ok: true, geminiConfigured: true, model: model.replace('models/', ''), message: 'Listo.', publicServer: isPublicServer });
    } catch (error) {
      return res.json({ ok: true, geminiConfigured: false, model: null, message: error.message });
    }
  });

  // Audio WAV en el cuerpo. No se guarda en disco ni se registra su contenido.
  app.post('/api/transcribe', limit, express.raw({ type: ['audio/wav', 'audio/x-wav'], limit: config.maxAudioBytes }), async (req, res, next) => {
    try {
      const result = await transcribe(req.body);
      res.json(result);
    } catch (error) {
      next(error);
    }
  });

  // Análisis del discurso a partir de la transcripción (texto, no audio).
  app.post('/api/analyze', limit, express.json({ limit: '256kb' }), async (req, res, next) => {
    try {
      res.json(await analyze(req.body));
    } catch (error) {
      next(error);
    }
  });

  // Guion mejorado opcional, basado en las ideas del estudiante y las correcciones.
  app.post('/api/script', limit, express.json({ limit: '256kb' }), async (req, res, next) => {
    try {
      res.json(await generateScript(req.body));
    } catch (error) {
      next(error);
    }
  });

  // Preguntas del público basadas en la exposición y evaluación de cada respuesta.
  app.post('/api/questions', limit, express.json({ limit: '256kb' }), async (req, res, next) => {
    try {
      res.json(await generateQuestions(req.body));
    } catch (error) {
      next(error);
    }
  });

  app.post('/api/answer', limit, express.json({ limit: '256kb' }), async (req, res, next) => {
    try {
      res.json(await evaluateAnswer(req.body));
    } catch (error) {
      next(error);
    }
  });

  app.use((_req, _res, next) => next(new HearMeError(404, 'not_found', 'Ruta no encontrada.')));

  // Errores: mensaje comprensible para el estudiante, sin detalles internos ni datos personales.
  // eslint-disable-next-line no-unused-vars
  app.use((error, _req, res, _next) => {
    if (error.type === 'entity.too.large') {
      error = new HearMeError(413, 'audio_too_large', 'La grabación es demasiado grande para analizarla.');
    }

    const known = error instanceof HearMeError;
    if (!known) {
      console.error('[HearMe] Error inesperado:', error.message);
    } else {
      console.warn(`[HearMe] ${error.code}: ${error.message}`);
    }

    res.status(known ? error.status : 500).json({
      error: known ? error.code : 'internal_error',
      message: known ? error.message : 'Ocurrió un error inesperado en el servidor de HearMe.',
    });
  });

  return app;
}
