# Arquitectura general — HearMe

```
┌──────────────────────── Unity 6 (Windows / Android) ────────────────────────┐
│ Escenas: MainMenu → PracticeSetup → Auditorium → Results → Analysis          │
│          → Questions · History (generadas por código, carpeta Editor)        │
│ Scripts/Core      Carga de escenas con fundido, ajustes, salida              │
│ Scripts/Practice  Configuración, temporizador, sesión, público, cámaras      │
│ Scripts/Audio     Micrófono, medición local de voz, WAV, consentimiento      │
│ Scripts/AI        Cliente HTTP, métricas (ppm, muletillas), puntuación       │
│ Scripts/Results   Resultados, análisis, preguntas                            │
│ Scripts/History   Historial local (JSON + audio WAV), guion en Word          │
└───────────────────────────────┬─────────────────────────────────────────────┘
                                │ HTTP JSON / audio WAV  (http://localhost:3000)
┌───────────────────────────────▼──────── Backend Node.js + Express ──────────┐
│ GET  /api/health      ¿hay clave? ¿qué modelo?                               │
│ POST /api/transcribe  audio → transcripción literal (con muletillas)         │
│ POST /api/analyze     transcripción → evaluación; citas comprobadas          │
│ POST /api/script      guion mejorado sin datos inventados                    │
│ POST /api/questions   3–5 preguntas basadas en la exposición                 │
│ POST /api/answer      evaluación de la respuesta del estudiante              │
│ Clave en backend/.env · reintentos y modelos de respaldo · errores claros    │
└───────────────────────────────┬─────────────────────────────────────────────┘
                                ▼  API de Gemini (Google)
```

**Principios:** la clave nunca va en Unity; consentimiento antes de grabar y antes de enviar audio; ritmo, muletillas,
silencios y tiempo se calculan en el equipo con reglas verificables; la IA solo aporta el análisis cualitativo y sus citas se
comprueban contra la transcripción; si algo no se puede medir se muestra «No disponible»; los comportamientos del público son simulados.

Documentación técnica detallada: [`Assets/HearMe/Documentation/`](../Assets/HearMe/Documentation/) (README_Arquitectura, Plan_HearMe_2.0, Entrega_Rediseno_Cinematografico, Guia_Clave_Gemini).
