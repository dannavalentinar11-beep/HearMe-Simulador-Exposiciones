import express from 'express';
import { config, isGeminiConfigured } from './config.js';
import { HearMeError } from './errors.js';
import { resolveModel } from './gemini/client.js';
import { transcribe } from './services/transcription.js';
import { analyze } from './services/analysis.js';
import { generateScript } from './services/script.js';
import { evaluateAnswer, generateQuestions } from './services/questions.js';

/** Crea la aplicación Express (separada del arranque para poder probarla). */
export function createApp() {
  const app = express();
  app.disable('x-powered-by');

  // Estado del servidor: Unity lo consulta para saber si puede ofrecer el análisis con IA.
  app.get('/api/health', async (_req, res) => {
    if (!isGeminiConfigured()) {
      return res.json({ ok: true, geminiConfigured: false, model: null, message: 'Falta la clave de Gemini en backend/.env.' });
    }

    try {
      const model = await resolveModel();
      return res.json({ ok: true, geminiConfigured: true, model: model.replace('models/', ''), message: 'Listo.' });
    } catch (error) {
      return res.json({ ok: true, geminiConfigured: false, model: null, message: error.message });
    }
  });

  // Audio WAV en el cuerpo. No se guarda en disco ni se registra su contenido.
  app.post('/api/transcribe', express.raw({ type: ['audio/wav', 'audio/x-wav'], limit: config.maxAudioBytes }), async (req, res, next) => {
    try {
      const result = await transcribe(req.body);
      res.json(result);
    } catch (error) {
      next(error);
    }
  });

  // Análisis del discurso a partir de la transcripción (texto, no audio).
  app.post('/api/analyze', express.json({ limit: '256kb' }), async (req, res, next) => {
    try {
      res.json(await analyze(req.body));
    } catch (error) {
      next(error);
    }
  });

  // Guion mejorado opcional, basado en las ideas del estudiante y las correcciones.
  app.post('/api/script', express.json({ limit: '256kb' }), async (req, res, next) => {
    try {
      res.json(await generateScript(req.body));
    } catch (error) {
      next(error);
    }
  });

  // Preguntas del público basadas en la exposición y evaluación de cada respuesta.
  app.post('/api/questions', express.json({ limit: '256kb' }), async (req, res, next) => {
    try {
      res.json(await generateQuestions(req.body));
    } catch (error) {
      next(error);
    }
  });

  app.post('/api/answer', express.json({ limit: '256kb' }), async (req, res, next) => {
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
