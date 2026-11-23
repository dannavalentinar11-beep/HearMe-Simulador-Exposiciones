import { config } from '../config.js';
import { HearMeError } from '../errors.js';
import { inspectWav } from '../audio/wav.js';
import { deleteFile, generateJson, uploadFile } from '../gemini/client.js';

const SYSTEM = [
  'Eres un transcriptor profesional de español.',
  'Transcribe LITERALMENTE lo que dice la persona, palabra por palabra, en el idioma en que habla.',
  'Conserva las muletillas y vacilaciones tal como se oyen (por ejemplo: "eh", "ehh", "em", "mm", "este", "pues", "o sea", "digamos", "entonces", "bueno").',
  'No corrijas la gramática, no resumas, no completes frases y no agregues palabras que no se dijeron.',
  'Usa puntuación normal según las pausas y la entonación.',
  'Si un fragmento no se entiende, escribe [inaudible] en su lugar.',
  'Si no hay voz humana inteligible, devuelve speechDetected=false y transcript vacío.',
].join(' ');

const SCHEMA = {
  type: 'OBJECT',
  properties: {
    speechDetected: { type: 'BOOLEAN' },
    language: { type: 'STRING', description: 'Código ISO del idioma hablado, por ejemplo "es".' },
    transcript: { type: 'STRING' },
    segments: {
      type: 'ARRAY',
      description: 'Frases con su tiempo aproximado de inicio y fin en segundos.',
      items: {
        type: 'OBJECT',
        properties: {
          startSeconds: { type: 'NUMBER' },
          endSeconds: { type: 'NUMBER' },
          text: { type: 'STRING' },
        },
        required: ['startSeconds', 'endSeconds', 'text'],
      },
    },
  },
  required: ['speechDetected', 'language', 'transcript', 'segments'],
};

/** Valida la respuesta del modelo: si no cumple el formato, se rechaza (no se muestran datos a medias). */
export function validateTranscription(raw, audioSeconds) {
  if (typeof raw !== 'object' || raw === null || typeof raw.speechDetected !== 'boolean' || typeof raw.transcript !== 'string') {
    throw new HearMeError(502, 'gemini_bad_json', 'La transcripción recibida no tiene el formato esperado.');
  }

  const transcript = raw.transcript.trim();
  const segments = Array.isArray(raw.segments) ? raw.segments : [];
  const cleanSegments = segments
    .filter((s) => s && typeof s.text === 'string' && Number.isFinite(s.startSeconds) && Number.isFinite(s.endSeconds))
    .map((s) => ({
      startSeconds: Math.max(0, Math.min(audioSeconds, s.startSeconds)),
      endSeconds: Math.max(0, Math.min(audioSeconds, s.endSeconds)),
      text: s.text.trim(),
    }))
    .filter((s) => s.text.length > 0 && s.endSeconds >= s.startSeconds);

  const speechDetected = raw.speechDetected && transcript.length > 0;
  return {
    speechDetected,
    language: typeof raw.language === 'string' ? raw.language.slice(0, 8) : '',
    transcript: speechDetected ? transcript : '',
    segments: speechDetected ? cleanSegments : [],
  };
}

/**
 * Transcribe el WAV con Gemini. Audios pequeños van en la misma petición; los grandes se suben con la
 * API de archivos y se borran de Gemini en cuanto termina la transcripción.
 */
export async function transcribe(wavBuffer) {
  const info = inspectWav(wavBuffer);
  const instruction = { text: `Transcribe este audio de una exposición académica de ${Math.round(info.seconds)} segundos.` };

  let uploaded = null;
  try {
    let audioPart;
    if (wavBuffer.length > config.inlineAudioLimitBytes) {
      uploaded = await uploadFile(wavBuffer, 'audio/wav', 'hearme-practica');
      audioPart = { fileData: { mimeType: 'audio/wav', fileUri: uploaded.uri } };
    } else {
      audioPart = { inlineData: { mimeType: 'audio/wav', data: wavBuffer.toString('base64') } };
    }

    const { model, result } = await generateJson({
      parts: [instruction, audioPart],
      schema: SCHEMA,
      systemInstruction: SYSTEM,
      temperature: 0,
    });

    return { model, audioSeconds: info.seconds, ...validateTranscription(result, info.seconds) };
  } finally {
    if (uploaded) {
      await deleteFile(uploaded.name);
    }
  }
}
