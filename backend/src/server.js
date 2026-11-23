import { config, isGeminiConfigured } from './config.js';
import { createApp } from './app.js';
import { resolveModel } from './gemini/client.js';

const app = createApp();

app.listen(config.port, config.host, async () => {
  console.log(`[HearMe] Servidor listo en http://localhost:${config.port}`);
  if (!isGeminiConfigured()) {
    console.log('[HearMe] Falta GEMINI_API_KEY en backend/.env: el análisis con IA aparecerá como no disponible.');
    return;
  }

  try {
    console.log(`[HearMe] Gemini configurado. Modelo: ${(await resolveModel()).replace('models/', '')}`);
  } catch (error) {
    console.log(`[HearMe] Gemini configurado, pero hay un problema: ${error.message}`);
  }
});
