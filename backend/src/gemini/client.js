import { config, isGeminiConfigured } from '../config.js';
import { HearMeError, fromGeminiStatus, notConfigured } from '../errors.js';

// Por intento: si un modelo está lento se pasa al respaldo. Configurable con GEMINI_TIMEOUT_MS (servidor en internet).
const REQUEST_TIMEOUT_MS = Number(process.env.GEMINI_TIMEOUT_MS) || 90_000;
let cachedChain = null;

function headers(extra = {}) {
  return { 'x-goog-api-key': config.geminiApiKey, ...extra };
}

async function call(url, options) {
  let response;
  try {
    response = await fetch(url, { ...options, signal: AbortSignal.timeout(REQUEST_TIMEOUT_MS) });
  } catch (error) {
    const timeout = error.name === 'TimeoutError';
    throw new HearMeError(504, timeout ? 'gemini_timeout' : 'gemini_network',
      timeout ? 'Gemini tardó demasiado en responder. Inténtalo de nuevo.'
        : 'No hay conexión con Gemini. Revisa tu conexión a internet.');
  }

  if (!response.ok) {
    const detail = await response.text().catch(() => '');
    throw fromGeminiStatus(response.status, detail);
  }

  return response;
}

/** Lista los modelos disponibles para la clave. */
export async function listModels() {
  if (!isGeminiConfigured()) throw notConfigured();
  const response = await call(`${config.geminiBaseUrl}/v1beta/models?pageSize=1000`, { headers: headers() });
  const body = await response.json();
  return body.models ?? [];
}

/**
 * Modelo a usar: el de GEMINI_MODEL o, si no se configuró, el «flash» estable más reciente que admita
 * generateContent (sin variantes lite, de imagen, voz o tiempo real).
 */
export async function resolveModel() {
  return (await resolveModelChain())[0];
}

/**
 * Modelo principal y respaldos (hasta 3): si el principal está saturado (503) se prueba el siguiente.
 * Con GEMINI_MODEL configurado se usa solo ese.
 */
export async function resolveModelChain() {
  if (cachedChain) return cachedChain;
  if (config.geminiModel) {
    cachedChain = [config.geminiModel.startsWith('models/') ? config.geminiModel : `models/${config.geminiModel}`];
    return cachedChain;
  }

  const candidates = (await listModels())
    .filter((m) => (m.supportedGenerationMethods ?? []).includes('generateContent'))
    .map((m) => ({ name: m.name, match: /^models\/gemini-(\d+(?:\.\d+)?)-flash(-preview[\w-]*|-\d{3})?$/.exec(m.name) }))
    .filter((m) => m.match)
    .map((m) => ({ name: m.name, version: Number(m.match[1]), preview: Boolean(m.match[2]?.includes('preview')) }))
    .sort((a, b) => (a.preview - b.preview) || (b.version - a.version));

  if (candidates.length === 0) {
    throw new HearMeError(502, 'gemini_model', 'Tu clave no tiene acceso a un modelo Gemini «flash». Configura GEMINI_MODEL en backend/.env.');
  }

  cachedChain = candidates.slice(0, 3).map((c) => c.name);
  return cachedChain;
}

const RETRYABLE = new Set(['gemini_unavailable', 'gemini_timeout', 'gemini_quota']);

/** El modelo que acaba de responder pasa al frente: las siguientes peticiones lo prueban primero. */
function preferModel(model) {
  if (cachedChain && cachedChain[0] !== model && cachedChain.includes(model)) {
    cachedChain = [model, ...cachedChain.filter((m) => m !== model)];
  }
}
const wait = (ms) => new Promise((resolve) => setTimeout(resolve, ms));

/**
 * Pide a Gemini una respuesta JSON que cumpla el esquema. Devuelve el objeto ya interpretado.
 * temperature baja: el análisis debe ser consistente y apegado al texto.
 */
export async function generateJson(request) {
  if (!isGeminiConfigured()) throw notConfigured();
  const chain = await resolveModelChain();
  let lastError;
  for (const model of [...chain]) {
    for (let attempt = 0; attempt < 2; attempt++) {
      try {
        const result = await generateWithModel(model, request);
        preferModel(model);
        return result;
      } catch (error) {
        lastError = error;
        if (!RETRYABLE.has(error.code)) throw error;
        // Un modelo que tardó demasiado probablemente siga lento: se pasa directo al respaldo.
        const retrySame = attempt === 0 && error.code !== 'gemini_timeout';
        console.warn(`[HearMe] ${model.replace('models/', '')} no respondió (${error.code}); ${retrySame ? 'reintentando' : 'probando otro modelo'}.`);
        if (!retrySame) break;
        await wait(1500);
      }
    }
  }

  throw lastError;
}

async function generateWithModel(model, { parts, schema, systemInstruction, temperature = 0.2 }) {
  const body = {
    contents: [{ role: 'user', parts }],
    generationConfig: {
      temperature,
      responseMimeType: 'application/json',
      responseSchema: schema,
    },
  };
  if (systemInstruction) {
    body.systemInstruction = { parts: [{ text: systemInstruction }] };
  }

  const response = await call(`${config.geminiBaseUrl}/v1beta/${model}:generateContent`, {
    method: 'POST',
    headers: headers({ 'Content-Type': 'application/json' }),
    body: JSON.stringify(body),
  });

  const data = await response.json();
  const candidate = data.candidates?.[0];
  if (!candidate) {
    const reason = data.promptFeedback?.blockReason;
    throw new HearMeError(502, 'gemini_blocked', reason
      ? 'Gemini no procesó el contenido por sus políticas de seguridad.'
      : 'Gemini no devolvió ninguna respuesta.');
  }

  if (candidate.finishReason && !['STOP', 'MAX_TOKENS'].includes(candidate.finishReason)) {
    throw new HearMeError(502, 'gemini_blocked', `Gemini detuvo la respuesta (${candidate.finishReason}).`);
  }

  const text = (candidate.content?.parts ?? []).map((p) => p.text ?? '').join('');
  try {
    return { model, result: JSON.parse(text) };
  } catch {
    throw new HearMeError(502, 'gemini_bad_json', 'La respuesta de Gemini no tuvo el formato esperado. Inténtalo de nuevo.');
  }
}

/** Sube un archivo grande con la API de archivos (subida reanudable) y espera a que esté listo. */
export async function uploadFile(bytes, mimeType, displayName) {
  if (!isGeminiConfigured()) throw notConfigured();
  const start = await call(`${config.geminiBaseUrl}/upload/v1beta/files`, {
    method: 'POST',
    headers: headers({
      'X-Goog-Upload-Protocol': 'resumable',
      'X-Goog-Upload-Command': 'start',
      'X-Goog-Upload-Header-Content-Length': String(bytes.length),
      'X-Goog-Upload-Header-Content-Type': mimeType,
      'Content-Type': 'application/json',
    }),
    body: JSON.stringify({ file: { display_name: displayName } }),
  });

  const uploadUrl = start.headers.get('x-goog-upload-url');
  if (!uploadUrl) {
    throw new HearMeError(502, 'gemini_upload', 'No se pudo iniciar la subida del audio a Gemini.');
  }

  const finished = await call(uploadUrl, {
    method: 'POST',
    headers: {
      'Content-Length': String(bytes.length),
      'X-Goog-Upload-Offset': '0',
      'X-Goog-Upload-Command': 'upload, finalize',
    },
    body: bytes,
  });

  let file = (await finished.json()).file;
  for (let i = 0; file?.state === 'PROCESSING' && i < 30; i++) {
    await new Promise((resolve) => setTimeout(resolve, 1000));
    const status = await call(`${config.geminiBaseUrl}/v1beta/${file.name}`, { headers: headers() });
    file = await status.json();
  }

  if (!file || file.state === 'FAILED' || !file.uri) {
    throw new HearMeError(502, 'gemini_upload', 'Gemini no pudo procesar el archivo de audio.');
  }

  return file;
}

/** Borra el archivo subido: el audio no se conserva en Gemini más tiempo del necesario. */
export async function deleteFile(name) {
  if (!name) return;
  try {
    await call(`${config.geminiBaseUrl}/v1beta/${name}`, { method: 'DELETE', headers: headers() });
  } catch {
    // Si falla, Gemini borra los archivos automáticamente a las 48 h. No se interrumpe al estudiante.
  }
}

/** Solo para pruebas. */
export function resetModelCache() {
  cachedChain = null;
}
