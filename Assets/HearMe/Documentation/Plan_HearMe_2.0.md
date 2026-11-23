# HearMe 2.0 — Auditoría técnica y plan por módulos

Fecha de la auditoría: 22 de noviembre de 2026.

**Entorno:** el producto definitivo es el proyecto Unity `C:\Users\Usuario\HearMe` (Unity 6000.4.1f1, URP 17.4, C#, TextMeshPro, Input System).
El Artifact web (`claude.ai/artifact/T1cCN7EGUE4ktQk4GuAk38`) es solo una compilación WebGL del mismo proyecto para verlo en iPhone. No es un desarrollo aparte y no se programa ahí.

---

## 1. Qué existe hoy (verificado)

| Área | Estado actual | Evidencia |
|---|---|---|
| Flujo | Menú → Configuración → Auditorio → Iniciar/Pausar/Continuar/Finalizar → Resultados → Menú | Prueba automatizada «HearMe > Probar flujo completo»: superada |
| Configuración | Tema validado (3–120 caracteres), 3 modalidades, 3 dificultades, duración 3/5/10/15/20 min, resumen en vivo, se recuerda la última configuración | `PracticeSetupController`, `PracticeOptions` |
| Auditorio | 160 sillas en graderío, escenario, atril, pantalla con el tema, luces URP | `Auditorium*Builder` |
| Público | 41 personas Mixamo (5 modelos: James, Megan, Kate, Louise, Leonard), sentadas y animadas. Estados: atento, mira a un lado, celular (IK de mirada y manos). Distracción 8 %, 25 % o 45 % según la dificultad | `AudienceMember`, `AudienceAnimatedVisual` |
| Cámaras | Vista del orador y vista de la sala con transición suave; mirar con clic derecho o deslizando el dedo, con límites (±55° / ±20°) | `AuditoriumCameraRig` |
| Sesión | Temporizador real que no cuenta las pausas, pausas registradas, progreso hacia el objetivo, atajos Espacio/Esc | `PracticeTimer`, `PracticeSessionController` |
| Resultados | Solo datos reales: duración, objetivo, comparación, pausas, fecha. Voz e IA marcadas «No disponible» | `PracticeResultsController` |
| Plataformas | Windows (.exe), Android (.apk), Web/iPhone (WebGL). Interfaz adaptable y táctil | `HearMeBuildTool`, `AdaptiveCanvasScaler` |
| Arquitectura | Modular: 36 scripts de juego y 22 de Editor, ninguno de más de 420 líneas. Las escenas se generan con código y se versionan automáticamente | `HearMeFirstRunSetup` |

## 2. Brechas frente a HearMe 2.0

| # | Requisito 2.0 | Hoy | Trabajo |
|---|---|---|---|
| 3 | Duración de 1 min y modalidad «Presentación libre» | No existen | Pequeño |
| 3 | Pantalla de preparación antes de comenzar | No existe | Mediano |
| 2 | Paleta #10182B / #192C4A / #7765C5 / #4DD6C8 / #E7EAF0 | Se usa #070B1E / #0E1433 / #7B5CFF / #2EE6D6 | Pequeño (un solo archivo, `HearMePalette`) |
| 4 | Respaldos que no tapen a las personas; rostros visibles; más luz | Respaldos de 0,55 m; sala oscura al fondo | Mediano |
| 4 | Diversidad del público (ropa, peinados, tonos de piel) | Solo 5 modelos; Remy excluido (escala errónea) | Mediano: más personajes de Mixamo y variación de materiales |
| 4 | Expositor con atril, reposo, hablar y gestos | No existe | Mediano: personaje y animaciones de Mixamo |
| 6 | Asentir, cambiar de postura, aplaudir al final | Solo atento, mira a un lado y celular | Mediano: nuevas animaciones y estados |
| 7 | Micrófono: permiso, indicador de grabación, nivel de audio, errores | No hay audio en el proyecto | Grande |
| 7 | Sonido ambiente; aviso a los 30 s; aviso al llegar al objetivo sin cortar | No existen | Mediano |
| 8 | Transcripción y análisis del discurso | No existen | Grande (backend + IA) |
| 9 | Puntuación 0–100 con criterios, fortalezas, correcciones con citas reales | No existen | Grande |
| 10 | Preguntas del público con IA y evaluación de respuestas | No existen | Grande |
| 11 | Backend Node.js + Express con la clave de Gemini en el servidor | No existe | Grande |
| 12 | Consentimiento antes de grabar | No existe | Pequeño |
| 13–14 | Bienvenida, finalización, historial y comparación | No existen | Mediano |

## 3. Riesgos y restricciones técnicas

1. **Sin control de versiones.** El proyecto no está en Git (y Git no está instalado). Antes de un cambio de esta escala conviene instalar Git y hacer un primer commit para poder volver atrás.
2. **El micrófono no funciona en la versión web (iPhone).** El micrófono de Unity no existe en WebGL, y la página publicada en claude.ai no puede pedir el micrófono. La voz y la IA serán para Windows (y Android); la versión web seguirá sirviendo para recorrer el auditorio.
3. **La clave de Gemini.** Debe crearla la autora en Google AI Studio y guardarla en `backend/.env`. Nunca va dentro de Unity ni en código público.
4. **Privacidad.** Si la transcripción la hace Gemini, el audio sale del equipo hacia Google. Hay que decirlo antes de grabar y pedir consentimiento. El archivo de audio se borra al terminar el análisis.
5. **Indicadores verificables.** Las palabras por minuto, las pausas y las muletillas se calculan localmente con reglas comprobables (transcripción y nivel del micrófono), no las «estima» la IA. La IA solo redacta el análisis cualitativo, la puntuación justificada y las preguntas, y debe citar solo frases que estén en la transcripción.
6. **Personajes.** Más diversidad requiere descargar más personajes y animaciones de Mixamo con la cuenta de Adobe de la autora (ella inicia sesión). Blender 4.4 y 5.2 están instalados para ajustes de escala y materiales.

## 4. Arquitectura propuesta

```
Unity (Windows/Android)                     backend/ (Node.js + Express, en el mismo PC: http://localhost:3000)
├─ MicrophoneRecorder  ── WAV (16 kHz) ──▶  POST /api/transcribe   → Gemini (audio → texto con marcas de tiempo)
├─ SpeechMetrics (local: ppm, pausas, muletillas)
├─ HearMeApiClient     ── JSON ─────────▶  POST /api/analyze      → Gemini (análisis, puntuación, correcciones)
│                                          POST /api/questions    → Gemini (3–5 preguntas sobre lo dicho)
│                                          POST /api/answers      → Gemini (evaluación de cada respuesta)
│                                          GET  /api/health       → indica si hay clave configurada
└─ PracticeHistory (JSON local en persistentDataPath)
```

- **Sin backend o sin clave:** Unity lo detecta con `/api/health`. Muestra «Análisis con IA no disponible: configura el servidor», conserva la duración, el temporizador y las métricas locales, y nunca muestra respuestas inventadas.
- La clave solo vive en `backend/.env` (incluido en `.gitignore`). Unity solo conoce la URL del backend.
- Las respuestas de Gemini se piden en JSON con un esquema fijo y se validan. Si una respuesta no cumple el esquema, se muestra un error, no datos a medias.

## 5. Plan por módulos (orden de ejecución propuesto)

| Orden | Módulo | Contenido | Necesita de la autora |
|---|---|---|---|
| 1 | M1 Interfaz + M6 Sesión | Paleta 2.0, duración 1 min, «Presentación libre», pantalla de preparación, aviso a los 30 s, aviso al llegar al objetivo con «Seguir» / «Finalizar», pantalla de finalización | Nada |
| 2 | M5 Micrófono | Consentimiento, elección de micrófono, indicador «Grabando», nivel de audio en vivo, pausa/continuar de la grabación, errores (sin micrófono, permiso denegado) | Probar con su micrófono |
| 3 | M11-base Backend | Servidor Express, `/api/health`, manejo de errores, `.env` de ejemplo | Crear la clave de Gemini |
| 4 | M7 Transcripción + métricas | Envío del audio, transcripción, palabras por minuto, pausas largas, muletillas por reglas | — |
| 5 | M8 + M9 Análisis y evaluación | Puntuación 0–100 por criterio, «No disponible» cuando falten datos, fortalezas, aspectos por mejorar, correcciones con citas reales, ejercicios | — |
| 6 | M10 Preguntas | 3–5 preguntas según dificultad, respuesta por texto o voz, evaluación de cada respuesta | — |
| 7 | M11 Historial | Lista de prácticas, detalle, evolución cuando haya 2 o más sesiones con datos | — |
| 8 | M2 Auditorio + personajes | Respaldos bajos, filas escalonadas, más luz, más diversidad, expositor en el escenario | Descargar personajes y animaciones de Mixamo |
| 9 | M3 Cámaras | Ajuste de la vista del orador (rostros visibles), expositor visible sin tapar, transición y límites | — |
| 10 | M4 Público | Asentir, cambiar de postura, aplaudir al final, reacciones según dificultad | Animaciones de Mixamo |
| 11 | M7-b Ambiente sonoro | Murmullo discreto de sala, pasos, aplauso final | — |
| 12 | M12 Pruebas y entrega | Prueba automatizada extendida, rendimiento, compilaciones, documentación | — |

Las funciones de IA van antes que el 3D porque son el núcleo de la propuesta de valor (F-13). El auditorio ya funciona y se perfecciona después.

Cada módulo se cierra con: cambios hechos, cómo probarlo, qué quedó pendiente y prueba real en Unity antes de declararlo terminado.
