# HearMe — MVP (Unity 6000.4.1f1 · URP 17.4)

Simulador 3D para practicar exposiciones frente a un público virtual.

## Flujo implementado y probado
Menú principal → Configuración de práctica → Auditorio 3D → Iniciar exposición → Pausar → Continuar → Finalizar → Resultados → Menú principal.

Prueba automatizada: **HearMe > Probar flujo completo** (resultado: PRUEBA SUPERADA). Informe y capturas en `Evidencias/` (fuera de Assets).

## Escenas (Assets/HearMe/Scenes, en este orden en el build)
| # | Escena | Contenido |
|---|---|---|
| 0 | MainMenu | Marca, «Practica. Expón. Mejora.», Comenzar práctica, Cómo funciona, Configuración (volumen, pantalla completa), Salir. |
| 1 | PracticeSetup | Tema (3–120 caracteres, validado), modalidad, dificultad del público, duración objetivo (3–20 min) y resumen. Se conserva en la sesión y se precarga la próxima vez. |
| 2 | Auditorium | Sala, escenario, atril, pantalla con el tema, graderío de 160 sillas, 41 personas animadas, iluminación URP, cámara con vista del orador y de la sala, HUD y barra de sesión. |
| 3 | Results | Tema, modalidad, dificultad, fecha, estado, duración real, objetivo y comparación, pausas. Indicadores de voz/IA marcados «No disponible». |

Las escenas se generan con código (menú **HearMe > Construir escena**) y quedan editables en el Editor.
`HearMeFirstRunSetup` las mantiene al día: cuando cambia la versión de un generador, Unity las regenera solo
(sale de Play si hace falta). Para volver a pedir confirmación, pon `AutoApply = false` en ese archivo.

## Código
| Carpeta | Responsabilidad |
|---|---|
| `Scripts/Core` | `SceneLoader` + `ScreenFader` (cambio de escena con fundido), `AppSettings` (PlayerPrefs), `ApplicationQuitter`, `SceneNames`. |
| `Scripts/Practice` | Modelo y lógica: `PracticeConfig`, `PracticeOptions`, `PracticeSessionStore`, `PracticeTimer` (cronómetro independiente de timeScale), `PracticeSessionController` (Iniciar/Pausar/Continuar/Finalizar), `PracticeResult`, `PracticeFormat`; público: `AudienceProfile`, `AudienceMember` (lógica), `AudienceAnimatedVisual` (Animator + IK de mirada y manos), `AudiencePrimitiveVisual` (respaldo sin modelos), `AudienceController`; `AuditoriumCameraRig`, `PresentationScreen`. |
| `Scripts/UI` | Controladores de pantalla (`MainMenuController`, `PracticeSetupController`, `AuditoriumHUDController`, `SessionControlsView`) y componentes reutilizables (`UIPanel`, `UIButtonFeedback`, `OptionSelector`, `NoticeToast`, `HearMePalette`). |
| `Scripts/Results` | `PracticeResultsController`. |
| `Editor` | Generadores de escenas, materiales, público, importación de modelos, captura y prueba automatizada. No entra en el build. |

Ensamblados: `HearMe.Runtime` (UI, TextMeshPro, Input System) y `HearMe.Editor` (solo Editor; además URP).

## HearMe 2.0 — Módulo 1 (interfaz y sesión)
- Paleta 2.0 en `HearMePalette`: #10182B, #192C4A, #7765C5, #4DD6C8, #FFFFFF, #E7EAF0.
- Duraciones 1, 3, 5, 10, 15 y 20 min; modalidad «Presentación libre» (selector en 2 filas).
- **Preparación antes de comenzar** (`PreparationPanel`): al entrar al auditorio resume la configuración y da
  pautas fijas según modalidad, duración y dificultad. «Estoy listo» habilita Iniciar; «Cambiar configuración» vuelve.
- **Tiempo** (`PracticeSessionController` + `SessionControlsView`): muestra «Quedan mm:ss», avisa 30 s antes del
  objetivo y al alcanzarlo abre `TargetReachedPrompt` («Seguir exponiendo» / «Finalizar»). Nunca finaliza sola;
  pasado el objetivo muestra «+mm:ss sobre el objetivo».
- Resultados: «Tu exposición ha terminado / Analicemos cómo lo hiciste.»
- Plan completo y auditoría: `Plan_HearMe_2.0.md`. Clave de IA: `Guia_Clave_Gemini.md`.

## HearMe 2.0 — Módulo 5 (micrófono)
Código en `Scripts/Audio` (namespace `HearMe.Audio`):
- `MicrophoneRecorder`: prueba de nivel (no guarda audio), grabación, pausa (apaga el micrófono), reanudación,
  fin. Convierte a 16 kHz (`LinearResampler`) y guarda PCM 16 bits **solo en memoria** (`PcmBuffer`).
  Errores para el estudiante: sin micrófono, no se pudo abrir, desconexión durante la exposición (se conserva lo
  grabado), sin sonido 3 s (privacidad de Windows o silenciado), versión web sin micrófono. Android pide permiso.
- `VoiceActivityAnalyzer`: tiempo hablando y silencios ≥ 3 s entre frases, según el nivel de la señal frente al
  ruido de fondo (aproximado; no reconoce palabras ni emociones).
- `SessionRecordingBridge`: graba al iniciar si hubo consentimiento, pausa/continúa con la sesión y al finalizar
  guarda el audio en `PracticeSessionStore.LastRecording` y las medidas en `PracticeResult`.
- `VoiceConsent`: interruptor «Grabar mi voz durante esta práctica» en la preparación, con la explicación del uso
  del audio (no sale del equipo en esta versión). Se recuerda la última elección como valor inicial.
- Interfaz: `MicrophoneSetupView` (preparación: consentimiento, micrófono, nivel en vivo, estado) y
  `MicrophoneStatusView` (barra de sesión: «● Grabando» con nivel, «Micrófono en pausa», «Sin grabación de voz»).
- Resultados: fila «Voz (medida con el micrófono)». Si no se grabó o no hubo voz lo dice; nunca inventa datos.
- Pruebas EditMode (`Tests/Editor`, 9 pruebas): voz y silencios con señales sintéticas, ruido, silencio absoluto,
  conversión 48→16 kHz y textos de resultados. Ejecutar: Window > General > Test Runner, o
  `Unity -batchmode -runTests -testPlatform EditMode`.

## HearMe 2.0 — Módulos 3 y 7 (servidor, transcripción y métricas)
- **Servidor** `backend/` (Node.js + Express 5): `GET /api/health`, `POST /api/transcribe`. Guarda la clave de Gemini
  en `backend/.env`, elige solo el modelo «flash» estable más reciente, sube audios grandes con la API de archivos y
  los borra al terminar, traduce los errores (clave inválida, cuota, sin internet) a mensajes claros. Ver `backend/README.md`.
- **Unity** (`Scripts/AI`): `HearMeApiClient` (UnityWebRequest, `http://localhost:3000`), `WavEncoder`,
  `SpeechMetrics` (palabras, palabras por minuto con rango 110–160 y muletillas por reglas explícitas que distinguen
  «este tema» de «…, este, …»; «entonces» solo si es repetitivo).
- **Resultados** → tarjeta «Tu voz con IA» (`AiTranscriptionController`): comprueba el servidor; si no está o falta
  la clave lo dice. Antes de enviar pide consentimiento explícito (qué se envía, a quién, uso en el plan gratuito, borrado).
  Al recibir la transcripción borra el audio de la memoria y muestra palabras, ritmo, muletillas y silencios, más la
  transcripción completa con desplazamiento.
- Pruebas: 11 del servidor (`npm test`, Gemini simulado) y 17 de Unity, incluidas 2 de integración Unity → servidor
  (se omiten si el servidor de prueba no está en marcha).

## HearMe 2.0 — Módulos 8 y 9 (análisis con IA y evaluación final)
- **Servidor** `POST /api/analyze` (solo texto): Gemini evalúa claridad, organización y desarrollo del contenido,
  identifica introducción/desarrollo/conclusión, fortalezas, aspectos por mejorar, correcciones personalizadas y
  ejercicios. Reglas: no inventar, no evaluar ritmo/muletillas/tiempo, no afirmar emociones. Con menos de 40 palabras
  no llama a Gemini y explica por qué.
- **Citas comprobadas** (`backend/src/services/quotes.js`): toda cita debe aparecer literalmente en la transcripción
  (ignorando mayúsculas y puntuación); si no, se elimina. Una corrección sin cita válida se muestra como
  «Ejemplo de cómo decirlo», nunca como «Dijiste».
- **Puntuación orientativa** (`Scripts/AI/SpeechScoring.cs`): promedio de los criterios disponibles. Los de IA vienen de
  Gemini; ritmo (100 entre 110–160 ppm, −2 por palabra fuera), muletillas (100 hasta 1/min, −12 por cada una más) y
  tiempo (100 dentro del margen) se calculan en el equipo. Un criterio sin datos aparece «No disponible» y no cuenta.
- **Pantalla** `Analysis` (escena 4): puntuación, criterios con su fuente (IA / medido), resumen general, estructura,
  fortalezas, aspectos por mejorar, correcciones («Dijiste… / Por qué / Cómo corregirlo / Podrías decir…»), próxima
  práctica y aviso de que no es una evaluación oficial ni científica. Se abre con «Ver análisis con IA» en resultados.
- Pruebas: 18 del servidor y 23 de Unity (incluye abrir la pantalla con un análisis de ejemplo y guardar un renderizado
  en `Evidencias/Pruebas/analisis_ejemplo.png`).

## HearMe 2.0 — Módulo 11 (historial) y guion mejorado
- **Historial** (`Scripts/History`): cada práctica se guarda al llegar a resultados en
  `%USERPROFILE%\AppData\LocalLow\HearMe\HearMe\Historial\<id>\practica.json` (+ `audio.wav` si el estudiante
  activó «Guardar el audio en mi historial» en la preparación). Se actualiza con la transcripción, el análisis, la
  puntuación y el guion. Escritura atómica; registros dañados se omiten.
- **Pantalla Historial** (menú principal → «Historial de prácticas»): lista (fecha, duración, puntuación), detalle con
  criterios, resumen, estructura, fortalezas, mejoras, correcciones y transcripción; «Escuchar mi audio»,
  «Abrir guion», «Borrar práctica» (con confirmación) y evolución de la puntuación cuando hay 2 o más análisis reales.
- **Guion mejorado** (`POST /api/script`, pantalla de análisis): Gemini reescribe la exposición con las ideas del
  estudiante y las correcciones, ajustada a la duración; no inventa datos (usa marcadores [entre corchetes]).
  «Descargar guion (.txt)» lo guarda en `Documentos\HearMe\Guiones` y lo abre.
- Pruebas: 22 del servidor, 28 de Unity (historial en carpeta temporal, audio guardado y reproducible, pantalla
  de historial renderizada en `Evidencias/Pruebas/historial_ejemplo.png`).

## Controles en el auditorio
- **Iniciar exposición** o **Espacio**: comienza el temporizador y pasa a la vista del orador.
- **Pausar / Continuar** o **Espacio**; **Esc** pausa.
- **Finalizar**: guarda el resultado y abre Resultados. «Salir» solo está disponible antes de iniciar.
- **Ver la sala / Vista del orador**: cambia la cámara. **Clic derecho + mouse**: mirar al público.

## Celular y tableta (Android)
- `AdaptiveCanvasScaler` (se añade solo a todos los canvas): en pantallas más anchas que 16:9 (celulares en
  horizontal, 19.5:9, 20:9) la interfaz se ajusta a la altura; en las más estrechas (4:3, 16:10) al ancho. Así siempre
  cabe completa. Verificado a 20:9 y 4:3 en las cuatro pantallas.
- Táctil: deslizar un dedo sobre la sala mueve la mirada (vista del orador); los botones funcionan con toques.
  Las indicaciones cambian a «Desliza el dedo…» y se omiten los atajos de teclado. El botón Atrás de Android
  equivale a Esc (pausa / volver). La opción «Pantalla completa» se oculta en el celular.
- Compilar: **HearMe > Compilar para celular (Android APK)** → `BuildAndroid/HearMe.apk` (horizontal, ARM64, IL2CPP,
  respeta la muesca de la cámara). Requiere el módulo Android Build Support de Unity Hub.

## Público
- Personajes de **Mixamo (Adobe)**: James, Megan, Kate, Louise, Leonard (`Art/Models/Audience/Characters`).
  Licencia de Mixamo: uso libre de regalías en proyectos; no se redistribuyen los archivos sueltos. Registrar en el F-09.
- Animaciones sentadas de Mixamo (`Art/Models/Audience/Animations`): SittingIdle (atento), SittingTalking (mira a un lado),
  SittingClap, SittingDisapproval, SittingAndPointing. «Sitting» (en el suelo) y «TypeToSit» se excluyen.
- Remy se omite automáticamente: su FBX mide 4,15 m (escala/geometría extra).
- Dificultad → distracción: Básica 8 %, Intermedia 25 %, Avanzada 45 % (comportamiento simulado; aún no reacciona a la voz).
- Importación automática (`HearMeModelImportRules`): Humanoid, animaciones en bucle sin desplazar la raíz,
  texturas extraídas, mapas normales correctos y máximo 1024 px (RNF-02).

## Qué NO hace todavía (fuera del alcance del MVP, F-13)
Reconocimiento de voz, ritmo, pausas de voz, palabras de relleno y preguntas con IA (Gemini). La pantalla de
resultados los muestra como «No disponible»; no se inventan datos.

## Paleta
Azul noche `#070B1E` / `#0E1433` / `#171E45` · Violeta `#7B5CFF` / `#26245E` · Turquesa `#2EE6D6` · Texto `#F4F6FF` / `#A9B0D6`
