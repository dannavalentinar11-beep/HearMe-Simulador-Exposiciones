import { HearMeError } from '../errors.js';
import { generateJson } from '../gemini/client.js';
import { countWords } from './quotes.js';
import { MIN_WORDS_FOR_ANALYSIS } from './analysis.js';

const LEVELS = {
  Basic: 'básica: preguntas de comprensión sobre lo que se explicó',
  Intermediate: 'intermedia: mezcla de comprensión y aplicación o profundización de argumentos',
  Advanced: 'avanzada: preguntas exigentes que cuestionan supuestos, piden evidencia o exploran vacíos del discurso',
};

const QUESTIONS_SYSTEM = [
  'Eres un docente universitario que, después de una exposición, formula preguntas del público en español.',
  'Las preguntas deben basarse en el tema y en lo que la persona REALMENTE dijo en la transcripción: evaluar comprensión,',
  'profundizar en sus argumentos e identificar vacíos o ideas poco desarrolladas.',
  'No hagas preguntas genéricas ni sobre temas que no se relacionan con la exposición.',
  'Cada pregunta debe ser clara, de una o dos frases, y apta para responderse oralmente en 1 a 2 minutos.',
].join(' ');

const QUESTIONS_SCHEMA = {
  type: 'OBJECT',
  properties: {
    questions: {
      type: 'ARRAY',
      description: 'Entre 3 y 5 preguntas.',
      items: {
        type: 'OBJECT',
        properties: {
          question: { type: 'STRING' },
          focus: { type: 'STRING', description: 'Qué evalúa: comprensión, argumentación, evidencia, aplicación o vacío conceptual.' },
          level: { type: 'STRING', enum: ['básica', 'intermedia', 'avanzada'] },
          basedOn: { type: 'STRING', description: 'Idea de la exposición en la que se basa la pregunta.' },
        },
        required: ['question', 'focus', 'level', 'basedOn'],
      },
    },
  },
  required: ['questions'],
};

const ANSWER_SYSTEM = [
  'Eres un docente universitario que evalúa en español la respuesta oral o escrita de un estudiante a una pregunta sobre su exposición.',
  'Evalúa SOLO lo que la persona respondió. No inventes contenido que no dijo.',
  'Puntúa de 0 a 100: relevancia (responde a la pregunta), claridad, coherencia y argumentación.',
  'Señala aspectos correctos, aspectos incompletos y errores conceptuales (deja la lista vacía si no hay),',
  'recomendaciones concretas y una posible respuesta mejorada basada en sus propias ideas y en la exposición.',
  'En la respuesta mejorada no inventes datos, cifras ni fuentes: usa [corchetes] donde falte un dato.',
].join(' ');

const score = { type: 'INTEGER', description: '0 a 100' };
const ANSWER_SCHEMA = {
  type: 'OBJECT',
  properties: {
    relevance: score,
    clarity: score,
    coherence: score,
    argumentation: score,
    summary: { type: 'STRING' },
    correct: { type: 'ARRAY', items: { type: 'STRING' } },
    incomplete: { type: 'ARRAY', items: { type: 'STRING' } },
    conceptualErrors: { type: 'ARRAY', items: { type: 'STRING' } },
    recommendations: { type: 'ARRAY', items: { type: 'STRING' } },
    improvedAnswer: { type: 'STRING' },
  },
  required: ['relevance', 'clarity', 'coherence', 'argumentation', 'summary', 'correct', 'incomplete', 'conceptualErrors', 'recommendations', 'improvedAnswer'],
};

const text = (v, max) => (typeof v === 'string' ? v.trim().slice(0, max) : '');
const list = (v, max, n) => (Array.isArray(v) ? v.map((s) => text(s, max)).filter(Boolean).slice(0, n) : []);
const clamp = (v) => (Number.isFinite(v) ? Math.max(0, Math.min(100, Math.round(v))) : null);

function baseInput(body) {
  if (!body || typeof body !== 'object') throw new HearMeError(400, 'bad_request', 'Faltan los datos de la exposición.');
  const topic = text(body.topic, 200);
  const transcript = text(body.transcript, 60_000);
  if (!topic) throw new HearMeError(400, 'bad_request', 'Falta el tema de la exposición.');
  if (countWords(transcript) < MIN_WORDS_FOR_ANALYSIS) {
    throw new HearMeError(422, 'insufficient_speech',
      `Se necesitan al menos ${MIN_WORDS_FOR_ANALYSIS} palabras de tu exposición para generar preguntas basadas en ella.`);
  }
  return { topic, transcript };
}

export function sanitizeQuestions(raw) {
  const questions = (Array.isArray(raw?.questions) ? raw.questions : [])
    .map((q) => ({
      question: text(q?.question, 400),
      focus: text(q?.focus, 80),
      level: ['básica', 'intermedia', 'avanzada'].includes(q?.level) ? q.level : 'intermedia',
      basedOn: text(q?.basedOn, 200),
    }))
    .filter((q) => q.question.length > 10)
    .slice(0, 5);
  if (questions.length < 3) {
    throw new HearMeError(502, 'gemini_bad_json', 'No se recibieron suficientes preguntas. Inténtalo de nuevo.');
  }
  return { questions };
}

export async function generateQuestions(body) {
  const { topic, transcript } = baseInput(body);
  const level = LEVELS[body.difficulty] ?? LEVELS.Intermediate;
  const prompt = [
    `Tema: «${topic}». Dificultad del público: ${level}.`,
    'Genera entre 3 y 5 preguntas del público para esta exposición. Transcripción literal:',
    '"""', transcript, '"""',
  ].join('\n');
  const { model, result } = await generateJson({ parts: [{ text: prompt }], schema: QUESTIONS_SCHEMA, systemInstruction: QUESTIONS_SYSTEM, temperature: 0.6 });
  return { model, ...sanitizeQuestions(result) };
}

export function sanitizeAnswerFeedback(raw) {
  const result = {
    relevance: clamp(raw?.relevance),
    clarity: clamp(raw?.clarity),
    coherence: clamp(raw?.coherence),
    argumentation: clamp(raw?.argumentation),
    summary: text(raw?.summary, 600),
    correct: list(raw?.correct, 300, 5),
    incomplete: list(raw?.incomplete, 300, 5),
    conceptualErrors: list(raw?.conceptualErrors, 300, 5),
    recommendations: list(raw?.recommendations, 300, 5),
    improvedAnswer: text(raw?.improvedAnswer, 2000),
  };
  if (!result.summary || [result.relevance, result.clarity, result.coherence, result.argumentation].some((v) => v === null)) {
    throw new HearMeError(502, 'gemini_bad_json', 'La evaluación recibida está incompleta. Inténtalo de nuevo.');
  }
  return result;
}

export async function evaluateAnswer(body) {
  const { topic, transcript } = baseInput(body);
  const question = text(body.question, 400);
  const answer = text(body.answer, 6000);
  if (!question) throw new HearMeError(400, 'bad_request', 'Falta la pregunta.');
  if (countWords(answer) < 3) {
    throw new HearMeError(422, 'answer_too_short', 'Escribe una respuesta un poco más completa (al menos 3 palabras) para evaluarla.');
  }
  const prompt = [
    `Tema de la exposición: «${topic}».`,
    'Transcripción de la exposición (contexto):', '"""', transcript, '"""',
    `Pregunta del público: «${question}»`,
    'Respuesta del estudiante:', '"""', answer, '"""',
  ].join('\n');
  const { model, result } = await generateJson({ parts: [{ text: prompt }], schema: ANSWER_SCHEMA, systemInstruction: ANSWER_SYSTEM, temperature: 0.3 });
  return { model, ...sanitizeAnswerFeedback(result) };
}
