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

const TRANSCRIPT = Array(10).fill('El marketing digital permite medir los resultados de cada campaña.').join(' ');
const post = (path, payload) => fetch(`${app.url}${path}`, {
  method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(payload),
});

test('genera preguntas basadas en la transcripción y la dificultad', async () => {
  let sent;
  stub.state.nextGenerate = (json) => {
    sent = json;
    return { text: JSON.stringify({ questions: [
      { question: '¿Qué indicadores usarías para medir una campaña?', focus: 'evidencia', level: 'avanzada', basedOn: 'medir resultados' },
      { question: '¿Por qué medir resultados ayuda a decidir el presupuesto?', focus: 'argumentación', level: 'intermedia', basedOn: 'medición' },
      { question: '¿Qué limitaciones tiene medir solo clics?', focus: 'vacío conceptual', level: 'rara', basedOn: '' },
      { question: 'corta', focus: '', level: 'básica', basedOn: '' },
    ] }) };
  };
  const res = await post('/api/questions', { topic: 'Marketing digital', difficulty: 'Advanced', transcript: TRANSCRIPT });
  const body = await res.json();
  assert.equal(res.status, 200, JSON.stringify(body));
  assert.equal(body.questions.length, 3, 'descarta preguntas demasiado cortas');
  assert.equal(body.questions[2].level, 'intermedia', 'nivel desconocido → intermedia');
  assert.match(sent.contents[0].parts[0].text, /exigentes/);
  assert.match(sent.systemInstruction.parts[0].text, /No hagas preguntas genéricas/);
});

test('con menos de 3 preguntas válidas responde error en vez de mostrar pocas', async () => {
  stub.state.nextGenerate = { text: JSON.stringify({ questions: [{ question: '¿Qué es el marketing digital?', focus: 'x', level: 'básica', basedOn: '' }] }) };
  const res = await post('/api/questions', { topic: 'Marketing digital', transcript: TRANSCRIPT });
  assert.equal(res.status, 502);
});

test('evalúa una respuesta con puntuaciones acotadas y respuesta mejorada', async () => {
  let sent;
  stub.state.nextGenerate = (json) => {
    sent = json;
    return { text: JSON.stringify({
      relevance: 90, clarity: 120, coherence: 70, argumentation: 60,
      summary: 'Responde la pregunta con un ejemplo, pero sin datos.',
      correct: ['Menciona el retorno de inversión.'], incomplete: ['No explica cómo calcularlo.'], conceptualErrors: [],
      recommendations: ['Agrega una métrica concreta.'], improvedAnswer: 'Usaría el retorno de inversión [agrega un dato].',
    }) };
  };
  const res = await post('/api/answer', { topic: 'Marketing digital', transcript: TRANSCRIPT,
    question: '¿Qué indicadores usarías?', answer: 'Usaría el retorno de inversión y las ventas.' });
  const body = await res.json();
  assert.equal(res.status, 200, JSON.stringify(body));
  assert.equal(body.clarity, 100);
  assert.deepEqual(body.conceptualErrors, []);
  assert.match(sent.contents[0].parts[0].text, /Usaría el retorno de inversión y las ventas/);
});

test('una respuesta vacía no se envía a Gemini', async () => {
  const before = stub.state.requests.length;
  const res = await post('/api/answer', { topic: 'Marketing digital', transcript: TRANSCRIPT, question: '¿Qué indicadores?', answer: 'no sé' });
  assert.equal(res.status, 422);
  assert.equal(stub.state.requests.length, before);
});

test('sin suficiente discurso no se generan preguntas', async () => {
  const res = await post('/api/questions', { topic: 'Tema', transcript: 'Hola a todos.' });
  assert.equal(res.status, 422);
});
