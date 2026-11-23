import { after, before, test } from 'node:test';
import assert from 'node:assert/strict';
import { startApp, startStubGemini } from './helpers.js';
import { makeQuoteChecker } from '../src/services/quotes.js';

const stub = await startStubGemini();
process.env.GEMINI_API_KEY = 'test-key';
process.env.GEMINI_API_BASE = stub.url;
process.env.GEMINI_MODEL = 'gemini-2.5-flash';
const { createApp } = await import('../src/app.js');

let app;
before(async () => { app = await startApp(createApp); });
after(async () => { await app.close(); await stub.close(); });

const TRANSCRIPT = 'Bueno, eh, buenas tardes. Hoy les voy a hablar del marketing digital y su impacto en las empresas. ' +
  'Primero, el marketing digital permite llegar a más clientes con menos costo. Por ejemplo, una tienda pequeña puede vender ' +
  'por redes sociales. Segundo, o sea, se pueden medir los resultados de cada campaña. En conclusión, las empresas que no ' +
  'se adaptan pierden clientes.';

const body = (overrides = {}) => ({
  topic: 'Marketing digital y su impacto en las empresas',
  modality: 'ClassPresentation',
  difficulty: 'Intermedia',
  targetSeconds: 60,
  durationSeconds: 58,
  transcript: TRANSCRIPT,
  ...overrides,
});

const post = (payload) => fetch(`${app.url}/api/analyze`, {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify(payload),
});

const modelReply = (overrides = {}) => ({
  text: JSON.stringify({
    summary: 'Exposición breve y ordenada sobre el marketing digital.',
    clarity: { score: 82, explanation: 'El tema se entiende desde el inicio.' },
    organization: { score: 140, explanation: 'Tiene introducción, dos ideas y conclusión.' },
    contentDevelopment: { score: 64, explanation: 'Los argumentos son correctos pero poco profundos.' },
    structure: {
      introduction: { present: true, quote: 'hoy les voy a hablar del marketing digital', comment: 'Presenta el tema.' },
      development: { present: true, quote: 'una frase que nunca se dijo en la exposición', comment: 'Dos ideas.' },
      conclusion: { present: true, quote: '«En conclusión, las empresas que no se adaptan pierden clientes»', comment: 'Cierre claro.' },
      coherence: 'Las ideas siguen un orden lógico.',
    },
    strengths: [
      { text: 'Usa un ejemplo concreto.', quote: 'una tienda pequeña puede vender por redes sociales' },
      { text: 'Numera sus ideas.', quote: '' },
      { text: 'Cierra con una conclusión.', quote: 'texto inventado por el modelo' },
    ],
    improvements: ['Desarrollar más el segundo argumento.'],
    corrections: [
      { issue: 'Muletilla al iniciar', why: 'Resta seguridad.', how: 'Empieza con una frase preparada.', originalQuote: 'Bueno, eh, buenas tardes', improvedVersion: 'Buenas tardes a todos.' },
      { issue: 'Idea poco desarrollada', why: 'Falta un dato.', how: 'Añade un ejemplo de medición.', originalQuote: 'esto lo dijo otra persona', improvedVersion: 'Por ejemplo, se puede medir cuántas ventas trae cada anuncio.' },
    ],
    nextPractice: ['Graba solo tu introducción tres veces.', 'Practica una exposición de 1 minuto sin muletillas.', 'Prepara un dato por cada argumento.'],
    ...overrides,
  }),
});

test('solo se muestran citas que aparecen literalmente en la transcripción', async () => {
  stub.state.nextGenerate = modelReply();
  const res = await post(body());
  const result = await res.json();
  assert.equal(res.status, 200, JSON.stringify(result));

  assert.equal(result.structure.introduction.quote, 'hoy les voy a hablar del marketing digital');
  assert.equal(result.structure.development.quote, '', 'cita inventada eliminada');
  assert.equal(result.structure.conclusion.quote, 'En conclusión, las empresas que no se adaptan pierden clientes', 'comillas retiradas, cita válida');
  assert.equal(result.strengths[0].quote, 'una tienda pequeña puede vender por redes sociales');
  assert.equal(result.strengths[2].quote, '');
  assert.equal(result.corrections[0].originalQuote, 'Bueno, eh, buenas tardes');
  assert.equal(result.corrections[1].originalQuote, '', 'corrección sin cita comprobada');
  assert.ok(result.corrections[1].improvedVersion.length > 0, 'la propuesta se conserva como ejemplo');
});

test('las puntuaciones se acotan a 0–100', async () => {
  stub.state.nextGenerate = modelReply();
  const result = await (await post(body())).json();
  assert.equal(result.organization.score, 100);
  assert.equal(result.clarity.score, 82);
});

test('el prompt contiene el tema y la transcripción, y pide no inventar', async () => {
  let sent;
  stub.state.nextGenerate = (json) => { sent = json; return modelReply(); };
  await post(body());
  const prompt = sent.contents[0].parts[0].text;
  assert.match(prompt, /Marketing digital y su impacto/);
  assert.match(prompt, /una tienda pequeña/);
  assert.match(sent.systemInstruction.parts[0].text, /No inventes/);
  assert.match(sent.systemInstruction.parts[0].text, /No evalúes ritmo, muletillas ni tiempo/);
});

test('con pocas palabras no se llama a Gemini y se explica por qué', async () => {
  const before = stub.state.requests.length;
  const res = await post(body({ transcript: 'Hola, eh, buenas tardes a todos.' }));
  assert.equal(res.status, 422);
  const result = await res.json();
  assert.equal(result.error, 'insufficient_speech');
  assert.match(result.message, /al menos 40/);
  assert.equal(stub.state.requests.length, before, 'no se consumió cuota de Gemini');
});

test('un análisis incompleto se rechaza', async () => {
  stub.state.nextGenerate = modelReply({ summary: '', clarity: null, organization: null, contentDevelopment: null });
  const res = await post(body());
  assert.equal(res.status, 502);
});

test('sin tema la solicitud es inválida', async () => {
  const res = await post(body({ topic: '' }));
  assert.equal(res.status, 400);
});

test('comprobador de citas: ignora mayúsculas y puntuación, exige al menos dos palabras', () => {
  const check = makeQuoteChecker('Primero, el marketing digital permite llegar a más clientes.');
  assert.equal(check('el Marketing Digital permite'), 'el Marketing Digital permite');
  assert.equal(check('marketing'), '');
  assert.equal(check('el marketing analógico'), '');
});
