import http from 'node:http';

/** WAV PCM 16 bits mono de la duración indicada (tono suave), como los que envía Unity. */
export function makeWav(seconds, sampleRate = 16000) {
  const samples = Math.round(seconds * sampleRate);
  const buffer = Buffer.alloc(44 + samples * 2);
  buffer.write('RIFF', 0, 'ascii');
  buffer.writeUInt32LE(36 + samples * 2, 4);
  buffer.write('WAVE', 8, 'ascii');
  buffer.write('fmt ', 12, 'ascii');
  buffer.writeUInt32LE(16, 16);
  buffer.writeUInt16LE(1, 20);
  buffer.writeUInt16LE(1, 22);
  buffer.writeUInt32LE(sampleRate, 24);
  buffer.writeUInt32LE(sampleRate * 2, 28);
  buffer.writeUInt16LE(2, 32);
  buffer.writeUInt16LE(16, 34);
  buffer.write('data', 36, 'ascii');
  buffer.writeUInt32LE(samples * 2, 40);
  for (let i = 0; i < samples; i++) {
    buffer.writeInt16LE(Math.round(Math.sin((2 * Math.PI * 220 * i) / sampleRate) * 3000), 44 + i * 2);
  }
  return buffer;
}

/**
 * Servidor que imita la API de Gemini SOLO para las pruebas automatizadas.
 * Registra las peticiones para comprobar qué envía el backend.
 */
export async function startStubGemini() {
  const state = {
    requests: [],
    nextGenerate: null, // { status, body } o función(requestJson)
    deleted: [],
    uploads: 0,
  };

  const server = http.createServer(async (req, res) => {
    const chunks = [];
    for await (const chunk of req) chunks.push(chunk);
    const raw = Buffer.concat(chunks);
    state.requests.push({ method: req.method, url: req.url, headers: req.headers, size: raw.length });
    const send = (status, body, extraHeaders = {}) => {
      res.writeHead(status, { 'Content-Type': 'application/json', ...extraHeaders });
      res.end(typeof body === 'string' ? body : JSON.stringify(body));
    };

    if (req.headers['x-goog-api-key'] !== 'test-key' && !req.url.startsWith('/upload-session')) {
      return send(403, { error: { message: 'bad key' } });
    }

    if (req.method === 'GET' && req.url.startsWith('/v1beta/models')) {
      return send(200, {
        models: [
          { name: 'models/gemini-2.0-flash', supportedGenerationMethods: ['generateContent'] },
          { name: 'models/gemini-2.5-flash', supportedGenerationMethods: ['generateContent'] },
          { name: 'models/gemini-2.5-flash-lite', supportedGenerationMethods: ['generateContent'] },
          { name: 'models/gemini-3-flash-preview', supportedGenerationMethods: ['generateContent'] },
          { name: 'models/gemini-2.5-pro', supportedGenerationMethods: ['generateContent'] },
          { name: 'models/text-embedding-004', supportedGenerationMethods: ['embedContent'] },
        ],
      });
    }

    if (req.method === 'POST' && req.url.includes(':generateContent')) {
      const json = JSON.parse(raw.toString('utf8'));
      const reply = typeof state.nextGenerate === 'function' ? state.nextGenerate(json) : state.nextGenerate;
      if (!reply) return send(500, { error: { message: 'no reply configured' } });
      if (reply.status && reply.status !== 200) return send(reply.status, reply.body ?? {});
      return send(200, { candidates: [{ finishReason: 'STOP', content: { parts: [{ text: reply.text }] } }] });
    }

    if (req.method === 'POST' && req.url === '/upload/v1beta/files') {
      const address = server.address();
      return send(200, {}, { 'x-goog-upload-url': `http://127.0.0.1:${address.port}/upload-session/1` });
    }

    if (req.method === 'POST' && req.url.startsWith('/upload-session/')) {
      state.uploads++;
      return send(200, { file: { name: 'files/abc123', uri: 'https://stub/files/abc123', state: 'ACTIVE' } });
    }

    if (req.method === 'DELETE' && req.url.startsWith('/v1beta/files/')) {
      state.deleted.push(req.url.replace('/v1beta/', ''));
      return send(200, {});
    }

    return send(404, { error: { message: 'not found' } });
  });

  await new Promise((resolve) => server.listen(0, '127.0.0.1', resolve));
  const { port } = server.address();
  return { state, url: `http://127.0.0.1:${port}`, close: () => new Promise((r) => server.close(r)) };
}

/** Arranca la app de HearMe en un puerto libre. */
export async function startApp(createApp) {
  const app = createApp();
  const server = await new Promise((resolve) => {
    const s = app.listen(0, '127.0.0.1', () => resolve(s));
  });
  const { port } = server.address();
  return { url: `http://127.0.0.1:${port}`, close: () => new Promise((r) => server.close(r)) };
}
