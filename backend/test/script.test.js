import { after, before, test } from 'node:test';
import assert from 'node:assert/strict';
import { startApp, startStubGemini } from './helpers.js';

const stub = await startStubGemini();
process.env.GEMINI_API_KEY = 'test-key';
process.env.GEMINI_API_BASE = stub.url;
process.env.GEMINI_MODEL = 'gemini-2.5-flash';
const { createApp } = await import('../src/app.js');

let app;
before(async () => { app = await startApp(createApp); });
after(async () => { await app.close(); await stub.close(); });

const TRANSCRIPT = Array(12).fill('El marketing digital ayuda a las empresas a vender más.').join(' ');
const post = (payload) => fetch(`${app.url}/api/script`, {
  method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(payload),
});

test('genera un guion con el tema, la transcripción y las correcciones en el prompt', async () => {
  let sent;
  stub.state.nextGenerate = (json) => {
    sent = json;
    return { text: JSON.stringify({
      title: 'Marketing digital',
      introduction: 'Buenas tardes. Hoy hablaré del marketing digital.',
      sections: [{ heading: 'Alcance', text: 'Permite llegar a más clientes. [agrega aquí un dato de tu fuente]' }, { heading: '', text: '' }],
      conclusion: 'En conclusión, adaptarse es clave.',
      deliveryTips: ['Haz una pausa antes de la conclusión.'],
    }) };
  };
  const res = await post({ topic: 'Marketing digital', modality: 'Exposición en clase', targetMinutes: 1, transcript: TRANSCRIPT,
    corrections: ['Evita «o sea» al iniciar el segundo argumento.'] });
  const body = await res.json();
  assert.equal(res.status, 200, JSON.stringify(body));
  assert.equal(body.sections.length, 1, 'secciones vacías descartadas');
  assert.match(sent.contents[0].parts[0].text, /Evita «o sea»/);
  assert.match(sent.systemInstruction.parts[0].text, /No inventes datos/);
});

test('sin suficiente discurso no llama a Gemini', async () => {
  const before = stub.state.requests.length;
  const res = await post({ topic: 'Tema', transcript: 'Hola a todos.' });
  assert.equal(res.status, 422);
  assert.equal(stub.state.requests.length, before);
});

test('un guion incompleto se rechaza', async () => {
  stub.state.nextGenerate = { text: JSON.stringify({ title: 'x', introduction: '', sections: [], conclusion: '', deliveryTips: [] }) };
  const res = await post({ topic: 'Tema', transcript: TRANSCRIPT });
  assert.equal(res.status, 502);
});
