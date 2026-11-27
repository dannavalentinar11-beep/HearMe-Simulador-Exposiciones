import { after, before, test } from 'node:test';
import assert from 'node:assert/strict';
import { startApp } from './helpers.js';

// Servidor publicado en internet: CORS solo para la página web de HearMe y límite de uso de la IA.
// Sin clave, para comprobar que el límite se aplica antes de llegar a Gemini (que nunca se contacta).
process.env.GEMINI_API_KEY = '';
process.env.GEMINI_API_BASE = 'http://127.0.0.1:9';
const { createApp } = await import('../src/app.js');

const site = 'https://ejemplo.github.io';
let app;
before(async () => {
  app = await startApp(() => createApp({ allowedOrigins: [site], limitPerIpPerHour: 2, limitPerDay: 100 }));
});
after(async () => { await app.close(); });

test('CORS: permite la página de HearMe', async () => {
  const res = await fetch(`${app.url}/api/analyze`, { method: 'OPTIONS', headers: { Origin: site, 'Access-Control-Request-Method': 'POST' } });
  assert.equal(res.status, 204);
  assert.equal(res.headers.get('access-control-allow-origin'), site);
});

test('CORS: rechaza otros sitios', async () => {
  const res = await fetch(`${app.url}/api/analyze`, { method: 'OPTIONS', headers: { Origin: 'https://otro-sitio.com', 'Access-Control-Request-Method': 'POST' } });
  assert.equal(res.status, 403);
  assert.equal(res.headers.get('access-control-allow-origin'), null);
});

test('health indica que es un servidor público y no cuenta para el límite', async () => {
  for (let i = 0; i < 3; i++) {
    const body = await (await fetch(`${app.url}/api/health`, { headers: { Origin: site } })).json();
    assert.equal(body.publicServer, true);
  }
});

test('límite por hora: la tercera llamada a la IA responde 429 con explicación', async () => {
  const call = () => fetch(`${app.url}/api/analyze`, { method: 'POST', headers: { Origin: site, 'Content-Type': 'application/json' }, body: '{}' });
  assert.notEqual((await call()).status, 429);
  assert.notEqual((await call()).status, 429);
  const third = await call();
  assert.equal(third.status, 429);
  const body = await third.json();
  assert.equal(body.error, 'rate_limited');
  assert.match(body.message, /hora/);
});

test('límite diario', async () => {
  const { usageLimiter } = await import('../src/publicAccess.js');
  let now = Date.UTC(2026, 10, 27, 10);
  const limiter = usageLimiter({ perIpPerHour: 0, perDay: 2, now: () => now });
  const run = (ip) => new Promise((resolve) => limiter({ ip }, {}, (error) => resolve(error)));
  assert.equal(await run('a'), undefined);
  assert.equal(await run('b'), undefined);
  assert.equal((await run('c')).code, 'daily_limit');
  now += 24 * 60 * 60 * 1000; // Día siguiente: se reinicia.
  assert.equal(await run('c'), undefined);
});
