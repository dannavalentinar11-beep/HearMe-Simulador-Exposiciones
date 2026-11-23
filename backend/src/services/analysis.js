import { HearMeError } from '../errors.js';
import { generateJson } from '../gemini/client.js';
import { countWords, makeQuoteChecker } from './quotes.js';

export const MIN_WORDS_FOR_ANALYSIS = 40;

const MODALITIES = {
  ClassPresentation: 'exposición de clase',
  ProjectDefense: 'sustentación de proyecto ante un jurado',
  Pitch: 'pitch breve',
  FreePresentation: 'presentación académica libre',
};

const SYSTEM = [
  'Eres un docente universitario experto en comunicación oral que da retroalimentación formativa en español, con tono cercano y respetuoso.',
  'Evalúas SOLO a partir de la transcripción que recibes. No inventes contenidos, datos ni frases que la persona no dijo.',
  'Cada cita (quote, originalQuote) debe copiarse LITERALMENTE de la transcripción, sin corregirla; si no hay una cita adecuada, deja el campo vacío.',
  'Puntúa de 0 a 100 tres criterios: claridad (se entiende el tema y las ideas), organización (introducción, desarrollo, conclusión y conectores) y desarrollo del contenido (relevancia respecto al tema, argumentos, ejemplos, profundidad y repeticiones innecesarias).',
  'No evalúes ritmo, muletillas ni tiempo: HearMe los mide aparte con datos verificables.',
  'No afirmes detectar emociones, nervios ni rasgos de la persona.',
  'Las correcciones deben explicar qué ocurrió, por qué conviene mejorarlo, cómo corregirlo y una forma mejor de decirlo basada en lo que la persona quiso expresar.',
  'Las recomendaciones para la próxima práctica deben ser ejercicios concretos y realizables.',
].join(' ');

const scoreItem = {
  type: 'OBJECT',
  properties: {
    score: { type: 'INTEGER', description: '0 a 100' },
    explanation: { type: 'STRING' },
  },
  required: ['score', 'explanation'],
};

const part = {
  type: 'OBJECT',
  properties: {
    present: { type: 'BOOLEAN' },
    quote: { type: 'STRING', description: 'Fragmento literal de la transcripción o vacío.' },
    comment: { type: 'STRING' },
  },
  required: ['present', 'quote', 'comment'],
};

const SCHEMA = {
  type: 'OBJECT',
  properties: {
    summary: { type: 'STRING', description: 'Síntesis general de 2 a 3 frases.' },
    clarity: scoreItem,
    organization: scoreItem,
    contentDevelopment: scoreItem,
    structure: {
      type: 'OBJECT',
      properties: { introduction: part, development: part, conclusion: part, coherence: { type: 'STRING' } },
      required: ['introduction', 'development', 'conclusion', 'coherence'],
    },
    strengths: {
      type: 'ARRAY',
      description: 'Entre 3 y 5 aspectos positivos reales.',
      items: { type: 'OBJECT', properties: { text: { type: 'STRING' }, quote: { type: 'STRING' } }, required: ['text', 'quote'] },
    },
    improvements: { type: 'ARRAY', description: 'Entre 1 y 5 problemas principales.', items: { type: 'STRING' } },
    corrections: {
      type: 'ARRAY',
      description: 'Entre 1 y 4 correcciones personalizadas.',
      items: {
        type: 'OBJECT',
        properties: {
          issue: { type: 'STRING' },
          why: { type: 'STRING' },
          how: { type: 'STRING' },
          originalQuote: { type: 'STRING' },
          improvedVersion: { type: 'STRING' },
        },
        required: ['issue', 'why', 'how', 'originalQuote', 'improvedVersion'],
      },
    },
    nextPractice: { type: 'ARRAY', description: 'Entre 3 y 5 ejercicios concretos.', items: { type: 'STRING' } },
  },
  required: ['summary', 'clarity', 'organization', 'contentDevelopment', 'structure', 'strengths', 'improvements', 'corrections', 'nextPractice'],
};

const text = (value, max = 800) => (typeof value === 'string' ? value.trim().slice(0, max) : '');
const clampScore = (value) => (Number.isFinite(value) ? Math.max(0, Math.min(100, Math.round(value))) : null);

export function validateRequest(body) {
  if (!body || typeof body !== 'object') {
    throw new HearMeError(400, 'bad_request', 'Faltan los datos de la exposición.');
  }
  const transcript = text(body.transcript, 60_000);
  const topic = text(body.topic, 200);
  if (!topic) throw new HearMeError(400, 'bad_request', 'Falta el tema de la exposición.');
  const words = countWords(transcript);
  if (words < MIN_WORDS_FOR_ANALYSIS) {
    throw new HearMeError(422, 'insufficient_speech',
      `La transcripción tiene ${words} palabras. Se necesitan al menos ${MIN_WORDS_FOR_ANALYSIS} para un análisis útil: practica un poco más de tiempo.`);
  }
  return {
    topic,
    transcript,
    modality: MODALITIES[body.modality] ?? MODALITIES.FreePresentation,
    difficulty: text(body.difficulty, 40),
    targetSeconds: Number(body.targetSeconds) || 0,
    durationSeconds: Number(body.durationSeconds) || 0,
  };
}

/** Limpia la respuesta del modelo: puntuaciones en rango, listas acotadas y solo citas comprobadas. */
export function sanitizeAnalysis(raw, transcript) {
  if (!raw || typeof raw !== 'object') {
    throw new HearMeError(502, 'gemini_bad_json', 'El análisis recibido no tiene el formato esperado.');
  }

  const verify = makeQuoteChecker(transcript);
  const score = (item) => {
    const value = clampScore(item?.score);
    return value === null || !text(item?.explanation) ? null : { score: value, explanation: text(item.explanation) };
  };
  const section = (p) => ({ present: Boolean(p?.present), quote: verify(p?.quote), comment: text(p?.comment, 400) });

  const result = {
    summary: text(raw.summary, 600),
    clarity: score(raw.clarity),
    organization: score(raw.organization),
    contentDevelopment: score(raw.contentDevelopment),
    structure: {
      introduction: section(raw.structure?.introduction),
      development: section(raw.structure?.development),
      conclusion: section(raw.structure?.conclusion),
      coherence: text(raw.structure?.coherence, 600),
    },
    strengths: (Array.isArray(raw.strengths) ? raw.strengths : [])
      .map((s) => ({ text: text(s?.text, 400), quote: verify(s?.quote) }))
      .filter((s) => s.text)
      .slice(0, 5),
    improvements: (Array.isArray(raw.improvements) ? raw.improvements : []).map((s) => text(s, 400)).filter(Boolean).slice(0, 5),
    corrections: (Array.isArray(raw.corrections) ? raw.corrections : [])
      .map((c) => ({
        issue: text(c?.issue, 300),
        why: text(c?.why, 500),
        how: text(c?.how, 500),
        originalQuote: verify(c?.originalQuote),
        improvedVersion: text(c?.improvedVersion, 500),
      }))
      .filter((c) => c.issue && c.how)
      .slice(0, 4),
    nextPractice: (Array.isArray(raw.nextPractice) ? raw.nextPractice : []).map((s) => text(s, 300)).filter(Boolean).slice(0, 5),
  };

  // Si la cita de una corrección no se pudo comprobar se elimina; la propuesta se conserva como ejemplo general
  // (Unity la muestra como «Ejemplo de cómo decirlo», sin atribuir una frase al estudiante).
  if (!result.summary || (!result.clarity && !result.organization && !result.contentDevelopment)) {
    throw new HearMeError(502, 'gemini_bad_json', 'El análisis recibido está incompleto. Inténtalo de nuevo.');
  }

  return result;
}

export async function analyze(body) {
  const input = validateRequest(body);
  const prompt = [
    `Tema declarado: «${input.topic}».`,
    `Modalidad: ${input.modality}. Dificultad del público elegida: ${input.difficulty || 'no indicada'}.`,
    `Duración objetivo: ${Math.round(input.targetSeconds)} s. Duración real: ${Math.round(input.durationSeconds)} s.`,
    'Transcripción literal de la exposición (puede contener muletillas y [inaudible]):',
    '"""',
    input.transcript,
    '"""',
  ].join('\n');

  const { model, result } = await generateJson({ parts: [{ text: prompt }], schema: SCHEMA, systemInstruction: SYSTEM, temperature: 0.3 });
  return { model, ...sanitizeAnalysis(result, input.transcript) };
}
