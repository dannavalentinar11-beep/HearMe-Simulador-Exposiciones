# Servidor de HearMe (Node.js + Express)

Hace de intermediario entre Unity y Gemini. **La clave de Gemini vive solo aquí**, en `backend/.env`
(excluido de Git). Unity solo conoce la dirección `http://localhost:3000`.

## Ponerlo en marcha
1. Instala Node.js 20 o superior (https://nodejs.org).
2. Crea tu clave de Gemini (`Assets/HearMe/Documentation/Guia_Clave_Gemini.md`).
3. Copia `.env.example` como `.env` y pega la clave en `GEMINI_API_KEY=`.
4. Abre **«Iniciar servidor HearMe.cmd»** y deja la ventana abierta mientras usas el simulador.
   Debe decir `Servidor listo en http://localhost:3000` y el modelo de Gemini elegido.

Sin clave el servidor arranca igual: HearMe muestra «Análisis con IA no disponible» y nunca inventa resultados.

## Rutas
| Ruta | Uso |
|---|---|
| `GET /api/health` | Estado: si hay clave y qué modelo se usa. |
| `POST /api/transcribe` | Cuerpo `audio/wav` (PCM 16 bits mono). Devuelve la transcripción literal (con muletillas). Audios grandes se suben con la API de archivos de Gemini y se borran al terminar. |

## Privacidad
- Solo escucha en este equipo (`127.0.0.1`).
- El audio no se escribe en disco ni se registra en la consola.
- Unity pide consentimiento explícito antes de cada envío y borra el audio de su memoria al recibir la transcripción.

## Pruebas
`npm test` usa un **Gemini simulado** (respuestas fijas), solo para comprobar el servidor sin gastar cuota.
`node test/manual/run-with-stub.js` arranca el servidor con ese simulador para probar Unity de punta a punta;
nunca debe usarse con estudiantes.
