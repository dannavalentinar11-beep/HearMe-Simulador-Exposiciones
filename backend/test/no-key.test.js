import { after, before, test } from 'node:test';
import assert from 'node:assert/strict';
import { makeWav, startApp } from './helpers.js';

// Sin clave: el servidor funciona, informa que la IA no está configurada y nunca simula respuestas.
process.env.GEMINI_API_KEY = '';
process.env.GEMINI_API_BASE = 'http://127.0.0.1:9'; // Nunca debe contactarse.
const { createApp } = await import('../src/app.js');

let app;
before(async () => { app = await startApp(createApp); });
after(async () => { await app.close(); });

test('health indica que falta la clave', async () => {
  const body = await (await fetch(`${app.url}/api/health`)).json();
  assert.deepEqual({ ok: body.ok, geminiConfigured: body.geminiConfigured, model: body.model }, { ok: true, geminiConfigured: false, model: null });
  assert.match(body.message, /clave/);
});

test('transcribir sin clave responde 503 con explicación, sin datos falsos', async () => {
  const res = await fetch(`${app.url}/api/transcribe`, { method: 'POST', headers: { 'Content-Type': 'audio/wav' }, body: makeWav(3) });
  assert.equal(res.status, 503);
  const body = await res.json();
  assert.equal(body.error, 'gemini_not_configured');
  assert.equal(body.transcript, undefined);
});

test('rutas desconocidas responden 404', async () => {
  assert.equal((await fetch(`${app.url}/api/nada`)).status, 404);
});
