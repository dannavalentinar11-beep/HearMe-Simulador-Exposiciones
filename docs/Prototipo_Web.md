# Versión web de HearMe

**URL:** https://dannavalentinar11-beep.github.io/HearMe-Simulador-Exposiciones/
**Servidor de IA:** https://hearme-ia.onrender.com (Render, plan gratuito)

## Arquitectura
```
Navegador (GitHub Pages)                       Render (servidor Node.js)              Google
Unity WebGL ── micrófono: getUserMedia ──┐
            ── HTTPS (audio WAV / JSON) ─┼──► /api/transcribe, /api/analyze, ... ──► API de Gemini
            ◄── resultados ──────────────┘    CORS solo para la página de HearMe     (clave secreta en Render)
                                              límite: 30 llamadas/h por IP, 300/día
```
- Es la misma aplicación Unity, compilada a WebGL. No es una maqueta aparte.
- **Micrófono:** el plugin `Assets/HearMe/Plugins/WebGL/HearMeWeb.jslib` usa `getUserMedia` y Web Audio, convierte a 16 kHz
  y entrega el audio a `MicrophoneRecorder`, que en Windows usa la API nativa de Unity.
- **IA:** `index.html` define `window.HEARME_API_URL`. El cliente de Unity usa esa dirección en la web y `localhost:3000`
  en Windows. La clave de Gemini nunca está en el navegador ni en GitHub.
- **Historial:** se guarda en el almacenamiento del navegador (IndexedDB) y se sincroniza al guardar o borrar.
- **Guion en Word:** se entrega como descarga del navegador.

## Qué funciona
| Funcionalidad | Web |
|---|---|
| Menú, configuración, preparación, auditorio 3D, cámaras, temporizador, pausa, aplauso | Sí |
| Grabación de voz con permiso del navegador, prueba de nivel | Sí (Chrome, Edge o Firefox con HTTPS) |
| Transcripción, análisis, preguntas y evaluación de respuestas con Gemini | Sí, con el servidor en línea |
| Guion mejorado descargable en Word | Sí (descarga del navegador) |
| Historial con audio | Sí, en el navegador (por equipo y navegador) |
| Ejemplo de demostración rotulado | Sí |
| Botón «Salir» | Oculto (los navegadores no permiten cerrar la página) |

## Limitaciones
- **Arranque del servidor gratuito:** se apaga tras unos 15 minutos sin uso; la primera conexión tarda hasta 1 minuto.
- **Velocidad de Gemini:** depende de Google. Si un modelo está lento, el servidor pasa al modelo de respaldo.
- **Límite de uso:** 30 llamadas a la IA por hora por persona y 300 al día (configurable en Render).
- **Memoria:** el auditorio usa unos 3 GB de memoria WebAssembly. Recomendado en computador; en celular puede no cargar.

## Despliegue
1. Unity: **HearMe → Compilar versión web** genera `BuildWeb/`. Su contenido, junto con el `index.html` propio, se publica en
   la rama `gh-pages` (GitHub Pages).
2. Servidor: `render.yaml` (Blueprint de Render) crea el servicio `hearme-ia` desde `backend/`. La clave se ingresa en
   Render como `GEMINI_API_KEY` (secreta). `ALLOWED_ORIGINS` limita quién puede llamarlo.
