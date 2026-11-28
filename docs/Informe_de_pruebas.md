# Informe de pruebas — HearMe (F-13)
Equipo: Windows 11 Pro · Unity 6000.4.1f1 · Node.js 26 · Fecha de ejecución: 26 de noviembre de 2026 (salvo donde se indica).
Solo se marca **Aprobado** lo que se ejecutó. Las capturas se renderizaron con la cámara de Unity (no del escritorio).

| # | Funcionalidad evaluada | Procedimiento realizado | Resultado obtenido | Estado | Evidencia |
|---|---|---|---|---|---|
| 1 | Inicio de la aplicación | Se ejecutó `HearMe.exe` de la carpeta portable (modo sin ventana) y se revisó el registro | El motor arrancó, cargó el juego y siguió ejecutándose a los 12 s; 0 errores | Aprobado | `evidencias/arranque_ejecutable.log` |
| 2 | Navegación entre pantallas | Prueba automática en modo Play: menú → configuración → preparación → auditorio → resultados → análisis → preguntas → historial | Todas las escenas cargaron y mostraron su contenido | Aprobado | Capturas 01–11; `evidencias/pruebas_unity.txt` |
| 3 | Configuración de exposición | Se escribió el tema y se eligió duración de 1 min y modalidad | El resumen reflejó tema, modalidad, dificultad y 1 min | Aprobado | `02_configuracion.png` |
| 4 | Pantalla de preparación y consentimiento | Se abrió el auditorio | Aparecen resumen, pautas y casillas de grabación (desactivadas por defecto) | Aprobado | `03_preparacion.png` |
| 5 | Temporizador | Iniciar, cambiar de cámara, pausar y continuar durante la grabación del video | Avanza (00:03→00:05), no se reinicia al cambiar de cámara, se detiene en pausa (00:04 «En pausa») | Aprobado | `04/05_*.png`, video 0:20–0:30 |
| 6 | Aviso de 30 s y de objetivo alcanzado | Prueba de flujo de 1 min en el editor (22-nov) | Aviso a los 00:31; a 01:02 ofrece «Seguir/Finalizar» sin cortar | Aprobado (22-nov) | Informe de flujo del 22-nov (consola del editor) |
| 7 | Cámaras (orador y general) | Botón «Ver la sala / Vista del orador» | Vista del orador hacia el público y vista general con escenario y público | Aprobado | `04_auditorio_vista_orador.png`, `05_auditorio_vista_general.png` |
| 8 | Reacción del público al finalizar | «Finalizar» | El público aplaude (reacción simulada) y luego abre resultados | Aprobado | `06_aplauso_al_finalizar.png` |
| 9 | Micrófono: captura | Ejecutable con el micrófono del PC (22-nov): grabar, pausar, continuar, finalizar | Detectó el dispositivo, «Grabando», en pausa apagó el micrófono; grabó 26,0 s = tiempo de exposición | Aprobado (22-nov) | Registro del ejecutable del 22-nov |
| 10 | Micrófono: detección de voz real | Se habló al micrófono / voz sintética por parlantes | El micrófono del PC no captó sonido (nivel 0); se mostró «No se detectó voz» | Pendiente (requiere micrófono funcional) | — |
| 11 | Medición local de voz y muletillas | Pruebas unitarias con señales y textos de duración conocida | Voz, silencios ≥3 s, conversión 48→16 kHz, muletillas y ppm correctos | Aprobado | `evidencias/pruebas_unity.txt` |
| 12 | Conexión con Gemini | `GET /api/health` con la clave real | `geminiConfigured=true`, modelo `gemini-3.8-flash` | Aprobado | `evidencias/ia_real/01_health.json` |
| 13 | Transcripción con Gemini real | `POST /api/transcribe` con un audio de 38,7 s (voz sintética de Windows en español) | Transcripción literal con muletillas («Bueno, eh…», «o sea», «Este,»), 96 palabras | Aprobado | `evidencias/ia_real/02_transcripcion.json`, audio de prueba |
| 14 | Análisis con Gemini real | `POST /api/analyze` con esa transcripción | Error 504: Gemini no respondió a tiempo (reintentos y modelos de respaldo). El 22-nov la misma prueba sí funcionó (claridad 88, organización 90) | Fallido (26-nov, servicio lento) | `evidencias/ia_real/resumen.txt` |
| 15 | Preguntas y evaluación con Gemini real | `POST /api/questions` y `/api/answer` | Error 504 por lentitud de Gemini | Fallido (26-nov, servicio lento) | `evidencias/ia_real/resumen.txt` |
| 16 | Lógica de IA del servidor | `npm test` (27 pruebas con Gemini simulado): análisis, citas comprobadas, preguntas, respuestas, guion, errores, clave en cabecera | 27/27 superadas | Aprobado | `evidencias/pruebas_backend.txt` |
| 17 | Resultados | Fin de la exposición | Duración real, objetivo, pausas y voz | Aprobado | `07_resultados.png` |
| 18 | Análisis y correcciones en pantalla | Pantalla con análisis de ejemplo | Puntuación, criterios con fuente, estructura y correcciones «Dijiste… / Podrías decir» | Aprobado (datos de ejemplo) | `08/09_*.png` |
| 19 | Preguntas del público en pantalla | Pantalla con preguntas de ejemplo | Lista, respuesta y evaluación completa | Aprobado (datos de ejemplo) | `10_preguntas_del_publico_ejemplo.png` |
| 20 | Historial | Pruebas en carpeta temporal + pantalla | Guarda, actualiza, borra, omite dañados, reproduce audio, muestra evolución y preguntas | Aprobado | `11_historial_ejemplo.png`, `pruebas_unity.txt` |
| 21 | Guion en Word | Prueba de generación .docx | Documento válido con todas las secciones | Aprobado | `pruebas_unity.txt` |
| 22 | Compilación Windows portable | Compilación x86-64 y verificación de dependencias | 7 escenas, `UnityPlayer.dll` y `HearMe_Data` junto al .exe, sin claves | Aprobado | Carpeta `HEARME_WINDOWS_PORTABLE` |
| 23 | Cierre de la aplicación | Botón «Salir» / Alt+F4 | No ejecutado de forma automática (requiere interacción en pantalla) | Pendiente | — |

## Pruebas de publicación (27 de noviembre de 2026)
| # | Funcionalidad evaluada | Procedimiento realizado | Resultado obtenido | Estado | Evidencia |
|---|---|---|---|---|---|
| P1 | Repositorio público | Abrir el repositorio en Edge InPrivate (sin sesión iniciada) | Muestra el código, las carpetas y el README; visibilidad «Public» | Aprobado | `Evidencias/Enlaces/enlace_repositorio_github_ventana_privada.png` |
| P2 | Sin credenciales publicadas | Buscar `.env` y patrones de clave en lo versionado y en el historial | Solo `backend/.env.example`, vacío; 0 claves | Aprobado | Revisión con `git ls-files` / `git grep` |
| P3 | Prototipo web: carga desde ventana privada | Abrir la URL de GitHub Pages en Edge InPrivate con perfil nuevo | La página carga con el aviso de alcance (qué funciona y qué no) | Aprobado | `Evidencias/Enlaces/enlace_web_ventana_privada_edge.png` |
| P4 | Prototipo web: navegación completa | En la URL pública: menú → configuración → preparación → auditorio → vista general → finalizar → resultados → ejemplo → análisis → preguntas → historial | Todas las pantallas cargan; temporizador y cámaras funcionan | Aprobado | `Evidencias/Enlaces/enlace_web_*.jpg`, `Evidencias/Web/` |
| P4b | Web: práctica real con voz e IA en línea | En Chrome (URL pública), Danna practicó con su micrófono: grabar, transcribir, analizar, preguntas, historial | Voz detectada 00:58 de 01:07; transcripción con Gemini (131 palabras, 116 ppm); análisis 90/100; 4 preguntas generadas; práctica guardada con audio y se conserva al recargar | Aprobado (27-nov) | `Evidencias/Web/web_voz_real_*.jpg` |
| P4c | Web: servidor de IA protegido | Llamar al servidor desde otro sitio web | Rechazado (403); desde la página de HearMe: permitido | Aprobado | Prueba con `Invoke-WebRequest` |
| P5 | Prototipo web: memoria | Medir la memoria WebAssembly durante el recorrido | Máximo ≈ 3,1 GB, estable en una segunda vuelta; sin cierres tras la corrección | Aprobado en computador | — |
| P6 | Prototipo web en celular | — | No probado | Pendiente | — |
| P7 | Sin servidor de IA (antes de publicarlo) | Evaluar una respuesta sin servidor disponible | «No se pudo conectar con el servidor» (sin resultados inventados) | Aprobado | `Evidencias/Web/web_09_evaluar_sin_servidor_IA.png` |
| P8 | Pruebas automáticas tras los cambios | Unity EditMode completo | 28 superadas, 0 fallidas, 3 omitidas (bajo pedido) | Aprobado | — |

**Resumen de la primera tabla (pruebas funcionales del 26-nov):** 19 aprobadas, 2 fallidas (análisis y preguntas con Gemini real el 26-nov por lentitud del servicio; la lógica está
probada con Gemini simulado y el análisis funcionó con Gemini real el 22-nov) y 2 pendientes (voz real con micrófono, cierre).
Pruebas automáticas: servidor 27/27; Unity 28 superadas, 0 fallidas, 3 omitidas (2 se ejecutan solo bajo pedido: video y capturas,
que se corrieron aparte con éxito; 1 de integración que solo corre con el servidor de prueba).
Los datos de análisis, preguntas e historial que aparecen en capturas y video son **de ejemplo** y están rotulados como tales.
