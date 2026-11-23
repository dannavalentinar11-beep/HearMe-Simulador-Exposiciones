// Diagnóstico del equipo de desarrollo: prueba una llamada mínima a Gemini y muestra el estado y el
// mensaje de error de Google (nunca muestra la clave). Uso: node test/manual/diagnose.js [modelo]
import { config } from '../../src/config.js';

const model = process.argv[2] || 'gemini-3.8-flash';
const url = `${config.geminiBaseUrl}/v1beta/models/${model}:generateContent`;
const body = {
  contents: [{ role: 'user', parts: [{ text: 'Responde solo con la palabra: listo' }] }],
};

const response = await fetch(url, {
  method: 'POST',
  headers: { 'x-goog-api-key': config.geminiApiKey, 'Content-Type': 'application/json' },
  body: JSON.stringify(body),
});
const text = await response.text();
console.log(`Modelo: ${model}  Estado HTTP: ${response.status}`);
console.log(text.replaceAll(config.geminiApiKey, '[clave]').slice(0, 1200));
