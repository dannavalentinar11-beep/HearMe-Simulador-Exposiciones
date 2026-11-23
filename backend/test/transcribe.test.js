import { after, before, test } from 'node:test';
import assert from 'node:assert/strict';
import { makeWav, startApp, startStubGemini } from './helpers.js';

// La configuración se lee al importar: primero el Gemini simulado y las variables, luego la app.
const stub = await startStubGemini();
process.env.GEMINI_API_KEY = 'test-key';
process.env.GEMINI_API_BASE = stub.url;
process.env.GEMINI_MODEL = '';
const { createApp } = await import('../src/app.js');

let app;
before(async () => { app = await startApp(createApp); });
after(async () => { await app.close(); await stub.close(); });

const post = (path, body, type = 'audio/wav') =>
  fetch(`${app.url}${path}`, { method: 'POST', headers: { 'Content-Type': type }, body });

const transcriptReply = (transcript, speechDetected = true) => ({
  text: JSON.stringify({
    speechDetected,
    language: 'es',
    transcript,
    segments: transcript ? [{ startSeconds: 0.2, endSeconds: 4.8, text: transcript }] : [],
  }),
});

test('health elige el modelo flash estable más reciente', async () => {
  const body = await (await fetch(`${app.url}/api/health`)).json();
  assert.equal(body.ok, true);
  assert.equal(body.geminiConfigured, true);
  assert.equal(body.model, 'gemini-2.5-flash', 'estable antes que preview; sin lite ni pro');
});

test('transcribe un audio corto enviándolo en la misma petición', async () => {
  let sent;
  stub.state.nextGenerate = (json) => { sent = json; return transcriptReply('Buenas tardes, eh, hoy hablaré de energía solar.'); };

  const res = await post('/api/transcribe', makeWav(5));
  const body = await res.json();
  assert.equal(res.status, 200, JSON.stringify(body));
  assert.equal(body.speechDetected, true);
  assert.equal(body.transcript, 'Buenas tardes, eh, hoy hablaré de energía solar.');
  assert.equal(body.model, 'models/gemini-2.5-flash');
  assert.ok(Math.abs(body.audioSeconds - 5) < 0.01);

  const parts = sent.contents[0].parts;
  assert.ok(parts.some((p) => p.inlineData?.mimeType === 'audio/wav'), 'audio en línea');
  assert.match(sent.systemInstruction.parts[0].text, /muletillas/, 'pide conservar las muletillas');
  assert.equal(sent.generationConfig.responseMimeType, 'application/json');
});

test('un audio grande se sube con la API de archivos y se borra después', async () => {
  stub.state.nextGenerate = (json) => {
    assert.ok(json.contents[0].parts.some((p) => p.fileData?.fileUri === 'https://stub/files/abc123'));
    return transcriptReply('Texto largo.');
  };
  const uploadsBefore = stub.state.uploads;

  const res = await post('/api/transcribe', makeWav(8 * 60)); // ~15 MB
  assert.equal(res.status, 200);
  assert.equal(stub.state.uploads, uploadsBefore + 1);
  assert.deepEqual(stub.state.deleted.at(-1), 'files/abc123');
});

test('sin voz devuelve transcripción vacía, sin inventar texto', async () => {
  stub.state.nextGenerate = transcriptReply('', false);
  const body = await (await post('/api/transcribe', makeWav(3))).json();
  assert.equal(body.speechDetected, false);
  assert.equal(body.transcript, '');
  assert.deepEqual(body.segments, []);
});

test('si el modelo principal está saturado, reintenta y usa un modelo de respaldo', async () => {
  let calls = 0;
  stub.state.nextGenerate = () => (++calls <= 2 ? { status: 503, body: { error: { message: 'high demand' } } } : transcriptReply('Hola a todos.'));
  const res = await post('/api/transcribe', makeWav(3));
  const body = await res.json();
  assert.equal(res.status, 200, JSON.stringify(body));
  assert.equal(calls, 3, 'dos intentos con el principal y uno con el respaldo');
  assert.equal(body.model, 'models/gemini-2.0-flash');
});

test('rechaza audio que no es WAV PCM mono', async () => {
  const res = await post('/api/transcribe', Buffer.from('esto no es audio'));
  assert.equal(res.status, 400);
  assert.equal((await res.json()).error, 'bad_audio');
});

test('el límite de uso de Gemini se informa con un mensaje claro', async () => {
  stub.state.nextGenerate = { status: 429, body: { error: { message: 'quota' } } };
  const res = await post('/api/transcribe', makeWav(3));
  assert.equal(res.status, 429);
  const body = await res.json();
  assert.equal(body.error, 'gemini_quota');
  assert.match(body.message, /límite/);
});

test('una respuesta mal formada se rechaza en vez de mostrarse a medias', async () => {
  stub.state.nextGenerate = { text: 'no es json' };
  const res = await post('/api/transcribe', makeWav(3));
  assert.equal(res.status, 502);
  assert.equal((await res.json()).error, 'gemini_bad_json');
});

test('la clave viaja en la cabecera, nunca en la URL', () => {
  for (const r of stub.state.requests.filter((r) => !r.url.startsWith('/upload-session'))) {
    assert.equal(r.headers['x-goog-api-key'], 'test-key');
    assert.ok(!r.url.includes('key='), r.url);
  }
});
