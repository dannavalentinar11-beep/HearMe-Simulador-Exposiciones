import { HearMeError } from '../errors.js';
import { generateJson } from '../gemini/client.js';
import { countWords } from './quotes.js';
import { MIN_WORDS_FOR_ANALYSIS } from './analysis.js';

const SYSTEM = [
  'Eres un asesor de comunicación oral universitaria. Escribes en español un guion mejorado para que el estudiante vuelva a practicar su exposición.',
  'El guion debe basarse en las ideas, ejemplos y el orden que el estudiante ya expresó en su transcripción, aplicando las correcciones recibidas.',
  'No inventes datos, cifras, nombres, fuentes ni ejemplos concretos que el estudiante no mencionó. Si un punto necesita un dato o ejemplo que falta, escribe un marcador entre corchetes, por ejemplo [agrega aquí un dato de tu fuente].',
  'Usa frases naturales para decir en voz alta, sin muletillas, con conectores claros entre ideas.',
  'Ajusta la extensión a la duración objetivo calculando unas 130 palabras por minuto.',
].join(' ');

const SCHEMA = {
  type: 'OBJECT',
  properties: {
    title: { type: 'STRING' },
    introduction: { type: 'STRING' },
    sections: {
      type: 'ARRAY',
      items: {
        type: 'OBJECT',
        properties: { heading: { type: 'STRING' }, text: { type: 'STRING' } },
        required: ['heading', 'text'],
      },
    },
    conclusion: { type: 'STRING' },
    deliveryTips: { type: 'ARRAY', items: { type: 'STRING' } },
  },
  required: ['title', 'introduction', 'sections', 'conclusion', 'deliveryTips'],
};

const text = (v, max) => (typeof v === 'string' ? v.trim().slice(0, max) : '');
const list = (v, max, n) => (Array.isArray(v) ? v.map((s) => text(s, max)).filter(Boolean).slice(0, n) : []);

export function validateScriptRequest(body) {
  if (!body || typeof body !== 'object') throw new HearMeError(400, 'bad_request', 'Faltan los datos de la exposición.');
  const topic = text(body.topic, 200);
  const transcript = text(body.transcript, 60_000);
  if (!topic) throw new HearMeError(400, 'bad_request', 'Falta el tema de la exposición.');
  if (countWords(transcript) < MIN_WORDS_FOR_ANALYSIS) {
    throw new HearMeError(422, 'insufficient_speech', `Se necesitan al menos ${MIN_WORDS_FOR_ANALYSIS} palabras de tu exposición para preparar un guion basado en ella.`);
  }
  return {
    topic,
    transcript,
    modality: text(body.modality, 60),
    targetMinutes: Math.max(1, Math.min(30, Number(body.targetMinutes) || 3)),
    corrections: list(body.corrections, 600, 8),
    improvements: list(body.improvements, 400, 8),
  };
}

export function sanitizeScript(raw) {
  const sections = (Array.isArray(raw?.sections) ? raw.sections : [])
    .map((s) => ({ heading: text(s?.heading, 120), text: text(s?.text, 3000) }))
    .filter((s) => s.text)
    .slice(0, 8);
  const result = {
    title: text(raw?.title, 160),
    introduction: text(raw?.introduction, 3000),
    sections,
    conclusion: text(raw?.conclusion, 3000),
    deliveryTips: list(raw?.deliveryTips, 300, 6),
  };
  if (!result.introduction || !result.conclusion || sections.length === 0) {
    throw new HearMeError(502, 'gemini_bad_json', 'El guion recibido está incompleto. Inténtalo de nuevo.');
  }
  return result;
}

export async function generateScript(body) {
  const input = validateScriptRequest(body);
  const prompt = [
    `Tema: «${input.topic}». Modalidad: ${input.modality || 'exposición'}. Duración objetivo: ${input.targetMinutes} minuto(s).`,
    input.corrections.length ? `Correcciones que debe aplicar:\n- ${input.corrections.join('\n- ')}` : '',
    input.improvements.length ? `Aspectos por mejorar:\n- ${input.improvements.join('\n- ')}` : '',
    'Transcripción literal de su exposición:',
    '"""',
    input.transcript,
    '"""',
  ].filter(Boolean).join('\n');

  const { model, result } = await generateJson({ parts: [{ text: prompt }], schema: SCHEMA, systemInstruction: SYSTEM, temperature: 0.5 });
  return { model, ...sanitizeScript(result) };
}
