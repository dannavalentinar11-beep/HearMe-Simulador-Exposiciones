# HearMe — Entrega del rediseño «Cinematic Academic Simulator»

Proyecto: Unity 6000.4.1f1 · URP 17.4 · C# · TextMeshPro · Input System, con backend Node.js + Express + Gemini.
Fecha: 25 de noviembre de 2026.

## 1. Auditoría inicial (estado antes de este rediseño)
| Área | Estado encontrado |
|---|---|
| Flujo menú → configuración → preparación → auditorio → resultados → análisis → historial | Implementado y probado |
| Micrófono con consentimiento, prueba de nivel, indicador «Grabando», pausa, errores | Implementado |
| Transcripción (Gemini) y métricas locales (ppm, muletillas, silencios) | Implementado |
| Análisis con IA con citas comprobadas, puntuación orientativa, guion en Word | Implementado |
| Historial con audio, análisis y evolución | Implementado |
| Paleta «Cinematic» (#101322, #24213F, #6553A6, #39C6C8, #E9A96B, #F0EDF7) | **Faltaba** (otra paleta) |
| Iluminación mixta cálida (escenario) / fría (sala) | **Faltaba** (toda cálida) |
| Preguntas del público con IA y evaluación de respuestas | **Faltaba** |
| Reacción del público al finalizar | **Faltaba** |
| Acceso a historial desde resultados; preguntas desde análisis | **Faltaba** |
| Personajes stylized nuevos y diversos | Solo 5 modelos Mixamo (requiere descargar recursos) |

## 2. Cambios visuales
- **Paleta** aplicada a todas las pantallas desde `Scripts/UI/HearMePalette.cs`: Midnight Navy y Deep Violet en fondos,
  Cinematic Purple en identidad, Digital Teal en acciones e indicadores, Warm Amber en avisos y luz de escenario, Soft White en textos.
- **Fondo** de pantallas regenerado con la nueva paleta (`HM_Background_v4`); el fondo del menú es un renderizado del auditorio.
- **Iluminación mixta** (`Editor/AuditoriumLightingBuilder.cs`): foco principal y baño ámbar #E9A96B sobre escenario y atril;
  bañado azul-violeta en paredes, apliques y luces de techo frías, ambiente azul-violeta. Rostros iluminados por una luz frontal neutra.
- **Vista general** reubicada en un costado alto: muestra a la vez escenario, atril, pantalla y rostros del público.
- **Íconos** con fuente propia (`HearMeIcons`, Material Icons) para que no los reemplace Inter.

## 3. Cambios técnicos
- **Preguntas del público** — backend `src/services/questions.js`: `POST /api/questions` (3–5 preguntas basadas en la
  transcripción y la dificultad) y `POST /api/answer` (relevancia, claridad, coherencia, argumentación, aspectos correctos,
  incompletos, errores conceptuales, recomendaciones y respuesta mejorada). Sin datos suficientes no se llama a Gemini.
- **Unity**: escena `Questions` (`Editor/QuestionsSceneBuilder.cs`, `Scripts/Results/QuestionsController.cs`), modelos en
  `Scripts/AI/QuestionModels.cs`, cliente `HearMeApiClient.QuestionsAsync/AnswerAsync`. Las preguntas y evaluaciones se guardan
  en el historial (`PracticeRecord.questions`) y se muestran en su detalle.
- **Aplauso al finalizar** (comportamiento simulado): `AudienceController.Applaud()` → `AudienceMember.React("SittingClap")`;
  la sesión espera 2,2 s antes de abrir los resultados (`PracticeSessionController.applauseSeconds`). El aviso lo indica como reacción simulada.
- **Navegación**: «Historial» en resultados; «Preguntas del público» en el análisis.
- Temporizador: usa el reloj de juego solo cuando se graba video a cuadros fijos (sin cambio en uso normal).

## 4. Funcionalidades verificadas
- Servidor: **27/27** pruebas (`npm test`, Gemini simulado), incluidas 5 de preguntas y respuestas.
- Unity: **29** pruebas superadas (EditMode y pantallas en modo Play). 1 omitida y 1 de integración que depende del servidor de prueba
  (ver «Errores detectados»).
- Capturas de entrega generadas y revisadas: `Evidencias/Entrega/01…11` (menú, configuración, preparación, vista del orador,
  vista general, aplauso, resultados, análisis, correcciones, preguntas, historial). Las de análisis, preguntas e historial usan
  **datos de ejemplo** (los temas empiezan por «Ejemplo»).
- Compilación Windows x86-64 con 7 escenas: correcta.

## 5. Pendiente
- Personajes stylized nuevos y más diversos (ropa, peinados, tonos de piel): requiere descargar modelos (Mixamo u otros) con la
  cuenta de la autora; hoy hay 5 modelos.
- Animaciones de tomar notas, asentir y cambiar de postura: requieren clips nuevos; hoy hay atención, mirar a un lado, celular y aplauso.
- Responder preguntas por voz (hoy por texto).
- Expositor visible en el escenario.

## 6. Errores detectados
- Iconos de pausa y bandera mostraban otros caracteres (Inter usa los mismos códigos): **corregido**.
- Fuentes con atlas múltiple que perdía caracteres: **corregido** (atlas único 2048).
- La prueba de integración Unity→servidor falló porque había un servidor real sin clave en el puerto 3000: **ajustada** para
  omitirse si no es el servidor de prueba.
- El fondo del menú renderizado en el editor sale algo sobreexpuesto: se atenuó con el velo azul noche.

## 7. Cómo ejecutar
1. `HEARME_WINDOWS_PORTABLE\Abrir HearMe.cmd` (simulador + servidor si hay Node.js).
2. Para la IA: en `Servidor IA (opcional)` copia `.env.example` como `.env` y pega tu clave de Gemini.
3. Proyecto Unity: Unity Hub → Add project from disk → carpeta `HearMe` (Unity 6000.4.1f1). Menú **HearMe** para regenerar escenas,
   compilar y probar.
