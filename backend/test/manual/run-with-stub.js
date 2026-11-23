// SOLO PARA PRUEBAS DEL EQUIPO DE DESARROLLO.
// Arranca el servidor de HearMe conectado a un Gemini SIMULADO que devuelve una transcripción fija,
// para comprobar el recorrido Unity → servidor → respuesta sin clave real. Nunca se usa con estudiantes.
// Uso: node test/manual/run-with-stub.js   (puerto 3000)
import { startStubGemini } from '../helpers.js';

const stub = await startStubGemini();
stub.state.nextGenerate = {
  text: JSON.stringify({
    speechDetected: true,
    language: 'es',
    transcript: 'Bueno, eh, buenas tardes. Hoy les voy a hablar de este tema: el marketing digital. O sea, cómo las empresas, este, ' +
      'usan las redes sociales para vender. Eh, primero veremos los canales y luego los resultados. En conclusión, las empresas deben adaptarse.',
    segments: [{ startSeconds: 0.5, endSeconds: 14.0, text: 'Bueno, eh, buenas tardes…' }],
  }),
};

process.env.GEMINI_API_KEY = 'test-key';
process.env.GEMINI_API_BASE = stub.url;
process.env.GEMINI_MODEL = 'gemini-simulado-pruebas';
process.env.PORT = process.env.PORT || '3000';
await import('../../src/server.js');
console.log('[HearMe][PRUEBA] Gemini SIMULADO activo: las respuestas son fijas y solo sirven para probar.');
